"""Protected assisted continuation. All checks are read-only unless --execute is supplied."""
import argparse
from collections import Counter
import json
from pathlib import Path
import sys
import time

sys.path.insert(0, str(Path(__file__).resolve().parents[1]/'manor-resource-system'))
from review import (Review, at, count, balance, vill, config, current, digest, execute,
                    history, publish, read, roundtrip, BASE, page, press, ready)
from route055 import Mainline, ready as roster, wallet
from checkpoint import paid

ROOT = BASE/'Continuous'
R3 = '6b72ecb7200a5f16554fa8d8b9c4864745f848f9fcdc4bb2fb9bb4d8fdccd285'
R4 = '8c919a61858b92913d2378d178101750473d0951ed9c6017a28d16991d57a360'
ORDER = list(range(62701,62709)) + list(range(62801,62811))
MATERIALS = {'76025':72,'76026':10,'76027':10,'76028':10}


def links(folder, source):
    data = read(folder/'source.json')
    assert Path(data['path']) == source
    previous = digest(source)
    assert data['sha256'] == previous
    restored = read(folder/'restoration.json')
    assert restored['exactTyped'] and restored['exactNamespace'] and not restored['backupActive']
    records = (folder/'transactions.jsonl').read_text(encoding='utf8').splitlines()
    paths = sorted((folder/'checkpoints').glob('*.json'))
    for i,(path,line) in enumerate(zip(paths,records,strict=True),1):
        row = json.loads(line)
        assert path.stem == f'{i:05}' and Path(row['path']) == path and row['parent'] == previous
        previous = digest(path)
        assert row['sha256'] == previous
    print(folder, len(paths), previous, flush=True)
    return paths


def preflight():
    history()
    assert config('TaskChapter')['27']['TaskIDs'] + config('TaskChapter')['28']['TaskIDs'] == ORDER
    source = BASE/'ManorResource/assisted/preferences.json'
    assert digest(source) == 'b38bc7d7a6835ff628e20dcd2e25fada90d6d03a46837229e30b97a2a65e37a9'
    for n,idx in enumerate([4,17,9,11],1):
        folder, = (ROOT/f'Manor-R{n}').iterdir()
        chain = links(folder,source)
        source = chain[idx-1]
        if n < 3:
            continue
        if n == 3:
            selected = chain[-1]
        assert digest(chain[-1]) == (R3 if n==3 else R4)
        tasks,v = roundtrip(read(chain[-1]))
        assert tasks['chapterId']==27 and all(current(tasks,i)['status']==2 for i in ORDER[:2])
        assert not paid(v) and not v['tower']['pending'] and not v['arena']['pending']
        assert not any(v['recruit'][k] for k in ('pendingHorn','pendingRewards','pendingCall','pendingCallReceipt'))
        assert not v['blacksmith']['listings'] and not v['manor']['rewards']
        assert not any(p['workers'] for p in v['manor']['points'])
        assert all(row['phase']==4 for row in v['graveyard']['visits'].values())
        waiting = [(k,r['phase'],r['waitReason']) for k,r in v['hospital']['visits'].items() if r['phase']!=5]
        assert waiting==[('138',1,4)] and min(v['healthPoints'].values())>0
        assert v['lastFight']['attemptId'] in v['fightReceipts']
        assert [(k,a) for k,arr in v['assemblies'].items() for a in arr if a not in v['fightReceipts']] == [
            ('101002','de4843a70386444a893ce0b712571cc3')]
        print('Inherited assisted history',dict(manor=v['manor']['level'],gathered=count(v['manor']),
              waiting=waiting,recruits=v['recruit']['regularCount'],gold=balance(v,70001),
              victories=sum(e['victories'] for e in v['explore']['randomEvents'].values()),
              ready=sorted(({v['heroId']}|set(v['recruit']['heroes']))&roster)))
    return selected


