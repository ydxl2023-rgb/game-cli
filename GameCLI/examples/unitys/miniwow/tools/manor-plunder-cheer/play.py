"""Protected UI continuation. Reuses the previous driver's guard, video and exact restoration."""
from checkpoint050 import check,source,r
from pathlib import Path
import sys,time,json
from collections import Counter

class Plunder(r.Mystic):
    def mark(self,label):
        raw=json.loads(self.call('MiniwowChapterProbe','CapturePreferences'))
        task,v=r.roundtrip(raw)
        old,before=self.previous
        self.serial+=1
        path=self.checkpoints/f'{self.serial:05}.json'
        r.publish(path,raw)
        assert r.read(path)==raw
        chapter=task['chapterId']
        record=dict(label=label,path=str(path),parent=self.parent,sha256=r.digest(path),
                    chapter=chapter,receipts=v['receipts'],passed=v['passedStages'])
        self.journal('transactions',**record)
        self.note('checkpoint',record)
        self.parent=record['sha256']
        self.previous=task,v
        print(label,self.parent,flush=True)
        assert old['chapterId']<=chapter<=33
        issued=[t['id'] for t in task['tasks']]
        assert len(set(issued))==len(issued)
        for n in range(28,chapter+1):
            original=r.config('TaskChapter')[str(n)]['TaskIDs']
            assert [i for i in issued if i in original]==original
        assert set(i for i in issued if i>=62801)=={i for n in range(28,chapter+1) for i in r.config('TaskChapter')[str(n)]['TaskIDs']}
        for row in old['tasks']:
            if row['status']==2:
                assert all(r.current(task,row['id']).get(k)==row.get(k) for k in ('status','progress','forgeBaseline','forgeCarry'))
        assert Counter(v['receipts'])>=Counter(before['receipts'])
        assert len(set(v['receipts']))==len(v['receipts'])
        assert Counter(v['fightReceipts'])>=Counter(before['fightReceipts'])
        assert set(v['passedStages'])>=set(before['passedStages'])
        assert v['mysticRealm']['run']==self.original['mysticRealm']['run']
        assert v['campaign']==self.original['campaign']
        for i in issued:
            if i>=62801:
                assert v['receipts'].count(i)==int(r.current(task,i)['status']==2)
        return task,v

    def picture(self,label):
        self.cli('screenshot','--dst',str(self.output/(label+'.png')))

    def tap(self,index):
        self.slot('plunderButtons',index)
        time.sleep(.42)

    def representative(self):
        self.arguments.deadline=time.monotonic()+1200
        self.original=self.previous[1]
        self.misses=0
        self.row_samples={}
        self.enter(self.arguments.source)
        try:
            if self.arguments.case.endswith('Layouts'):
                return self.dimensions()
            if self.arguments.case.endswith('Queue'):
                return self.queue()
            if self.arguments.case.endswith('Support'):
                return self.support()
            if self.arguments.case.endswith('Defense'):
                return self.defense()
            if self.arguments.case.endswith('Cheer'):
                return self.cheer()
            with self.video('territory'):
                self.open_land()
                self.picture('own')
                self.tap(0)
                self.picture('search')
                assert self.view('search')['pages'][14]
                _,v=self.mark('neighbors')
                land=v['manor']
                uid=land['neighborIds'][0]
                self.pointer('GoClick',owner='UIManorRival',identity=uid,timeout=10)
                time.sleep(.8)
                self.picture('visit')
                rival=next(y for y in land['rivals'] if y['uid']==uid)
                p=max((q for q in rival['points'] if not q['attacker']),key=lambda q:(r.config('ManorResource')[str(q['defId'])]['MaxWorkerCount'],q['position']))
                self.slot('locations',p['index'])
                self.picture('detail')
                self.tap(3)
                self.ui('QuickClick')
                self.picture('estimate')
                _,v=self.mark('preview')
                assert not any(q['attacker']==1 for y in v['manor']['rivals'] for q in y['points'])
                self.ui('DispatchClick')
                _,v=self.mark('dispatch')
                job=next(q for y in v['manor']['rivals'] for q in y['points'] if q['attacker']==1)
                assert job['owner']==uid and job['id']==p['id'] and job['workers']
                print('dispatch',job['attackPower'],job['defendPower'],job['speed'],job['endTime']-job['startTime'],flush=True)
                self.picture('moving')
                self.slot('locations',p['index'])
                if self.arguments.case.endswith('Cards'):
                    self.tap(3)
                    self.tap(10)
                    self.tap(18)
                    self.picture('price')
                    self.tap(14)
                    _,bought=self.mark('purchase')
                    assert bought['items']['83023']==1 and bought['items']['70008']==v['items']['70008']-30
                    self.tap(18)
                    self.picture('card-preview')
                    self.dismiss(2)
                    _,cancelled=self.mark('cancel-edit')
                    assert cancelled['items']['83023']==1
                    self.slot('locations',p['index'])
                    self.tap(3)
                    self.tap(10)
                    self.tap(18)
                    self.ui('DispatchClick')
                    _,boosted=self.mark('boosted')
                    assert not boosted['items'].get('83023',0)
                    assert any(q['id']==p['id'] and q['cards']==1 for y in boosted['manor']['rivals'] for q in y['points'])
                    self.slot('locations',p['index'])
                self.tap(4)
                self.dismiss(1)
                _,v=self.mark('invited')
                self.ui('LeaveClick')
                time.sleep(.6)
                self.picture('return')
                self.leave()
            self.restart()
            _,v=self.mark('restored-queue')
            self.settlement(uid,p['id'],0)
            with self.video('history'):
                self.open_land()
                if self.view()['pages'][12]:
                    self.action(14)
                self.tap(19)
                self.picture('log')
                self.tap(20)
                self.leave()
            self.restart()
            _,v=self.mark('final')
            assert sum(y['owner']==uid and y['resourceId']==p['id'] for y in v['manor']['results'])==1
        except BaseException:
            self.picture('stop')
            self.inspect('stop-state')
            raise


    def queue(self):
        with self.video('cards-queue'):
            self.open_land()
            _,v=self.mark('incoming')
            home=next(q for q in v['manor']['points'] if q['attacker'])
            self.slot('locations',home['index'])
            self.tap(8)
            self.tap(14)
            _,bought=self.mark('bought-kick')
            assert bought['items']['83024']==1 and bought['items']['70008']==v['items']['70008']-60
            self.tap(14)
            time.sleep(2.4)
            _,kicked=self.mark('kick')
            q=next(q for q in kicked['manor']['points'] if q['id']==home['id'])
            assert not q['attacker'] and q['protectUntil']>kicked['manor']['now']
            self.slot('locations',q['index'])
            self.picture('kicked')
            self.dismiss(1)
            self.tap(0)
            _,v=self.mark('target')
            uid,p=next((y['uid'],q) for y in v['manor']['rivals'] for q in y['points'] if q['invitedAt'])
            self.pointer('GoClick',owner='UIManorRival',identity=uid)
            self.slot('locations',p['index'])
            self.tap(9)
            self.tap(14)
            _,paid=self.mark('bought-insert')
            assert paid['items']['83025']==1 and paid['items']['70008']==v['items']['70008']-45
            self.tap(14)
            self.ui('QuickClick')
            self.ui('DispatchClick')
            time.sleep(2.4)
            _,v=self.mark('insert')
            replaced=next(q for y in v['manor']['rivals'] for q in y['points'] if q['id']==p['id'])
            assert replaced['attacker']==1 and not replaced['invitedAt'] and not v['items'].get('83025',0)
            self.ui('LeaveClick')
            self.action(0)
            time.sleep(.6)
            self.picture('queue-home')
            self.pointer('VisitClick',owner='UIManorQueue',identity=p['id'])
            self.picture('queue-visit')
            self.action(0)
            time.sleep(.5)
            self.picture('queue-foreign')
            self.pointer('RecallClick',owner='UIManorQueue',identity=p['id'])
            self.action(4)
            _,v=self.mark('recall')
            point=next(q for y in v['manor']['rivals'] for q in y['points'] if q['id']==p['id'])
            assert not point['workers'] and not point['attacker'] and point['initial']==replaced['initial']
            self.picture('queue-released')
            self.dismiss(3)
            self.ui('LeaveClick')
            self.leave()

    def support(self):
        for turn in range(12):
            with self.video('aid-'+str(turn)):
                self.open_land()
                self.tap(0)
                _,v=self.mark('offers-'+str(turn))
                land=v['manor']
                offer=next(((y['uid'],q) for y in land['rivals'] if y['uid'] in land['neighborIds']
                        for q in y['points'] if q['invitedAt']),None)
                if not offer:
                    self.tap(1)
                    self.leave()
                    continue
                uid,p=offer
                attack=p['attackPower']<p['defendPower']
                target=p['attacker'] if attack else uid
                if attack:
                    self.pointer('GoClick',owner='UIManorRival',identity=uid)
                    time.sleep(.65)
                    self.slot('locations',p['index'])
                    self.tap(4)
                else:
                    self.pointer('InviteClick',owner='UIManorRival',identity=uid)
                time.sleep(.75)
                self.tap(12)
                time.sleep(.5)
                weak=min(land['workers'],key=lambda w:w['power'])['id']
                selected=self.view()['selection'][0]
                self.pointer('ChooseClick',owner='UIManorWorker',identity=selected)
                time.sleep(.65)
                empty=self.view('no-helper-'+str(turn))
                self.picture('no-helper-'+str(turn))
                assert not empty['selection'] and empty['attackTotal']==str(p['attackPower'])
                assert empty['defenseTotal']==str(p['defendPower'])
                print('empty aid',p['id'],empty['attackTotal'],empty['defenseTotal'])
                self.pointer('ChooseClick',owner='UIManorWorker',identity=weak)
                self.ui('DispatchClick')
                _,v=self.mark('aid-sent-'+str(turn))
                job=next(q for y in v['manor']['rivals'] for q in y['points'] if q['id']==p['id'])
                assert job['helpTarget']==target
                print('aid',turn,uid,target,job['attackPower'],job['defendPower'],job['speed'])
                self.picture('aid-'+str(turn))
                if job['speed'] and (job['speed']>0)==attack and job['endTime']-job['startTime']<420000:
                    query=lambda:next((a for a in self.progress(True)['save']['manor']['results'] if a['resourceId']==p['id']),None)
                    outcome=self.wait(query,'actual unsuccessful help',435)
                    print('lost support',outcome)
                    assert outcome['helpTarget']==target and outcome['winner']!=target
                    _,settled=self.mark('lost-help')
                    assert not settled['manor']['activeCounts'].get('64224',0)
                    assert not any(q['workers'] for y in settled['manor']['rivals'] for q in y['points'])
                    self.ui('LeaveClick')
                    self.tap(19)
                    self.picture('defeat-log')
                    self.tap(20)
                    self.leave()
                    break
                self.action(0)
                self.pointer('RecallClick',owner='UIManorQueue',identity=p['id'])
                self.action(4)
                self.dismiss(3)
                _,v=self.mark('withdrawn-'+str(turn))
                assert not any(q['workers'] for y in v['manor']['rivals'] for q in y['points'])
                self.ui('LeaveClick')
        if self.view()['open']:
            with self.video('aid-exit'):
                self.leave()
        self.restart()
        _,v=self.mark('after-support')
        assert not v['manor']['activeCounts'].get('64224',0)

    def defense(self):
        with self.video('defense'):
            self.open_land()
            _,v=self.mark('incoming')
            point=next(q for q in v['manor']['points'] if q['attacker'])
            self.slot('locations',point['index'])
            self.picture('counter')
            self.ui('DefendClick')
            self.ui('QuickClick')
            self.ui('DispatchClick')
            _,v=self.mark('defending')
            job=next(q for q in v['manor']['points'] if q['id']==point['id'])
            assert job['workers'] and job['attacker']==point['attacker']
            self.picture('guards')
            self.slot('locations',point['index'])
            self.tap(5)
            self.dismiss(1)
            _,v=self.mark('help-called')
            job=next(q for q in v['manor']['points'] if q['id']==point['id'])
            print('defending',job['attackPower'],job['defendPower'],job['speed'],job['endTime']-job['startTime'])
            assert job['endTime']>0
            def done():
                return next((a for a in self.progress(True)['save']['manor']['results'] if a['resourceId']==point['id']),None)
            outcome=self.wait(done,'defense endpoint',min(420,30+(job['endTime']-job['startTime'])/1000))
            print('defense outcome',outcome)
            self.mark('defended')
            time.sleep(1)
            self.picture('defense-paid')
            if self.view()['pages'][12]:
                self.action(14)
            self.leave()
        self.restart()
        _,v=self.mark('restore-defense')
        assert [a for a in v['manor']['results'] if a['resourceId']==point['id']]==[outcome]

    def dimensions(self):
        with self.video('dimensions',True):
            self.open_land()
            try:
                for height,safe in [(1920,False),(2160,False),(2340,False),(2400,False),(2400,True)]:
                    label='size-'+str(height)+('-safe' if safe else '')
                    self.call('MiniwowHomeProbe','SetResolution',1080,height)
                    time.sleep(.65)
                    self.note(label+'-insets',json.loads(self.call('EquipmentReviewObserver','ApplySafeArea',safe)))
                    time.sleep(.5)
                    view=self.view(label)
                    assert (view['width'],view['height'])==(1080,height)
                    self.picture(label+'-land')
                    self.tap(0)
                    self.picture(label+'-list')
                    self.tap(1)
                self.call('EquipmentReviewObserver','ApplySafeArea',False)
                self.call('MiniwowHomeProbe','SetResolution',1080,1920)
                time.sleep(.9)
                self.tap(0)
                self.picture('size-return')
                _,v=self.mark('reopened-list')
                uid=v['manor']['neighborIds'][0]
                self.pointer('GoClick',owner='UIManorRival',identity=uid,neighborIndex=0,timeout=10)
                time.sleep(.7)
                self.picture('size-visited-'+str(uid))
                self.ui('LeaveClick')
                time.sleep(.6)
                self.tap(0)
                enemy=next(y['uid'] for y in v['manor']['rivals'] if y['time'])
                self.pointer('TopClick',owner='UIManorRival',identity=enemy)
                _,pinned=self.mark('pinned')
                assert any(y['uid']==enemy and y['star'] for y in pinned['manor']['rivals'])
                self.picture('pin')
                self.tap(1)
            finally:
                self.call('EquipmentReviewObserver','ApplySafeArea',False)
                self.call('MiniwowHomeProbe','SetResolution',1080,1920)
                time.sleep(.75)
            self.leave()

    def settlement(self,uid,key,target):
        def lookup(v):
            return next((q for q in v['manor']['results'] if q['owner']==uid and q['resourceId']==key),None)
        result=lookup(self.previous[1])
        if not result:
            with self.video('real-clock'):
                self.wait(lambda:lookup(self.progress(True)['save']),'real endpoint',180)
        _,v=self.mark('paid')
        result=lookup(v)
        assert result and result['initial']+result['bonus']==result['amount']+result['loss']
        assert result['helpTarget']==target
        assert not any(q['id']==key for y in v['manor']['rivals'] if y['uid']==uid for q in y['points'])
        print('actual outcome',result,flush=True)
        if not target:
            assert result['winner']==1
        assert not v['manor']['activeCounts'].get('62908',0) and not v['manor']['activeCounts'].get('64224',0)

    def cheer(self):
        with self.video('help'):
            self.open_land()
            self.tap(0)
            _,v=self.mark('help-search')
            land=v['manor']
            rival=next(y for y in land['rivals'] if y['uid'] in land['neighborIds'] and any(q['invitedAt'] for q in y['points']))
            uid=rival['uid']
            p=next(q for q in rival['points'] if q['invitedAt'])
            target=uid
            if p['attackPower']<p['defendPower']:
                self.pointer('GoClick',owner='UIManorRival',identity=uid,timeout=10)
                time.sleep(.7)
                self.slot('locations',p['index'])
                target=p['attacker']
            for confirm in (False,True):
                if target==uid:
                    self.pointer('InviteClick',owner='UIManorRival',identity=uid,timeout=10)
                else:
                    self.tap(4)
                time.sleep(.75)
                self.picture('confirmation-'+str(confirm))
                self.tap(12 if confirm else 11)
                if not confirm:
                    _,no=self.mark('cancel')
                    assert not any(q['workers'] for y in no['manor']['rivals'] for q in y['points'])
            self.picture('help-team')
            assert len(self.view('help-team')['selection'])==1
            weak=min(land['workers'],key=lambda w:w['power'])['id']
            selected=self.view()['selection'][0]
            if selected!=weak:
                for worker in [selected,weak]:
                    self.pointer('ChooseClick',owner='UIManorWorker',identity=worker,timeout=9)
            self.ui('DispatchClick')
            _,v=self.mark('help-dispatched')
            job=next(q for y in v['manor']['rivals'] for q in y['points'] if q['helpTarget'])
            assert job['owner']==uid and job['helpTarget']==target and job['id']==p['id']
            assert not any(x['resourceId']==job['id'] for x in v['manor']['results'])
            print('help',job['attackPower'],job['defendPower'],job['endTime']-job['startTime'],flush=True)
            self.picture('helping')
            self.ui('LeaveClick')
            self.leave()
        self.restart()
        self.settlement(uid,p['id'],target)
        self.restart()

if __name__=='__main__':
    check()
    if len(sys.argv)>1:
        case,label=sys.argv[1:]
        assert case.startswith('Plunder-') and not (r.ROOT/case).exists()
        r.execute(Plunder,case,label,source,r.digest(source))
