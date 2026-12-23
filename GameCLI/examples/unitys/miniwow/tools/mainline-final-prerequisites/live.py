"""Protected representative run. Only archived intact inputs and committed continuations."""
import sys,time,json,ctypes
from pathlib import Path
here=Path(__file__).resolve().parent
sys.path.insert(0,str(here.parent/'mainline-chapters-41-113'))
from boundary import Continuation,r,terminal,BACKUP
from late import balance,check_delivery
class Joint(Continuation):
    def mark(self,label):
        raw=json.loads(self.call('MiniwowChapterProbe','CapturePreferences'))
        t,v=r.roundtrip(raw)
        self.serial+=1
        path=self.checkpoints/f'{self.serial:05}.json'
        r.publish(path,raw)
        assert r.read(path)==raw
        self.journal('transactions',label=label,path=str(path),parent=self.parent,sha256=r.digest(path),
                     chapter=t['chapterId'],receipts=v['receipts'],daily=v['daily'],trial=v['growthTrial'])
        self.parent=r.digest(path)
        self.previous=t,v
        print(label,self.parent[:10],v['daily'],v['growthTrial']['counts'],flush=True)
        assert v['receipts']==self.original['receipts']
        return t,v

    def close_reward(self):
        self.pointer('CloseClick',owner='UIChapterReward',u=.12,v=.12)

    def sign(self):
        with self.video('sign'):
            self.pointer('OpenClick',owner='UIHomeEntry',identity=102)
            self.pointer('GetClick',owner='UISevenDaySign')
            self.close_reward()
            time.sleep(1)
            if self.shown('UIHeroReward'):
                self.pointer('CloseClick',owner='UIHeroReward',timeout=55)
            self.pointer('CloseClick',owner='UISevenDaySign')
            self.home()
            _,v=self.mark('sign')
            assert v['sevenDaySign']['receipts']['2']['status']==2

    def trial(self):
        with self.video('trial'):
            self.pointer('OpenClick',owner='UIHomeEntry',identity=105)
            def tap(name): self.pointer(name,owner='UIGrowthTrial')
            tap('Day0')
            tap('Group0')
            for i in [90002,90006]:
                if i==90006:tap('Group1')
                self.pointer('GetBtn',owner='UIGrowthTrialRow',identity=i)
                time.sleep(1.4)
                assert str(i) in self.mark('trial-'+str(i))[1]['growthTrial']['tasks']
            tap('ScoreClick')
            tap('NormalGetBtn')
            self.close_reward()
            tap('ScoreClose')
            tap('CloseClick')
            self.home()
            assert '301' in self.mark('trial-box')[1]['growthTrial']['normal']

    def harvest_one(self):
        with self.video('harvest'):
            self.open_land()
            _,v=self.mark('manor')
            if not v['manor']['points']:v=self.refresh(v)
            defs=r.config('ManorResource')
            p=min((x for x in v['manor']['points'] if not x['workers'] and not x['attacker']),
                  key=lambda x:x['position']*defs[str(x['defId'])]['SpeedWeight'])
            self.slot('locations',p['index'])
            for name in ['DefendClick','QuickClick','DispatchClick']:self.ui(name)
            _,sent=self.mark('sent')
            point=r.at(sent['manor'],p['index'])
            assert point['workers'] and point['endTime']>point['startTime']
            self.wait(lambda:self.view()['pages'][12],'delivery',(point['endTime']-point['startTime'])/1000+20)
            self.action(14)
            self.leave()
            assert self.mark('gather')[1]['daily']['progress']['80007']==1

    def tower_one(self):
        with self.video('tower'):
            self.pointer('OpenClick',owner='UIHomeEntry',identity=404)
            self.pointer('TowerEnter',owner='UIArena')
            for name in ['Challenge','Start','Skip','Return','Exit']:
                self.pointer(name,owner='UITower',timeout=90 if name=='Return' else 25)
            self.home()
            assert self.mark('tower')[1]['daily']['progress']['80003']==1

    def daily(self):
        with self.video('daily'):
            self.pointer('OpenClick',owner='UIHomeEntry',identity=202)
            self.pointer('ReceiveClick',task=80001)
            self.close_reward()
            _,v=self.mark('tasks')
            assert balance(v,20005)==10*len(v['daily']['tasks'])
            self.pointer('Box0',owner='UIDailyTask')
            self.close_reward()
            self.pointer('CloseClick',owner='UIDailyTask',u=.10,v=.045)
            self.home()
            self.mark('stages')

    def sweep_one(self):
        with self.video('mystic'):
            def tap(name,page='Dialogs',**kw):
                self.pointer(name,owner='UIManorDungeon'+page,timeout=12,**kw)
                time.sleep(.6)
            def start():
                self.open_land()
                self.ui('FunctionButton0')
                time.sleep(.8)
            state=self.previous[1]['mysticRealm']
            start()
            if state['run']:
                assert not state['run']['sweep']
                tap('backBtn','Start')
                time.sleep(1)
                tap('closeBtn','Main')
                for name in ['confirmBtn','recordBtn','coverBtn','confirmBtn']:tap(name)
                _,v=self.mark('record')
                assert v['mysticRealm']['record'] and not v['mysticRealm']['run']
                start()
            tap('sweepBtn','Start')
            _,before=self.mark('sweep-preview')
            tap('sweepBtn')
            _,v=self.mark('swept')
            assert v['mysticRealm']['run']['sweep'] and v['daily']['progress']['80009']==1
            for k,n in v['mysticRealm']['record']['items'].items():assert balance(v,int(k))-balance(before,int(k))==n
            tap('endBtn')
            tap('closeBtn',u=.06,v=.12)
            self.leave()
            self.mark('sweep-end')


    def assist(self):
        with self.video('help'):
            self.open_land()
            if self.view()['pages'][12]: self.action(14)
            self.tap(0)
            _,v=self.mark('invitations')
            land=v['manor']
            cfg=r.config('ManorPlunder')['1']
            limit=cfg['HelpLimitTime']*1000
            choices=[(y['uid'],q) for y in land['rivals'] if y['uid'] in land['neighborIds'] for q in y['points']
                     if q['invitedAt'] and q['attacker']>1 and q['guards'] and not q['workers']
                     and land['now']-q['invitedAt']<limit and (not q['endTime'] or q['endTime']>land['now']+6000)]
            assert choices,'No valid invitation'
            uid,p=max(choices,key=lambda pair:pair[1]['invitedAt'])
            target=p['attacker'] if p['attackPower']>p['defendPower'] else uid
            print('offer',uid,p['id'],target,p['attackPower'],p['defendPower'],flush=True)
            self.pointer('GoClick',owner='UIManorRival',identity=uid)
            time.sleep(.8)
            self.slot('locations',p['index'])
            self.tap(4 if target!=uid else 5)
            self.tap(12)
            self.wait(lambda:len(self.view()['selection'])==1,'one helper selected',10)
            self.ui('DispatchClick')
            _,v=self.mark('help-dispatched')
            job=next(q for y in v['manor']['rivals'] if y['uid']==uid for q in y['points'] if q['id']==p['id'])
            assert job['helpTarget']==target
            print('help',job['attackPower'],job['defendPower'],job['endTime']-job['startTime'],flush=True)
            self.ui('LeaveClick')
            time.sleep(.75)
            self.leave()
        self.settlement(uid,p['id'],target)

    def raid(self):
        with self.video('raid'):
            self.open_land()
            if self.view()['pages'][12]: self.action(14)
            self.tap(0)
            _,v=self.mark('neighbors')
            land=v['manor']
            uid=next(i for i in land['neighborIds'] if any(q['attacker']==0 and q['protectUntil']<=land['now'] for y in land['rivals'] if y['uid']==i for q in y['points']))
            self.pointer('GoClick',owner='UIManorRival',identity=uid)
            time.sleep(.8)
            rival=next(y for y in land['rivals'] if y['uid']==uid)
            p=max((q for q in rival['points'] if not q['attacker'] and q['protectUntil']<=land['now']),key=lambda q:(r.config('ManorResource')[str(q['defId'])]['MaxWorkerCount'],q['position']))
            self.slot('locations',p['index'])
            self.tap(3)
            self.ui('QuickClick')
            self.ui('DispatchClick')
            _,v=self.mark('raid-sent')
            j=next(q for y in v['manor']['rivals'] for q in y['points'] if q['attacker']==1)
            print('raid',j['attackPower'],j['defendPower'],j['speed'],j['endTime']-j['startTime'],flush=True)
            self.ui('LeaveClick')
            time.sleep(.7)
            self.leave()
        self.settlement(uid,p['id'],0)
        assert self.previous[1]['daily']['progress']['80008']==1

    def high(self):
        with self.video('high'):
            before=self.previous[1]
            tasks=sorted(set(map(int,before['daily']['progress']))-set(before['daily']['tasks']))
            assert tasks
            self.pointer('OpenClick',owner='UIHomeEntry',identity=202)
            self.pointer('ReceiveClick',task=tasks[0])
            self.close_reward()
            _,v=self.mark('high-tasks')
            score=balance(v,20005)
            assert score==10*len(v['daily']['tasks']) and score>=90
            stage=3 if score>=90 else 2
            self.pointer('Box'+str(stage-1),owner='UIDailyTask')
            self.close_reward()
            _,end=self.mark('high-box')
            assert sorted(end['daily']['stages'])==list(range(1,stage+1))
            assert balance(end,20005)==score
            self.pointer('Box'+str(stage-1),owner='UIDailyTask')
            self.pointer('Preview',owner='UIDailyTask',u=.12,v=.12)
            self.pointer('CloseClick',owner='UIDailyTask',u=.10,v=.045)
            self.home()
            assert self.mark('preview-only')[1]['daily']==end['daily']

    def tall(self):
        with self.video('long',resize=True):
            self.call('MiniwowHomeProbe','SetResolution',1080,2400)
            time.sleep(1)
            self.picture('tall-ready')
            time.sleep(2)
            self.pointer('OpenClick',owner='UIHomeEntry',identity=104)
            time.sleep(1)
            self.close_first()
            self.home()
            self.mark('manual-view')

    def settlement(self,uid,key,target):
        def lookup(v):
            return next((q for q in v['manor']['results'] if q['owner']==uid and q['resourceId']==key),None)
        land=self.previous[1]['manor']
        pending=next((q for y in land['rivals'] if y['uid']==uid for q in y['points'] if q['id']==key),None)
        result=lookup(self.previous[1])
        if not result:
            with self.video('real-clock'):
                assert pending and pending['endTime']>0
                def paid():
                    time.sleep(.7)
                    return lookup(self.progress(True)['save'])
                self.wait(paid,'real endpoint',max(30,(pending['endTime']-pending['startTime'])/1000+30))
        _,v=self.mark('paid')
        result=lookup(v)
        assert result and result['initial']+result['bonus']==result['amount']+result['loss']
        assert result['helpTarget']==target
        assert not any(q['id']==key for y in v['manor']['rivals'] if y['uid']==uid for q in y['points'])
        print('actual outcome',result,flush=True)
        if not target:
            assert result['winner']==1
        assert v['manor']['activeCounts']==self.original['manor']['activeCounts']
        assert v['daily']['progress']['80011' if target else '80008']==1
        if target:assert result['winner']==target

    def encounter(self,event,definition):
        before=self.money()
        stage=definition['BattleID']
        label='stage-'+str(stage)
        _,report,terminal=self.battle(label,event)
        assert report['stageId']==stage and report['attemptId'] not in before['fightReceipts']
        assert terminal['fightReceipts'].count(report['attemptId'])==1
        self.mark('settled-'+label)
        with self.video('return-'+label):
            keys=[k for k,v in terminal['tax']['entries'].items() if v['attemptId']==report['attemptId'] and (v['tax'] or v['materials'])]
            def returned():
                v=self.money()
                return v if all(v['tax']['entries'][k]['submitted'] for k in keys) else None
            delivered=self.wait(returned,'material delivery',200)
            ledger=check_delivery(terminal,delivered)
            self.note('ledger',ledger)
            for item,amount in ledger['delivered'].items():
                if int(item)>=76008:
                    assert balance(delivered,int(item))-balance(terminal,int(item))==amount
            if report['won']:
                before=self.money()
                self.event(label+'-reward',event)
                self.wait(lambda:self.money()['explore']['randomEvents'][event]['status']==3,'event receipt',25)
                after=self.money()
                for item,amount in zip(definition['RewardItemIDs'],definition['RewardAmounts'],strict=True):
                    assert balance(after,item)-balance(before,item)==amount
                self.button('CloseClick')
            self.home()
        self.mark('returned-'+label)
        return report['attemptId']


    def assembly(self):
        before=self.money()
        area=before['explore']['currentAreaId']
        key,event=next((k,e) for k,e in before['explore']['randomEvents'].items()
                       if e['areaId']==area and e['status']==0)
        definition=r.config('ExploreRandomEvent')[str(event['defId'])]
        assert definition['ConsumerAvailable'] and not any(e['status']==1 for e in before['explore']['randomEvents'].values())
        print('event',key,definition['BattleID'],flush=True)
        self.encounter(key,definition)
        assert self.previous[1]['daily']['progress']['80002']==1

    def representative(self):
        self.arguments.deadline=time.monotonic()+900
        self.group=self.current_case=self.arguments.case
        self.sequence=self.misses=0
        self.row_samples={}
        self.original=self.previous[1]
        self.enter(self.arguments.source)
        for op in actions:
            print('START',op,flush=True)
            if op=='voice':
                with self.video('hero'):
                    for method in ['Click','Exits']:
                        print(self.note(method,json.loads(self.call('HeroVoiceProbe',method))),flush=True)
            elif op=='arena':
                with self.video(op):
                    v=self.previous[1]
                    self._participate(v,v['arena']['participation']+1)
                    assert self.previous[1]['daily']['progress']['80004']==1
            else:
                getattr(self,op)()
        self.mark('end')

if __name__=='__main__':
    p,h=terminal()
    name,prev,*actions=sys.argv[1:]
    case='Joint057-'+name
    if prev=='early':
        p=r.ROOT/'assisted/20261215-071941-fedb64a9/checkpoints/00028.json'
        h='7a9214fa6cc40025a398cc1b8d2a3e0db4d12cbab37d045a4a3e4f05bd43a2cf'
        assert r.read(p.parents[1]/'restoration.json')['exactNamespace']
    elif prev!='origin':
        run,=(r.ROOT/('Joint057-'+prev)).iterdir()
        restored=r.read(run/'restoration.json')
        assert restored['exactTyped'] and restored['exactNamespace'] and not restored['backupActive']
        last=json.loads((run/'transactions.jsonl').read_text().splitlines()[-1])
        p,h=Path(last['path']),last['sha256']
    assert not BACKUP.exists() and not (r.ROOT/case).exists() and r.digest(p)==h
    state=ctypes.windll.kernel32.SetThreadExecutionState
    try:
        state(0x80000003)
        r.execute(Joint,case,'Joint057CNew',p,h)
    finally:
        state(0x80000000)