def assist(source, write=False, fresh=False):
    data = read(source)
    tasks,v = roundtrip(data)
    heroes = v['recruit']['heroes']
    available=({v['heroId']}|set(heroes)) & roster
    assert 132 not in heroes and (len(available)>=13 if fresh else len(available)>=12)
    added=[] if fresh else [132]
    path=BASE/'MysticRealm'/('assisted57' if fresh else 'assisted')/'preferences.json'
    if not fresh and len(available)>=13:
        # Preserve the original 14-ready input exactly for the continuation that already started.
        assert digest(path)=='468f0386fd8549fa922ea67c60cfa89c16d7b1149712ad8d5510956a52b9d0d3'
        assert path.with_name('delta.json').exists()
    assert not any(balance(v,int(k)) for k in MATERIALS)
    raw = data[vill]
    for key,offset,before,after in [('heroes',raw.index('"recruit":{'),heroes,[*heroes,*added]),
                                    ('items',0,v['items'],{**v['items'],**MATERIALS})]:
        if before==after:
            continue
        token = '"'+key+'":'
        start = raw.index(token,offset)+len(token)
        value,end = json.JSONDecoder().raw_decode(raw,start)
        assert value == before
        raw = raw[:start] + json.dumps(after,separators=(',',':')) + raw[end:]
    copy = {**data,vill:raw}
    assert roundtrip(copy)==(tasks,{**v,'items':{**v['items'],**MATERIALS},
                                    'recruit':{**v['recruit'],'heroes':[*heroes,*added]}})
    delta={'village.recruit.heroes':added} if added else {}
    report=dict(parent=digest(source),source=str(source),added={**delta,'village.items':MATERIALS},
                wallet={str(k):wallet(v,k) for k in (125,127)})
    print(report, '132 ready',132 in roster, flush=True)
    if write:
        assert 132 in roster
        path.parent.mkdir(parents=True,exist_ok=True)
        for file,value in [(path,copy),(path.with_name('delta.json'),report)]:
            if not file.exists():
                publish(file,value)
            assert read(file)==value
            if file==path:
                report['sha256']=digest(path)
        return path


