from hero_route import HeroRoute, build, r, idle, BACKUP, source, sha, json, time, sys

class Acceptance(HeroRoute):
    def independent(self):
        self.home()
        self.current_case=self.group='roster'
        idle(self.previous[1])
        with self.video('roster',True):
            try:
                for height in (1920,2160,2340,2400):
                    self.call('MiniwowHomeProbe','SetResolution',1080,height)
                    self.wait(lambda:r.page(self)['height']==height,'resolution',15)
                    self.note('safe-'+str(height),json.loads(self.call('EquipmentReviewObserver','ApplySafeArea',height==2400)))
                    self.details(57 if height==1920 else 2)
            finally:
                self.call('EquipmentReviewObserver','ApplySafeArea',False)
                self.call('MiniwowHomeProbe','SetResolution',1080,1920)
                self.wait(lambda:r.page(self)['height']==1920,'restore',15)

    def arena(self):
        self.home()
        idle(self.previous[1])
        with self.video('arena'):
            self.pointer('OpenClick',owner='UIHomeEntry',identity=404)
            self.pointer('Enter',owner='UIArena')
            self.pointer('Challenge',owner='UIArena')
            self.pointer('challengeBtn',owner='UIArena',arenaField='offerButtons',slot=4)
            self.pointer('AttackClear',owner='UIArena')
            for hero in (160,166):
                self.pointer('Choose',owner='UIArenaHero',identity=hero)
            time.sleep(1.5)
            self.note('team',self.observe_page('UIArena'))
            self.pointer('AttackConfirm',owner='UIArena')
            self.pointer('Skip',owner='UIArena',click=False,timeout=45)
            time.sleep(6)
            if self.ready('Skip'):
                self.pointer('Skip',owner='UIArena',timeout=5)
            self.pointer('ResultExit',owner='UIArena',timeout=115)
            time.sleep(.7)
            if any(b['name']=='HistoryExit' for b in self.progress()['buttons']):
                self.pointer('HistoryExit',owner='UIArena')
            self.pointer('RankExit',owner='UIArena')
            self.home()
            before=self.previous[1]
            _,after=self.mark('arena')
            assert not after['arena']['pending'] and after['arena']['participation']==before['arena']['participation']+1
            assert before['items']['70041']-after['items']['70041']==1
        self.restart()
        assert self.previous[1]['arena']['participation']==after['arena']['participation']

    def recruit(self):
        self.current_case=self.group='recruit'
        with self.video('recruit'):
            self.heroes.open_call()
            _,before=self.mark('pool')
            assert before['recruit']['callMultiplier']==1 and not before['recruit']['callDrawn']
            old,new,token=self.heroes.draw()
            self.heroes.close('UIRecruitCall')
            self.home()
            _,after=self.mark('draw')
            assert old['items']['81001']==after['items']['81001']+1
            assert token in after['recruit']['callResults'] and not after['recruit']['pendingCall']
        self.restart()
        assert after['recruit']['callResults']==self.previous[1]['recruit']['callResults']
        idle(self.previous[1])

if __name__=='__main__':
    label=sys.argv[2]
    assert __debug__ and label.isalnum() and not BACKUP.exists()
    assert r.digest(source)==sha and r.read(source.parents[1]/'restoration.json')['exactNamespace']
    idle(r.roundtrip(r.read(source))[1])
    if sys.argv[1]=='--build':
        build(label)
    elif sys.argv[1]=='--execute':
        assert not (r.ROOT/label).exists()
        if label.endswith('Draw'):
            Acceptance.independent = Acceptance.recruit
        if label.endswith('Arena'):
            Acceptance.independent = Acceptance.arena
        r.execute(Acceptance,label,label,source,sha)
