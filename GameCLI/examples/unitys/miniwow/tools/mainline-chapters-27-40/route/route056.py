"""MW-056 only. Default is offline. --execute uses the protected Continuous session."""
import argparse
from collections import Counter
import csv
import json
from pathlib import Path
import sys
import time

HERE = Path(__file__).resolve().parent
TOOLS = HERE.parents[1]
sys.path.insert(0, str(TOOLS/'manor-plunder-cheer'))
from play import Plunder, r
from late import balance
from preflight_chain import BACKUP
from actions056 import ChapterActions

if __name__=='__main__':
    sys.modules['route056'] = sys.modules[__name__]

SOURCE = r.ROOT/'Plunder-R5Main/20261217-085710-a7bf465a/checkpoints/00283.json'
SHA = 'caa0e63ab090dc34386acbe8817dd87c454e0b9aa91810169b2fb5f1ba33c8a9'
assert __debug__
tables = TOOLS.parent/'research/config-study/tables'
chapters = {x['ID']: x['TaskId'] for x in r.read(tables/'tbchaptertask.json') if 27 <= x['ID'] <= 40}
order = [i for n in range(33,41) for i in chapters[n]][5:]
assert len(set(order)) == len(order) == 67 and (order[0],order[-1]) == (63303,63825)
tasks = r.config('Task')
with (TOOLS/'development-tasks/chapter-task-capabilities.csv').open(encoding='utf-8-sig') as stream:
    conditions = {int(row['task_id']):row['condition'] for row in csv.DictReader(stream)}
areas = r.config('ExploreArea')
stages = areas['4']['BossIDs'] + areas['5']['BossIDs'] + areas['6']['BossIDs'][:8]
levels = {(a['AreaID'],a['Level']):a for a in r.config('ExploreLevel').values()}


def idle(v):
    assert not r.paid(v) and not any(v[k]['pending'] for k in ('tower','arena','campaign'))
    assert not v['mysticRealm']['run']['pending']
    assert not any(v['recruit'][k] for k in ('pendingHorn','pendingRewards','pendingCall','pendingCallReceipt'))
    assert not v['blacksmith']['listings'] and not v['manor']['rewards']
    assert not any(p['workers'] for p in v['manor']['points'])
    assert not any(p['attacker']==1 or p['helpTarget'] and p['workers'] for y in v['manor']['rivals'] for p in y['points'])
    unmatched = [(k,a) for k,b in v['assemblies'].items() for a in b if a not in v['fightReceipts']]
    assert unmatched == [('101002','de4843a70386444a893ce0b712571cc3')], unmatched


def verify_start():
    assert not BACKUP.exists() and r.digest(SOURCE)==SHA
    path = SOURCE
    for name in ('Plunder-R5Main','Plunder-R4Main','Plunder-R3Main'):
        folder = path.parent.parent
        assert folder.parent.name == name
        parent = Path(r.read(folder/'source.json')['path'])
        assert path in r.links(folder,parent)
        path = parent
    assert r.digest(path)=='48ba3de760895e264ab95e70c1e109886b4f98a081878d52bb5e3576f3e915ec'
    delta = r.read(path.with_name('delta.json'))
    assert delta['sha256']==r.digest(path) and delta['parent']==r.digest(Path(delta['source']))
    t,v = r.roundtrip(r.read(SOURCE))
    idle(v)
    assert t['chapterId']==33 and len(v['receipts'])==259
    assert all(r.current(t,i)['status']==2 and v['receipts'].count(i)==1 for i in chapters[33][:5])
    assert not set(order).intersection(v['receipts']) and not v['manor']['activeCounts'].get('62907',0)
    assert v['tower']['clearedId']==10070 and v['tower']['currentId']==10071
    assert v['manor']['auraLevel']==30 and v['explore']['currentAreaId']==4
    assert v['campaign']['claimed']==[1] and list(v['campaign']['victories'])==['1']
    realm = v['mysticRealm']['run']
    assert (realm['mainId'],realm['level'],realm['items']['70062'])==(1,2,20)
    assert min(v['healthPoints'].values())>0 and len(v['deployment']['slots'])==15
    print('Start',SHA,'gold',balance(v,70001),'party',len(v['deployment']['slots']),'workers',len(v['manor']['workers']))
    return t,v


def ready(until):
    release = r.config('TaskChapter')
    for n in chapters:
        assert release[str(n)]['TaskIDs']==chapters[n] and release[str(n)]['NextChapterID']==(n+1 if n<40 else 0)
    required = [tasks[str(i)]['Param1'] for i in order[:order.index(until)+1] if conditions[i]=='PassedBattleId']
    if required:
        entries = [a['ID'] for a in r.config('BattleEntry').values() if a['Mode']==0]
        assert entries[entries.index(103030)+1:entries.index(required[-1])+1]==stages[:stages.index(required[-1])+1]