class Mystic(Review):
    def view(self,label=None):
        if getattr(self,'equipment_open',False):
            return Mainline.view(self,label)
        return super().view(label)

    def gear(self,i):
        self.equipment_open=True
        try:
            super().gear(i)
        finally:
            self.equipment_open=False

    def mark(self,label):
        raw=json.loads(self.call('MiniwowChapterProbe','CapturePreferences'))
        task,v=roundtrip(raw)
        old,before=self.previous
        self.serial+=1
        path=self.checkpoints/f'{self.serial:05}.json'
        publish(path,raw)
        assert read(path)==raw
        chapter=task['chapterId']
        record=dict(label=label,path=str(path),parent=self.parent,sha256=digest(path),
                    chapter=chapter,receipts=v['receipts'],passed=v['passedStages'])
        self.journal('transactions',**record)
        self.note('checkpoint',record)
        self.parent=record['sha256']
        self.previous=task,v
        print(label,self.parent,flush=True)
        assert old['chapterId']<=chapter<=28
        issued=[t['id'] for t in task['tasks']]
        assert len(set(issued))==len(issued)
        assert [i for i in issued if 62701<=i<62801]==ORDER[:8]
        assert [i for i in issued if i>=62801]==(ORDER[8:] if chapter==28 else [])
        assert set(issued)=={t['id'] for t in old['tasks']} | set(ORDER if chapter==28 else ORDER[:8])
        for row in old['tasks']:
            if row['status']==2:
                assert all(current(task,row['id']).get(k)==row.get(k) for k in
                           ('status','progress','forgeBaseline','forgeCarry'))
        assert Counter(v['receipts'])>=Counter(before['receipts'])
        assert len(set(v['receipts']))==len(v['receipts'])
        assert Counter(v['fightReceipts'])>=Counter(before['fightReceipts'])
        assert set(v['passedStages'])>=set(before['passedStages'])
        for i in set(issued)&set(ORDER):
            claimed=current(task,i)['status']==2
            assert v['receipts'].count(i)==int(claimed)
            assert i>=62801 or chapter==27 or claimed
        return task,v

    def lake(self,task,stage):
        self.redeploy()
        with self.video('guided-lake'):
            if stage == config('Task')[str(task)]['Param1']:
                self.jump(task)
                self.hit('Main/MainPage/ExploreBtn')
                self.hit('Level/ExploreMapPage/BossLayer/'+str(config('ExploreArea')['3']['BossIDs'][0])+'/Button')
                self.pointer('Level/BossListPage/List/'+str(config('ExploreArea')['3']['BossIDs'].index(stage)),scroll=True)
                self.wait(lambda:not self.progress()['masks'],'guide release',12)
            else:
                self.pointer('OpenClick',owner='UIHomeEntry',identity=401)
                self.pointer('StageClick',owner='UIBattleEntry')
                self.pointer('SelectClick',owner='UIBattleStage',identity=stage,scroll=True)
            self.pointer('GatherClick',owner='UIBattleEntry')
            gathering=self.note('lake-gather',self.wait(lambda:s if (b:=(s:=self.route()).get('departure'))
                and b['interactable'] and b['hitOwnsCenter'] else None,'lake gathering',120))
            assert gathering['stageId']==stage and current(self.progress(),task)['status']=='Active'
            assert self.parsed('ClickDeparture')['accepted']
            self.battle_wait(lambda:self.route()['ready'],'battle playback',100)
            self.hit('ContinueClick')
            self.battle_wait(lambda:(b:=self.parsed('HeroBattleReturn',False)) and b['active']
                and b['interactable'] and b['hitOwnsCenter'],'settlement return',540)
            self.note('fixed-settlement',self.route())
            self.picture('lake-settlement-'+str(stage))
            assert self.parsed('HeroBattleReturn',True)['accepted']
            self.wait(lambda:not self.route()['active'],'fight unloaded',80)
            self.home()
            return gathering['attemptId']

    def progress_task(self,i):
        from late import balance
        row=config('Task')[str(i)]
        if i in (62705,62706,62707):
            shop=row['Param1']
            with self.segment('shop-'+str(shop)):
                before=self.money()
                self.jump(i)
                self.wait(lambda:self.shown('UIBlacksmith'),'guided equipment store',60)
                self.pointer('Forge/EquipmentShopPage/panel/upgradeBtn',owner='UIBlacksmith')
                self.shop_result(shop,row['FinishValue'],before)
        elif row['Param1'] in config('ExploreArea')['3']['BossIDs']:
            stage=next(s for s in config("ExploreArea")["3"]["BossIDs"] if s not in self.previous[1]["passedStages"])
            assert stage<=row["Param1"]
            _,before=self.mark('pre-lake')
            assert stage not in before['passedStages']
            attempt=self.lake(i,stage)
            _,after=self.mark('settlement')
            assert after['lastFight']['attemptId']==attempt and attempt not in before['fightReceipts']
            assert after['fightReceipts'].count(attempt)==1
            if not after['lastFight']['won']:
                assert stage not in after['passedStages']
                self.note('defeat',dict(stage=stage))
                return False
            assert stage in after['passedStages']
            if stage==103004:
                assert balance(after,83005)-balance(before,83005)==1
        elif i in (62801,):
            with self.segment('area-level'):
                before=self.money()
                self.jump(i)
                self.hit('Main/MainPage/ExploreBtn')
                self.hit('Level/ExploreMapPage/ExploreLevelBtn')
                self.hit('Level/ExploreUpgradeLevelPage/UpgradeBtn')
                self.form('UIExploreLevelTips','CloseClick',True)
                self.form('UIExploreLevel','CloseClick')
                self.pointer('CloseClick',owner='UIBattleEntry')
                self.home()
                assert balance(before,83005)-balance(self.money(),83005)==1
        elif i in (62803,):
            with self.segment('settlement'):
                self.jump(i)
                self.hit('Main/MainPage/LeaderCom')
                self.hit('Main/GuildMainPage/UpgradeBtn')
                self.button('ResultCloseClick')
                if self.shown('UIHomeSettlement'):
                    self.form('UIHomeSettlement','CloseClick')
                self.home()
        elif i==62804:
            self.redeploy()
            assert len(self.previous[1]['deployment']['slots'])>=13
        elif i in (62805,62806,62807):
            self.gear(i)
        elif i==62809:
            with self.video('task-gather'):
                self.jump(i)
                self.pointer('Main/MainPage/WorldBtn',owner='UIHomeEntry',identity=406)
                self.wait(lambda:self.view()['open'],'manor',15)
                time.sleep(1)
                _,before=self.mark('before-gather')
                assert before['manor']['activeCounts'].get(str(i),0)==0
                point=min((p for p in before['manor']['points'] if not p['workers']),
                          key=lambda p:p['position']/config('ManorResource')[str(p['defId'])]['SpeedWeight'])
                self.slot('locations',point['index'])
                self.ui('DefendClick')
                self.ui('QuickClick')
                self.ui('DispatchClick')
                task,sent=self.mark('sent')
                target=at(sent['manor'],point['index'])
                assert target['workers'] and current(task,i)['status']==0
                assert count(sent['manor'])==count(before['manor'])
                assert sent['manor']['activeCounts'].get(str(i),0)==0
                self.delivery(sent,target)
                delivered=self.previous[1]['manor']
                assert delivered['activeCounts'][str(i)]==1
                self.leave()
            self.restart()
            assert current(self.previous[0],i)['status']==1
            restored=self.previous[1]['manor']
            assert restored['activeCounts'][str(i)]==1 and count(restored)==count(delivered)
            assert all(restored['receipts'].get(k)==v for k,v in delivered['receipts'].items())
        else:
            raise AssertionError(('unexpected active condition',i))
        self.mark('progress-'+str(i))
        return True

    def enter_realm(self):
        with self.video('guided-realm'):
            self.jump(62810)
            self.pointer('Main/MainPage/WorldBtn',owner='UIHomeEntry',identity=406)
            self.wait(lambda:self.view()['open'],'manor',15)
            time.sleep(1)
            for step in (1059004,1059005,1059006):
                path=config('TaskGuide')[str(step)]['ActionExpression'].split('"')[1]
                self.pointer(path,timeout=15)
                time.sleep(.75)
                self.picture('step-'+str(step))
            t,v=self.mark('realm-first-map')
            assert current(t,62810)['status']==0
            run=v['mysticRealm']['run']
            assert run['mainId']==run['level']==1

    def inside(self):
        self.inspect('realm-handoff')

    def representative(self):
        self.arguments.deadline=float('inf')
        self.misses=0
        self.row_samples={}
        self.enter(self.arguments.source)
        for iteration in range(48):
            state=self.inspect('tracking-'+str(iteration))
            i=state['tracked']
            if not i:
                assert current(self.previous[0],62810)['status']==2
                return
            assert i in ORDER[2:]
            if state['status']=='Completed':
                self.collect(i)
            elif i==62810:
                self.mark('before-62810')
                if self.until==62809:
                    return
                self.enter_realm()
                self.inside()
                return
            else:
                assert self.progress_task(i),('battle defeat',i)
        raise AssertionError('No further progress')


def main(cls=Mystic):
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--execute',metavar='LABELNew')
    parser.add_argument('--case',default='Mystic-Preflight')
    parser.add_argument('--fresh',action='store_true',help='Use a separate full-roster branch without supplemental heroes')
    parser.add_argument('--until',type=int,choices=[62809,62810],default=62810)
    parser.add_argument('--resume',type=Path,action='append',default=[])
    args=parser.parse_args()
    path=assist(preflight(),bool(args.execute),args.fresh)
    if args.execute:
        for selected in args.resume:
            selected=selected.resolve()
            assert selected.is_relative_to(ROOT) and selected.parent.parent.parent.name.startswith('Mystic-')
            assert selected in links(selected.parent.parent,path)
            path=selected
        assert args.case.startswith('Mystic-') and args.case.replace('-','').isalnum()
        assert not (ROOT/args.case).exists()
        cls.until=args.until
        execute(cls,args.case,args.execute,path,digest(path))


if __name__=='__main__':
    main()


