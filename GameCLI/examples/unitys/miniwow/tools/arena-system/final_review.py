"""MW-042 R3. One frozen handoff, isolated inputs, no replay of uncertain clicks or clock changes."""
from access import Access, base, execute, digest, read, roundtrip, current, json, time, sys, Path
from late import popup
import traceback

chapter = base.parent/'Continuous/assisted/20261215-071941-fedb64a9/checkpoints/00028.json'
recent = Path(read(Path(read(base/'pre-r3-stop.json')['protection']))['typed'])
cases = [
    ('guide', base/'user-ready.json', '705c8fb85425878da4bf72d087e4e6dfee69a0d768b63b79ba10ff89d7766cf0'),
    ('account', recent, 'af4dac23e135301c44f17a258941a8a257585776e72536f657540888b47d7fa3'),
    ('chapter', chapter, '7a9214fa6cc40025a398cc1b8d2a3e0db4d12cbab37d045a4a3e4f05bd43a2cf')
]


class Review(Access):
    def state(self):
        return json.loads(self.call('MiniwowProgressProbe','Read'))

    def home(self):
        with self.video('check-home'):
            for _ in range(4):
                view=self.wait_read(lambda: v if (v:=self.state())['input'] or v['top'] in
                                    ('UIFirstRecharge','UISevenDaySign') else None,'home or offer',35)
                time.sleep(.65)
                view=self.state()
                if view['top']=='UISevenDaySign':
                    self.pointer('CloseClick',owner='UISevenDaySign',timeout=8)
                elif view['top']=='UIFirstRecharge':
                    assert any(b['name']=='ChargeClick' for b in view['buttons'])
                    self.close_first()
                elif view['input']:
                    return super().home()
                time.sleep(.7)
        raise RuntimeError('Home obstructed')

    def record(self,label):
        data=json.loads(self.call('MiniwowChapterProbe','CapturePreferences'))
        tasks,v=roundtrip(data)
        self.save('snapshot-'+label,data)
        a=v.get('arena') or {}
        money={k:v['items'].get(k,0) for k in ('70041','70042','70008','83008','190003')}
        row=dict(chapter=tasks['chapterId'],money=money,**{k:a.get(k) for k in
                 ('participation','pending','purchased','rank','points','defense','opponents','revision','speedup','exchanged')})
        self.note(label,row)
        print(label,row,flush=True)
        return tasks,v

    def see(self,name):
        return any(b['name']==name for b in self.state()['buttons'])

    def click(self,name,**opts):
        return self.pointer(name,timeout=7,**opts)

    def slot(self,field,i):
        return self.click('',owner='UIArena',arenaField=field,slot=i)

    def rank(self):
        self.click('OpenClick',owner='UIHomeEntry',identity=404)
        self.click('Enter',owner='UIArena')
        self.pointer('Challenge',owner='UIArena',click=False,timeout=8)

    def run_case(self,label,fn):
        print('start',label,flush=True)
        try:
            with self.video(label, self.arguments.case.endswith('-account')):
                fn()
            self.outcomes[label]='passed'
        except Exception:
            self.outcomes[label]=traceback.format_exc()
            print(self.outcomes[label][-240:],flush=True)
            self.inspect('failed-'+label)
            self.picture('failed-'+label)
        self.save('outcomes',self.outcomes)

    def guide(self):
        self.jump(61502)
        keys=['Main/MainPage/Tabs/2','PlayMode/PlayModePage/list/0/enterBtn','PvPArena/PvPRankPage/challengeBtn']
        p='PvPArena/PvPArenaPreparePage/'
        keys += [p+'playerList/4/challengeBtn']+[p+'heroList/'+str(i) for i in range(5)]+[p+'challengeBtn']
        for key in keys:
            self.click(key)
        self.record('submitted')
        self.picture('before-interrupt')
        self.login()
        self.full_restart()
        self.load_observer()
        self.pointer('Speed',click=False,timeout=12)
        self.picture('resumed')
        self.click('Speed')
        time.sleep(.5)
        self.click('Skip')
        self.pointer('ResultExit',click=False,timeout=12)
        self.picture('settled')
        self.click('ResultExit')
        time.sleep(.5)
        if self.see('HistoryExit'):
            self.click('HistoryExit')
        self.click('RankExit')
        self.home()
        t,v=self.record('acknowledged')
        _,start=roundtrip(read(self.output/'snapshot-submitted.json'))
        assert start['arena']['pending']==1 and v['arena']['pending']==0
        assert v['arena']['records']==start['arena']['records'] and v['arena']['participation']==1
        assert all(v['items'].get(k)==start['items'].get(k) for k in ('70041','70042','190003'))
        assert current(t,61502)['status']==1 and not v['items'].get('70041')

    def replay(self):
        _,before=self.record('before-replay')
        self.click('History')
        self.pointer('Play',owner='UIArenaRecord',click=False,timeout=8)
        self.picture('records')
        self.click('Inspect',owner='UIArenaRecord')
        self.picture('stats')
        self.click('StatsExit')
        self.click('Play',owner='UIArenaRecord')
        self.pointer('Skip',click=False,timeout=8)
        time.sleep(3.4)
        self.picture('replay')
        self.click('Skip')
        self.pointer('ResultExit',click=False,timeout=9)
        self.picture('replay-result')
        self.click('ResultExit')
        self.pointer('Challenge',click=False,timeout=6)
        _,after=self.record('after-replay')
        assert before['arena']==after['arena']
        assert all(before['items'].get(k)==after['items'].get(k) for k in ('70041','70042','70008','190003'))

    def trade(self):
        _,before=self.record('before-trade')
        self.click('Shop')
        self.slot('goodsButtons',0)
        self.click('Plus')
        self.picture('unaffordable')
        self.click('ExchangeExit')
        _,cancel=self.record('cancel-trade')
        assert cancel['arena']==before['arena']
        self.slot('goodsButtons',0)
        self.picture('exchange')
        self.click('ExchangeConfirm')
        time.sleep(1.55)
        self.picture('sold')
        self.click('ShopExit')
        _,after=self.record('after-trade')
        assert before['items']['70042']-after['items']['70042']==20
        assert after['items']['83008']==before['items'].get('83008',0)+1
        assert after['arena']['exchanged']['5001']==1

    def defense(self):
        self.click('Defense')
        self.click('DefendClear')
        selected=self.click('Choose',leadingHero=True)
        self.picture('defense')
        self.click('DefendConfirm')
        _,v=self.record('saved-defense')
        assert v['arena']['defense']==[selected['hero']]
        self.click('Defense')
        self.click('DefendClear')
        self.click('DefendExit')
        _,after=self.record('cancel-defense')
        assert v['arena']==after['arena']

    def purchase(self):
        _,before=self.record('no-ticket')
        self.click('Challenge')
        self.slot('offerButtons',0)
        self.picture('short')
        self.click('BuyOpen')
        self.picture('buy-prompt')
        self.click('BuyExit')
        _,cancel=self.record('cancel-buy')
        assert before['arena']==cancel['arena'] and before['items']['70008']==cancel['items']['70008']
        self.click('BuyOpen')
        self.click('BuyConfirm')
        _,paid=self.record('paid-ticket')
        self.click('Refresh')
        _,fresh=self.record('fresh')
        self.slot('offerButtons',1)
        self.click('AttackExit')
        self.click('Challenge')
        self.click('ChallengeExit')
        _,end=self.record('cancel-attack')
        assert paid['items']['70041']==1 and paid['arena']['purchased']==1
        assert before['items']['70008']-paid['items']['70008']==50
        assert paid['items']['70008']-fresh['items']['70008']==10
        assert not set(paid['arena']['opponents']).intersection(fresh['arena']['opponents'])
        assert fresh['arena']==end['arena'] and end['items']['70041']==1

    def awards(self):
        self.click('Reward')
        self.picture('daily')
        self.slot('rewardTabs',1)
        self.picture('weekly')
        self.click('RewardsExit')

    def account(self):
        with self.video('long-screen',True):
            self.call('MiniwowHomeProbe','SetResolution',1080,2400)
            self.note('safe',json.loads(self.call('EquipmentReviewObserver','ApplySafeArea',True)))
            time.sleep(.7)
            self.rank()
            self.picture('rank-safe')
            for name in ('replay','trade','defense','purchase','awards'):
                self.run_case(name,getattr(self,name))
                for back in ('StatsExit','RecordsExit','ExchangeExit','ShopExit','DefendExit','AttackExit',
                             'BuyExit','ChallengeExit','RewardsExit'):
                    if self.see(back):
                        try:
                            self.pointer(back,timeout=1)
                        except RuntimeError:
                            pass
            self.call('EquipmentReviewObserver','ApplySafeArea',False)
            self.call('MiniwowHomeProbe','SetResolution',1080,1920)
            self.click('RankExit')
        _,before=self.record('pre-restart')
        self.login()
        self.full_restart()
        self.load_observer()
        self.home()
        _,after=self.record('post-restart')
        assert before['arena']==after['arena'] and all(before['items'].get(k)==after['items'].get(k)
            for k in ('70041','70042','70008','83008','190003'))

    def chapter(self):
        t,v=self.record('transferred')
        assert t['chapterId']==15 and current(t,61501)['status']==0 and 61501 not in v['receipts']
        assert not {61506,61507,61505}.intersection(r['id'] for r in t['tasks'])
        self.jump(61501)
        self.wait(lambda:self.shown('UIRecruit'),'conversation',45)
        time.sleep(3.5)
        self.picture('talk')
        self.click('ContinueClick')
        time.sleep(.65)
        if self.see('ContinueClick'):
            self.click('ContinueClick')
        self.home()
        t,v=self.record('before-claim')
        assert current(t,61501)['status']==1 and 61501 not in v['receipts']
        self.click('OpenClick',owner='UIHomeEntry',identity=404)
        time.sleep(.45)
        self.picture('still-locked')
        assert not self.shown('UIArena')
        self.visible_task(61501)
        popup(self,61501)
        self.wait(lambda:self.shown('UIFeatureUnlock'),'unlock',12)
        time.sleep(.85)
        self.picture('unlocked')
        self.click('FeatureCloseClick')
        self.click('BackClick')
        self.home()
        t,paid=self.record('first-ticket')
        assert paid['receipts'].count(61501)==1 and paid['items']['70041']==1
        self.jump(61502)
        for i in range(1025003,1025013):
            from late import config
            self.click(config('TaskGuide')[str(i)]['ActionExpression'].split('"')[1])
        self.pointer('ResultExit',click=False,timeout=115)
        self.picture('second-team-result')
        self.click('ResultExit')
        time.sleep(.5)
        if self.see('HistoryExit'):
            self.picture('history')
            self.click('HistoryExit')
        self.click('RankExit')
        self.home()
        t,v=self.record('participated')
        assert current(t,61502)['status']==1 and v['arena']['participation']==1
        self.visible_task(61502)
        popup(self,61502)
        self.click('BackClick')
        self.home()
        t,end=self.record('chapter-end')
        assert current(t,61502)['status']==2 and t['chapterId']==15 and end['receipts'].count(61502)==1
        assert end['items']['70042']==v['items']['70042']+10

    def representative(self):
        self.outcomes={}
        self.enter(self.arguments.source)
        name=self.arguments.case.split('-')[-1]
        self.run_case(name,getattr(self,name))
        assert all(v=='passed' for v in self.outcomes.values()),list(self.outcomes)


if __name__=='__main__':
    assert sys.argv[1:]==['--execute-frozen-R3'] and __debug__
    results={}
    for name,path,h in cases:
        assert digest(path)==h
    for name,path,h in cases:
        try:
            execute(Review,'arena-R3-'+name,'ArenaLastNew',path,h)
            results[name]='completed'
        except Exception:
            traceback.print_exc()
            results[name]='inspect'
        group=base.parent/'Continuous'/('arena-R3-'+name)
        run=sorted(group.iterdir())[-1]
        restored=read(run/'restoration.json')
        assert restored['exactTyped'] and restored['exactNamespace'] and not restored['errors']
        assert not restored['backupActive'] and not restored['recordingPids']
    print(results)
