"""One explicitly authorized focused review after R3. Reuses protected local fixtures only."""
from final_review import Review, base, cases, json, time, sys, execute, digest, read, traceback

win = base.parent/'Continuous/arena-R3-chapter/20261216-084230-c0185392/snapshot-chapter-end.json'
inputs = [cases[1], ('victory', win, 'fc444221efea92a8364c471a2600d94672316525be4b449118a4cde2458cbdcc')]


class Focus(Review):
    def observe_ui(self, key, inset=False):
        row=json.loads(self.call('ArenaObservation','Presentation',inset))
        self.save('view-'+key,row)
        print(key,row,flush=True)
        return row

    def stats(self,key):
        self.pointer('StatsExit',click=False,timeout=7)
        self.picture(key)
        self.views.append(self.observe_ui(key))
        if key=='history':
            self.slot('statTabs',1)
            self.slot('sideButtons',1)
            self.slot('metricButtons',2)
            self.picture('detail')
            self.detail=self.observe_ui('detail')
            self.slot('statTabs',0)
            self.picture('returned')
            self.views.append(self.observe_ui('returned'))
        self.click('StatsExit')

    def review(self):
        _,before=self.record('before')
        self.views=[]
        self.click('History')
        self.click('Inspect',owner='UIArenaRecord')
        self.stats('history')
        self.click('Play',owner='UIArenaRecord')
        self.click('Skip')
        self.pointer('ResultExit',click=False,timeout=15)
        self.picture('result')
        self.click('Statistic',owner='UIArena')
        self.stats('settlement')
        self.click('ResultExit')
        self.pointer('Challenge',click=False,timeout=7)
        _,after=self.record('after')
        assert before['arena']==after['arena'] and before['items']==after['items']
        won=before['arena']['points']==1030
        assert won==self.arguments.case.endswith('victory')
        for row in self.views:
            assert row['backgrounds']==[won,not won]
            assert row['badges']==(['jjc_bg_8','jjc_bg_9'] if won else ['jjc_bg_9','jjc_bg_8'])
            assert row['fills']==(['jjc_bg_12','jjc_bg_11'] if won else ['jjc_bg_11','jjc_bg_12'])*3
        assert self.detail['backgrounds']==[False,False]

    def prompt(self):
        _,before=self.record('shortage')
        self.click('Challenge')
        self.slot('offerButtons',0)
        self.picture('short')
        short=self.observe_ui('short')
        self.click('BuyOpen')
        self.picture('buy-prompt')
        opened=self.observe_ui('prompt')
        time.sleep(.65)
        self.picture('buy-stable')
        self.click('BuyExit')
        _,cancel=self.record('cancel')
        self.click('BuyOpen')
        self.click('BuyConfirm')
        _,paid=self.record('paid')
        assert short['notice'] and not opened['notice']
        assert cancel['arena']==before['arena'] and cancel['items']==before['items']
        assert paid['items']['70041']==1 and paid['arena']['purchased']==1
        assert before['items']['70008']-paid['items']['70008']==50

    def examine(self):
        long=self.arguments.case.endswith('account')
        native=json.loads(self.call('ArenaObservation','Native'))
        self.save('native',native)
        if long:
            self.call('MiniwowHomeProbe','SetResolution',1080,2400)
            time.sleep(.8)
        try:
            self.rank()
            self.observe_ui('rank',long)
            self.run_case('review',self.review)
            if long:
                self.run_case('prompt',self.prompt)
                row=self.observe_ui('insets')
                assert row['height']==2400 and abs(row['bottom']-64)<.1 and abs(row['top']-96)<.1
            assert not native['errors']
        finally:
            if long:
                self.call('MiniwowHomeProbe','SetResolution',1080,1920)
                time.sleep(.6)

    account=examine
    victory=examine


if __name__=='__main__':
    assert __debug__ and sys.argv[1:]==['--execute-focused']
    assert all(digest(path)==h for _,path,h in inputs)
    for label,path,h in inputs:
        name='arena-focused-'+label
        try:
            execute(Focus,name,'ArenaFocusedNew',path,h)
        except Exception:
            traceback.print_exc()
        run=sorted((base.parent/'Continuous'/name).iterdir())[-1]
        restored=read(run/'restoration.json')
        assert restored['exactTyped'] and restored['exactNamespace'] and not restored['errors']
        assert not restored['backupActive'] and not restored['recordingPids']
        print(name,run,read(run/'outcomes.json'),flush=True)
