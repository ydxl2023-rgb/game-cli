"""Tower extension of the existing protected continuous driver. No progress injection."""
from access import Access, execute, HISTORY, HISTORY_SHA, current, popup, balance, digest, read, time, json, Path
import argparse


class Journey(Access):
    def click(self,name,**kw):
        return self.pointer(name,owner='UITower',**kw)

    def capture(self,label):
        time.sleep(.55)
        self.inspect(label)
        if label not in ('2','enterBtn','arena'):
            self.note('bounds-'+label,json.loads(self.call('TowerObservation','Geometry',False)))
        self.picture(label)

    def restart(self,label):
        _,before=self.mark(label+'-before')
        self.login()
        self.full_restart()
        self.load_observer()
        self.home()
        _,after=self.mark(label+'-after')
        assert before['tower']==after['tower'] and before['totems']==after['totems']
        assert all(balance(before,i)==balance(after,i) for i in (70008,70047,610102))

    def open_tower(self):
        self.pointer('OpenClick',owner='UIHomeEntry',identity=404)
        self.pointer('TowerEnter',owner='UIArena')
        self.click('Challenge',click=False)

    def battle(self,first,retry=0):
        _,before=self.mark('offer')
        floor=before['tower']['currentId']
        if first and not retry:
            self.jump(61507)
            for target in ('Main/MainPage/Tabs/2','PlayMode/PlayModePage/list/1/enterBtn',
                           'Dungeon/DungeonMainPage/challengeBtn','Dungeon/DungeonSelectHeroPage/quickBtn',
                           'Dungeon/DungeonSelectHeroPage/startBtn'):
                self.pointer(target,click=False)
                self.capture(target.split('/')[-1])
                self.hit(target)
        else:
            if not retry:
                self.open_tower()
            self.capture('next')
            self.click('Challenge')
            self.capture('restored-team')
            self.click('Start')
        time.sleep(1.6)
        self.capture('fight-'+str(floor))
        _,active=self.mark('playing')
        assert active['tower']['pending']['defId']==floor and balance(active,70047)==balance(before,70047)
        if not first or retry:
            self.click('Skip')
        self.click('Return',click=False,timeout=115)
        self.capture('result-'+str(floor))
        t,won=self.mark('result')
        tower=won['tower']
        assert not tower.get('pending') and tower['won']==active['tower']['pending']['won']
        if not tower['won']:
            assert tower['currentId']==floor and tower['victories']==before['tower']['victories']
            assert won['totems']==before['totems'] and all(balance(won,i)==balance(before,i) for i in (70008,70047))
            self.picture(f'loss-{floor}-{retry}')
            self.click('Return')
            time.sleep(2)
            if retry<3:
                return self.battle(first,retry+1)
            assert not first, 'First floor still blocked'
            return
        assert tower['clearedId']==floor
        assert tower['victories'][str(floor)]==active['tower']['pending']['attemptId']
        assert len(won['totems'])==len(before['totems'])+1 and balance(won,70047)==balance(before,70047)
        if first:
            assert current(t,61507)['status']==1 and balance(won,70008)-balance(before,70008)==10
        self.click('Return')
        time.sleep(2.5)

    def claim_seal(self):
        self.click('Exit')
        self.home()
        _,before=self.mark('claimable')
        self.visible_task(61507)
        popup(self,61507)
        self.pointer('BackClick',owner='UIChapterTask')
        self.home()
        t,v=self.mark('seal')
        assert current(t,61507)['status']==2 and v['receipts'].count(61507)==1
        assert len(v['totems'])==len(before['totems'])+1 and balance(v,610102)==0
        issued=[s for s in v['totems'].values() if s['receipt']=='task:61507']
        assert len(issued)==1 and issued[0]['defId']==10102 and not issued[0]['heroId']

    def sweep(self,n):
        _,before=self.mark('offer-sweep')
        self.click('Sweep')
        for _ in range(n-1):
            self.click('More')
        self.capture('sweep-'+str(n))
        self.click('ConfirmSweep')
        self.click('CloseDrops',click=False,v=.1)
        self.capture('loot-'+str(n))
        self.click('CloseDrops',v=.1)
        _,v=self.mark('swept')
        assert balance(before,70047)-balance(v,70047)==n
        assert v['tower']['sweeps']==before['tower']['sweeps']+n
        assert v['tower']['victories']==before['tower']['victories']
        assert len(v['totems'])==len(before['totems'])+n
        if any(b['name']=='CloseSweep' for b in self.progress()['buttons']):
            self.click('CloseSweep')

    def layout(self):
        with self.video('layout',resize=True):
            self.open_tower()
            try:
                for height in (1920,2160,2340,2400,1920):
                    self.call('MiniwowHomeProbe','SetResolution',1080,height)
                    time.sleep(.9)
                    self.call('TowerObservation','Geometry',True)
                    time.sleep(.6)
                    bounds=self.note('safe-'+str(height),json.loads(self.call('TowerObservation','Geometry',False)))
                    assert bounds['width']==1080 and bounds['height']==height
                    self.picture('map-'+str(height))
                    if height in (1920,2400):
                        self.click('Keys')
                        self.capture('purchase-'+str(height))
                        self.note('dialog-'+str(height),json.loads(self.call('TowerObservation','Geometry',False)))
                        self.click('CloseKeys')
            finally:
                self.call('MiniwowHomeProbe','SetResolution',1080,1920)
                time.sleep(.6)
            self.click('Exit')
            self.home()

    def representative(self):
        try:
            self.arguments.deadline=time.monotonic()+900
            if options.resume in ('pending','natural'):
                return self.resume_report()
            if options.resume=='controls':
                return self.controls()
            if options.resume:
                self.enter(self.arguments.source)
            else:
                self.reach_tower()
                with self.video('tower'):
                    self.battle(True)
                    self.claim_seal()
                self.restart('seal-restart')
            if not options.full:
                return
            if options.resume!='layout':
                self.second()
            self.layout()
            with self.video('trial-return'):
                self.pointer('OpenClick',owner='UIHomeEntry',identity=404)
                self.pointer('Enter',owner='UIArena')
                self.capture('arena')
                self.pointer('RankExit',owner='UIArena')
                self.home()
        except BaseException:
            self.picture('interruption')
            self.inspect('last-view')
            raise

    def controls(self):
        self.enter(self.arguments.source)
        with self.video('controls'):
            def observe():
                return json.loads(self.call('TowerObservation','Geometry',False))
            self.open_tower()
            self.capture('reentry')
            _,before=self.mark('before-controls')
            self.click('Challenge')
            self.capture('staged')
            cards=observe()['cards']
            assert sum(c['selected'] for c in cards)==len(before['tower']['team'])
            assert all(abs(c['opacity']-.5)<.01 for c in cards)
            self.click('hero_0')
            self.capture('removed')
            assert sum(c['selected'] for c in observe()['cards'])==len(before['tower']['team'])-1
            self.click('Quick')
            self.capture('clear')
            assert not any(c['selected'] for c in observe()['cards'])
            hero=observe()['cards'][0]['heroId']
            self.pointer('Choose',owner='UIArenaHero',identity=hero)
            self.capture('manual')
            assert [c['heroId'] for c in observe()['cards'] if c['selected']]==[hero]
            self.click('TradeSelectButton1')
            self.capture('filtered')
            self.click('TradeSelectButton0')
            self.click('Quick')
            self.click('Quick')
            self.capture('quick')
            self.click('CloseTeam')
            self.click('Details')
            self.capture('detail')
            self.click('CloseDetails')
            self.click('Sweep')
            self.capture('slider')
            drag=self.note('drag',json.loads(self.call('TowerObservation','DragSweep')))
            self.capture('dragged')
            assert round(drag['value'])==drag['maxValue'] and drag['before']==1
            self.click('Less')
            self.capture('less')
            assert round(observe()['amounts'][0])==drag['maxValue']-1
            self.click('CloseSweep')
            _,after=self.mark('cancel')
            assert before['tower']==after['tower'] and before['totems']==after['totems']
            self.click('Exit')
            self.home()

    def resume_report(self):
        with self.video('pending'):
            old=self.previous[1]
            report=old['tower']['pending']
            self.login()
            assert not json.loads(self.call('MiniwowRuntimeProbe','Snapshot'))['instances']
            self.call('MiniwowPrebattleProbe','RestoreUser',str(self.arguments.source.resolve()))
            assert json.loads(self.call('MiniwowChapterProbe','CapturePreferences'))==read(self.arguments.source)
            self.call('MiniwowSessionProbe','ClickStart')
            self.wait_read(lambda:self.call('MiniwowPrebattleProbe','IsOpeningReady').lower()=='true','Home',60)
            self.load_observer()
            self.wait(lambda:self.progress()['top'] in ('UITower','UIFirstRecharge','UISevenDaySign'),'resume',30)
            if self.progress()['top']=='UISevenDaySign':
                self.pointer('CloseClick',owner='UISevenDaySign')
            if self.progress()['top']=='UIFirstRecharge':
                self.close_first()
            self.click('Skip',click=False)
            self.capture('replay')
            _,active=self.mark('reloaded-report')
            assert active['tower']['pending']==report
            if options.resume!='natural':
                self.click('Skip')
            self.click('Return',click=False,timeout=115)
            self.capture('replay-result')
            _,end=self.mark('settled')
            assert not end['tower'].get('pending') and end['tower']['won']==report['won']
            assert len(end['totems'])-len(old['totems'])==int(report['won'])
            assert balance(end,70047)==balance(old,70047)
            if report['won']:
                assert end['tower']['victories'][str(report['defId'])]==report['attemptId']
            else:
                assert end['tower']['victories']==old['tower']['victories']
            self.click('Return')
            self.click('Exit')
            self.home()

    def second(self):
        with self.video('second-floor'):
            self.battle(False)
            self.click('Sweep')
            self.click('CloseSweep')
            self.click('Keys')
            self.capture('keys')
            _,v=self.mark('before-buy')
            self.click('Purchase')
            time.sleep(.6)
            _,paid=self.mark('after-buy')
            assert balance(paid,70047)==balance(v,70047)+1 and balance(paid,70008)==balance(v,70008)-100
            self.click('CloseKeys')
            self.sweep(1)
            self.sweep(2)
            _,empty=self.mark('empty')
            if balance(empty,70047)==0:
                self.click('Sweep')
                self.click('ConfirmSweep')
                self.capture('insufficient')
                self.click('CloseSweep')
                _,end=self.mark('declined')
                assert end['totems']==empty['totems'] and end['tower']==empty['tower']
            self.click('Exit')
            self.home()
        self.restart('sweep-restart')


if __name__=='__main__':
    parser=argparse.ArgumentParser()
    parser.add_argument('--observer',required=True)
    parser.add_argument('--source',type=Path,default=HISTORY)
    parser.add_argument('--sha256',default=HISTORY_SHA)
    parser.add_argument('--full',action='store_true')
    parser.add_argument('--resume',choices=['second','layout','pending','natural','controls'])
    parser.add_argument('--case',default='tower-preflight')
    options=parser.parse_args()
    assert __debug__ and digest(options.source)==options.sha256
    execute(Journey,options.case,options.observer,options.source,options.sha256)