def reserve(path,write):
    """Cover only refreshes not supplied by the current territory. No future spawns assumed."""
    from decimal import Decimal
    from math import ceil
    raw = r.read(path)
    task,v = r.roundtrip(raw)
    land = v['manor']
    settings = r.config('ManorGlobal')['1']
    count = sum(max(0,tasks[str(i)]['FinishValue']-land['activeCounts'].get(str(i),0))
                for i in order if conditions[i]=='ManorGatherResourceTimes' and i not in v['receipts'])
    free = int(land['now']>=land['freeAt'])
    available = sum(not a['workers'] and not a['attacker'] for a in land['points'])
    refreshes = max(0,ceil((count-available)/settings['ResMax'])-free)
    factor = Decimal(str(settings['RefreshCostA']))
    need = sum(ceil(factor**(land['refreshCount']+j)) for j in range(refreshes))
    key = str(settings['RefreshItem'])
    old = v['items'].get(key,0)
    if need<=old:
        return path
    items = {**v['items'],key:need}
    text = raw[r.vill]
    start = text.index('"items":{')+len('"items":')
    previous,end = json.JSONDecoder().raw_decode(text,start)
    assert previous==v['items']
    copy = {**raw,r.vill:text[:start]+json.dumps(items,separators=(',',':'))+text[end:]}
    assert r.roundtrip(copy)==(task,{**v,'items':items})
    root = r.BASE/'MW056'/'assisted'/r.digest(path)
    destination = root/'preferences.json'
    report = dict(source=str(path),parent=r.digest(path),onlyChanged='village.items',
                  delta={key:dict(before=old,added=need-old,after=need)},
                  remaining=count,available=available,free=free,refreshes=refreshes)
    print('Refresh budget',report,flush=True)
    if not write and not destination.exists():
        return destination
    if write:
        root.mkdir(parents=True,exist_ok=True)
    for file,value in ((destination,copy),(root/'delta.json',report)):
        if write and not file.exists():
            r.publish(file,value)
        assert r.read(file)==value
        if file==destination:
            report['sha256'] = r.digest(file)
    print('Verified reserve',report['sha256'],flush=True)
    return destination


