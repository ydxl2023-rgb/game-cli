"""Focused readbacks over protected T3. No replay of the campaign or implicit resource grants."""
import json, sys, time
from pathlib import Path
HERE=Path(__file__).resolve().parents[1]
sys.path.insert(0,str(HERE/'product'))
from shops import Shops, STOCK, HERO, assets, inventory, wallet, balance, equip
from verified_session import Session, BASE, digest, execute, read
from late import config, current, roundtrip
from report import checked_restore, lines
from media import publish
ROOT=BASE/'Continuous'
SALES=ROOT/'shops-sales/20261215-071114-85b866d4'
SAMPLES={
    'town':('assisted/20261215-071941-fedb64a9/checkpoints/00028.json','7a9214fa6cc40025a398cc1b8d2a3e0db4d12cbab37d045a4a3e4f05bd43a2cf'),
    'trial':('assisted/20261215-070714-02693c75/checkpoints/00012.json','87f7347849911ebec7a46bf1d5a068c3b6152949bc2590792ae166fbe32b7f14'),
    'ring':('shops-sales/20261215-071114-85b866d4/checkpoints/00004.json','a2513424bab62ae21348823d0448052cd5546fb58e49cba2f5d086bc637051c3')
}

def original(key):
    path,sha=SAMPLES[key]
    src=ROOT/path
    run=src.parents[1]
    checked_restore(run)
    doc=read(run/'source.json')
    parent=doc['sha256']
    assert digest(Path(doc['path']))==parent
    for record in lines(run/'transactions.jsonl'):
        assert record['parent']==parent
        last=Path(record['path'])
        assert digest(last)==record['sha256']
        parent=record['sha256']
    assert last==src and parent==sha
    return src,sha

def guard(record,path):
    path=Path(path).resolve(strict=True)
    if Path(record['path']).resolve(strict=True)!=path or digest(path)!=record['sha256']:
        raise RuntimeError('Refusing undeclared archive or digest before RestoreUser')
    return str(path)

def slot(state,task):
    table,row={61421:('SevenDaySignSetting','1'),61423:('GrowthTrialSetting','5')}[task]
    prefix='Main/MainPage/ActivityButtonListCom/Activities/'
    key,=state['guideKeys']
    assert key.startswith(prefix) and key[len(prefix):].isdigit()
    assert state['tracked']==task and state['status']=='Active' and state['fingers']==['OpenClick']
    return config(table)[row]['EntryID'],key

def deficits(home,recipes,orders):
    """Only basic crafting inputs and the three approved personal wallet gaps."""
    from collections import Counter
    required=Counter()
    for rule in config('BlacksmithCost').values():
        if 76001<=rule['ItemID']<=76010:
            required[rule['ItemID']]+=recipes.get(rule['RecipeID'],0)*rule['Amount']
    personal=Counter()
    for hero,recipe in orders:
        assert hero in (137,138,141) and hero in home['recruit']['heroes']
        personal[hero]+=config('BlacksmithRecipe')[str(recipe)]['Price']
    assert all(n>=0 and type(n)==int for n in recipes.values())
    return ({k:v-balance(home,k) for k,v in required.items() if v>balance(home,k)},
            {k:v-wallet(home,k) for k,v in personal.items() if v>wallet(home,k)})

def viewport(call,log):
    for attempt in range(2):
        try:
            return call()
        except RuntimeError as ex:
            if 'unauthorized' in str(ex) or 'Missing or invalid token' in str(ex):
                raise ConnectionError('CLI authentication retry exhausted') from ex
            if not any(x in str(ex) for x in ('Pipe is broken','pipe closed before','operation was canceled','task was canceled')):
                raise
            log(attempt+1,str(ex))
            if attempt:
                raise ConnectionError('Viewport reconnect limit reached') from ex
            time.sleep(.35)

class Focus(Session):
    def call(self,owner,member,*args):
        invoke=super().call
        if member=='RestoreUser':
            assert owner=='MiniwowPrebattleProbe' and len(args)==1
            actual=guard(read(self.output/'source.json'),args[0])
            self.save('actual-input',dict(path=actual,sha256=digest(Path(actual))))
        if owner=='MiniwowHomeProbe' and member=='SetResolution' and not self.cleaning:
            return viewport(lambda:invoke(owner,member,*args),
                lambda attempt,error:self.journal('viewport',attempt=attempt,error=error))
        return invoke(owner,member,*args)

    def open_activity(self,task):
        self.jump(task)
        def current_slot():
            state=self.progress()
            if not state['guideKeys'] or not state['fingers']:
                return None
            return slot(state,task)
        identity,key=self.wait(current_slot,'unique guided activity',12)
        self.pointer('OpenClick',owner='UIHomeEntry',identity=identity,guide=key)

    def positions(self,seconds):
        end=time.monotonic()+seconds
        while time.monotonic()<end:
            view=json.loads(self.call('WaitingCaptionProbe','Read'))
            self.journal('positions',**view)
            time.sleep(.45)

    def representative(self):
        self.group=self.current_case=self.arguments.case
        self.enter(self.arguments.source)
        self.home()
        _,before=self.previous
        with self.segment(self.group):
            if self.arguments.case=='screen-trial':
                self.positions(4)
                self.open_activity(61423)
                self.wait(lambda:self.progress()['top']=='UIGrowthTrial','trial visible',15)
                time.sleep(2)
                self.pointer('CloseClick',owner='UIGrowthTrial')
            else:
                self.positions(4)
                self.walk_to(60018)
                self.positions(6)
                self.walk_to(60004)
                self.pointer('HornClick')
                self.pointer('DrawClick',owner='UIRecruitCall',click=False)
                time.sleep(2)
                self.pointer('CloseClick',owner='UIRecruitCall')
            self.home()
            _,after=self.mark('closed')
            for k in ('receipts','fightReceipts','heroGoldById','growthTrial'):
                assert before[k]==after[k],k
            for k in ('heroes','callReceipts','regularCount'):
                assert before['recruit'][k]==after['recruit'][k],k
            assert all(balance(before,k)==balance(after,k) for k in (70008,81001))