class Continuation(ChapterActions,Plunder):
    def mark(self,label):
        raw = json.loads(self.call('MiniwowChapterProbe','CapturePreferences'))
        task,v = r.roundtrip(raw)
        old,before = self.previous
        self.serial += 1
        path = self.checkpoints/f'{self.serial:05}.json'
        r.publish(path,raw)
        assert r.read(path)==raw
        chapter = task['chapterId']
        record = dict(label=label,path=str(path),parent=self.parent,sha256=r.digest(path),
                      chapter=chapter,receipts=v['receipts'],passed=v['passedStages'],
                      cleared=v['tower']['clearedId'],pending=bool(v['tower']['pending']))
        self.journal('transactions',**record)
        self.note('checkpoint',record)
        self.parent = record['sha256']
        self.previous = task,v
        print(label,chapter,len(v['receipts']),self.parent,flush=True)
        assert old['chapterId']<=chapter<=40
        issued = [t['id'] for t in task['tasks']]
        assert len(set(issued))==len(issued)
        expected = [i for n in range(27,chapter+1) for i in chapters[n]]
        assert {i for i in issued if i>=62701}==set(expected)
        for n in range(27,chapter+1):
            assert [i for i in issued if i in chapters[n]]==chapters[n]
        for row in old['tasks']:
            if row['status']==2:
                assert all(r.current(task,row['id']).get(k)==row.get(k) for k in ('status','progress','forgeBaseline','forgeCarry'))
        assert Counter(v['receipts'])>=Counter(before['receipts']) and len(set(v['receipts']))==len(v['receipts'])
        assert Counter(v['fightReceipts'])>=Counter(before['fightReceipts'])
        assert set(v['passedStages'])>=set(before['passedStages'])
        assert v['mysticRealm']['run']==self.original['mysticRealm']['run'] and v['campaign']==self.original['campaign']
        assert all(v['receipts'].count(i)==int(r.current(task,i)['status']==2) for i in expected)
        return task,v

    def collect(self,i):
        with self.video('claim-'+str(i)):
            t,v = self.previous
            assert r.current(t,i)['status']==1 and i not in v['receipts']
            self.visible_task(i)
            r.press(self,'ReceiveClick',i)
            self.note('reward-'+str(i),r.ready(self,'reward',lambda page:page['popup']))
            self.pointer('CloseClick',owner='UIChapterReward',u=.06,v=.12)
            r.ready(self,'dismissed',lambda page:not page['popup'])
            if self.shown('UIFeatureUnlock'):
                self.pointer('FeatureCloseClick',owner='UIFeatureUnlock')
            if r.page(self)['chapter']:
                self.pointer('BackClick',owner='UIChapterTask')
            self.home()
            t,end = self.mark('claimed-'+str(i))
            assert r.current(t,i)['status']==2 and Counter(end['receipts'])==Counter(v['receipts'])+Counter([i])
            for reward in tasks[str(i)]['Rewards']:
                item = reward['Id']
                assert balance(end,item)-balance(v,item)==reward['Num'], (i,item,balance(v,item),balance(end,item))

    def progress_task(self,i):
        row = tasks[str(i)]
        target,key,kind = row['FinishValue'],row['Param1'],conditions[i]
        if kind=='BuildingUpLevelTo':
            if key in (60017,60018):
                self.upgrade_facility(row)
            else:
                with self.video('shop-'+str(i)):
                    before = self.previous[1]
                    self.jump(i)
                    self.wait(lambda:self.shown('UIBlacksmith'),'guided equipment store',60)
                    self.pointer('Forge/EquipmentShopPage/panel/upgradeBtn',owner='UIBlacksmith')
                    self.shop_result(key,target,before)
        else:
            self.advance(i,kind,key,target)

    def representative(self):
        self.arguments.deadline = time.monotonic()+self.budget
        self.misses = 0
        self.row_samples = {}
        self.original = self.previous[1]
        self.enter(self.arguments.source)
        if self.branch:
            self.independent()
            return
        if not any(i in self.original['receipts'] for i in order):
            assert not self.previous[1]['manor']['activeCounts'].get('62907',0)
        for index in range(260):
            state = self.inspect('tracking-'+str(index))
            i = state['tracked']
            if not i:
                break
            assert i in order
            if state['status']=='Completed':
                if i==63303 and self.pending_restart:
                    self.restart()
                self.collect(i)
                if i==self.until and i!=63825:
                    return
            else:
                t,v = self.previous
                self.progress_task(i)
                nt,nv = self.previous
                assert (r.current(nt,i)['status']==1 or r.current(nt,i)['progress']>r.current(t,i)['progress']
                        or len(nv['passedStages'])>len(v['passedStages'])), ('no progress',i)
        assert all(r.current(self.previous[0],i)['status']==2 for i in order)
        self.restart()
        t,v = self.mark('40-restored')
        assert all(r.current(t,i)['status']==2 and v['receipts'].count(i)==1 for i in order)
        assert not self.progress()['tracked']
        idle(v)


if __name__=='__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--case',default='MW056-Preflight')
    parser.add_argument('--execute',metavar='OBSERVER')
    parser.add_argument('--until',type=int,choices=order,default=63305)
    parser.add_argument('--pending-restart',action='store_true')
    parser.add_argument('--seconds',type=int,default=18000)
    parser.add_argument('--resume',type=Path,action='append',default=[])
    parser.add_argument('--reserve-after',type=int,help='Reserve refresh tickets once after this many parent runs')
    parser.add_argument('--branch',choices=['layouts','gather','tower','all'])
    parser.add_argument('--tower-limit',type=int,choices=range(75,176,5),default=175)
    args = parser.parse_args()
    verify_start()
    path = SOURCE
    assert args.reserve_after is None or 0<=args.reserve_after<=len(args.resume)
    if args.reserve_after==0:
        path = reserve(path,bool(args.execute))
    for index,selected in enumerate(args.resume,1):
        selected = selected.resolve()
        folder = selected.parent.parent
        assert folder.is_relative_to(r.ROOT) and folder.parent.name.startswith('MW056-')
        if folder.parent.name.startswith('MW056-Side'):
            assert args.branch in ('tower','all')
        assert selected==r.links(folder,path)[-1]
        path = selected
        t,v = r.roundtrip(r.read(path))
        idle(v)
        assert args.branch or args.until not in v['receipts'] or args.until==63825
        if args.reserve_after==index:
            path = reserve(path,bool(args.execute))
    if args.execute:
        ready(63305 if args.branch else args.until)
        assert bool(args.branch)==args.case.startswith('MW056-Side')
        assert args.case.startswith('MW056-') and args.case.replace('-','').isalnum()
        assert not (r.ROOT/args.case).exists() and 0<args.seconds<=21600
        Continuation.budget = args.seconds
        Continuation.until = args.until
        Continuation.pending_restart = args.pending_restart
        Continuation.branch = args.branch
        Continuation.tower_limit = args.tower_limit
        r.execute(Continuation,args.case,args.execute,path,r.digest(path))