def retired():
    sale=STOCK[1]
    prior=roundtrip(read(original('ring')[0]))[1]
    record=read(SALES/'055-reserve-60003-retired.json')
    frames=lines(SALES/'reserve-60003-counter.jsonl')
    assert not record['committed'] and frames[-1]['samplerStopped']
    orders=[(f,p) for f in frames for p in f.get('purchases') or []]
    assert {p['purchaseId'] for f,p in orders}==set(record['purchase']) and len(record['purchase'])==1
    for f,p in orders:
        assert not p['committed'] and p['heroId']==HERO and p['equipmentId']==sale[1]
        assert assets(f['economy'])==assets(prior)
    inventory(prior,sale)
    return set(record['purchase'])

class Ring(Focus,Shops):
    def representative(self):
        old=retired()
        sale=STOCK[1]
        self.group=self.current_case='ring-recovery'
        _,source=self.previous
        self.enter(self.arguments.source)
        self.home()
        with self.segment(self.group):
            _,before=self.mark('reloaded')
            assert assets(before)==assets(source)
            self.call(equip.PROBE,'ConfigureOwner','runtime.village.purchase')
            assert not json.loads(self.call(equip.PROBE,'Snapshot'))['purchases']
            baseline,new,_=self.order(sale,False)
            assert old.isdisjoint(new)
            _,sold=self.mark('sold')
            self.check_paid(sale,baseline,sold)
            self.open_store(sale[0])
            cash=self.money()
            assert cash['blacksmith']['income'][str(sale[0])]==113
            self.double(equip.FORGE,'CollectClick')
            self.wait(lambda:self.money()['blacksmith']['income'].get(str(sale[0]),0)==0,'collected',15)
            self.press(equip.FORGE,'CloseClick')
            self.home()
            _,done=self.mark('collected')
            assert balance(done,70001)==balance(cash,70001)+113 and wallet(done,HERO)==wallet(cash,HERO)
            assert done['blacksmith']['income'].get(str(sale[0]),0)==0
        self.restart_check('ring-final')
        assert assets(self.money())==assets(done)
        self.mark('ring-final-restored')
def check():
    assert __debug__
    t=read(ROOT/'T3.json')
    assert digest(ROOT/'T3.json')=='c6b60a4d639175ad40c7e82a922fa94afac3a56885dbada37dcd209ce95ef970'
    for group,base in (('files',HERE),('drivers',HERE/'product')):
        for name,h in t[group].items():
            assert digest(base/name)==h,name
    assert digest(HERE.parent/'editor-background/window_recording.py')==t['recorder']
    case=Path(__file__).parent
    return {p.name:digest(p) for p in case.iterdir() if p.suffix in ('.cs','.py')}

def candidate(label):
    assert label.isalnum()
    core=ROOT/(label+'-core.json')
    for row in read(core)['files']:
        assert digest(HERE.parents[1]/row['path'])==row['sha256'],row['path']
    dll=HERE.parent/'mainline-chapters-01-10/route/cache'/(label+'New-route')/'review.json'
    source=read(dll)
    assert digest(Path(source['dll']))==source['sha256']
    assert digest(Path(__file__).with_name('WaitingCaptionProbe.cs')) in source['sources'].values()
    return dict(label=label,core=digest(core),tools=check(),observer=digest(dll))

def offline():
    assert __debug__
    for name in SAMPLES:
        path,sha=original(name)
        assert guard(dict(path=str(path),sha256=sha),path)==str(path.resolve())
    assert retired()
    wrong=ROOT/'p3-names/20261215-080021-7f83b36d'
    actual=next(json.loads(r['args'][-1])[0] for r in lines(wrong/'unity.jsonl') if 'RestoreUser' in r['args'])
    try:
        guard(read(wrong/'source.json'),actual)
        raise AssertionError('missed mismatch')
    except RuntimeError:
        pass
    calls=[]
    def fail():
        calls.append(1)
        raise RuntimeError('Pipe is broken')
    try:
        viewport(fail,lambda *a:None)
        raise AssertionError('must stop')
    except ConnectionError:
        assert len(calls)==2
    prior=ROOT/'assisted/20261215-071511-5a02107a'
    sample=next(s['snapshot'] for s in lines(prior/'progress.jsonl') if s['snapshot']['guideKeys'])
    assert slot(sample,61423)==(105,'Main/MainPage/ActivityButtonListCom/Activities/4')
    for invalid in ([],['x'],sample['guideKeys']*2):
        try:
            slot(dict(sample,guideKeys=invalid),61423)
        except (ValueError,AssertionError):
            continue
        raise AssertionError('ambiguous guide')
    print('PASS',check())

if __name__=='__main__':
    if len(sys.argv)==1:
        offline()
    else:
        _,label,expected,key=sys.argv
        assert __debug__ and label.isalnum() and key in SAMPLES
        manifest=ROOT/(label+'.json')
        assert digest(manifest)==expected and read(manifest)==candidate(label)
        if key=='ring':
            retired()
        execute(Ring if key=='ring' else Focus,'screen-'+key,label+'New',*original(key))
