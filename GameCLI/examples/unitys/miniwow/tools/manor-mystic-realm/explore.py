"""Continuation of the legitimate 62810 checkpoint, using only live controls."""
import time
import json
from play import Driver, main


class Explore(Driver):
    def battle(self, rescue):
        run=self.run_state()
        if not run.get('pending'):
            self.tap('saveBtn' if rescue else 'fightBtn')
            self.tap('upBtn')
            self.picture('formation')
            self.tap('battleBtn')
        self.tap('speedBtn')
        self.mark('in-combat')
        report=self.run_state()['pending']
        assert len(report['formation'])==3
        time.sleep(3)
        self.picture('three-lanes')
        self.tap('jumpBtn')
        self.picture('battle-end')
        self.tap('bg',u=.1,v=.08)
        time.sleep(1.2)
        self.mark('result')
        assert not self.run_state().get('pending')
        if report['won'] and rescue:
            self.picture('recruit')
            self.tap('cancelBtn')

    def sizes(self):
        try:
            for height,safe in [(1920,False),(2160,False),(2340,False),(2400,False),(2400,True)]:
                label='size-'+str(height)+('-safe' if safe else '')
                self.call('MiniwowHomeProbe','SetResolution',1080,height)
                time.sleep(.6)
                self.note(label+'-insets',json.loads(self.call('EquipmentReviewObserver','ApplySafeArea',safe)))
                time.sleep(.45)
                view=self.view(label)
                assert (view['width'],view['height'])==(1080,height)
                self.picture(label)
                if height in (1920,2400):
                    self.tap('tipsBtn','Main')
                    self.picture(label+'-tips')
                    self.tap('knowBtn')
        finally:
            self.call('EquipmentReviewObserver','ApplySafeArea',False)
            self.call('MiniwowHomeProbe','SetResolution',1080,1920)
            time.sleep(.7)

    def settle(self):
        self.tap('closeBtn','Main')
        self.tap('confirmBtn')
        _,v=self.mark('settled')
        assert self.run_state()['settled']
        self.picture('overview')
        self.tap('recordBtn')
        self.picture('record')
        self.tap('coverBtn')
        self.tap('confirmBtn')
        _,saved=self.mark('saved')
        record=saved['mysticRealm']['record']
        assert record['ap']==v['mysticRealm']['run']['rescueAp']
        assert not self.run_state() and saved['items']==v['items']
        self.start_page()
        self.tap('sweepBtn','Start')
        self.picture('sweep')
        self.tap('sweepBtn')
        _,swept=self.mark('swept')
        assert self.run_state()['sweep'] and self.run_state()['ap']==record['ap']
        for k,n in record['items'].items():
            assert swept['items'][k]==saved['items'].get(k,0)+n
        self.picture('sweep-workers')
        self.tap('endBtn')
        self.picture('sweep-rewards')
        self.tap('closeBtn',u=.06,v=.12)
        _,end=self.mark('ended')
        assert not self.run_state() and end['items']==swept['items']
        self.leave()

    def representative(self):
        self.arguments.deadline=float('inf')
        self.misses=0
        self.row_samples={}
        self.enter(self.arguments.source)
        with self.video('worker-fight'):
            self.resume_map()
            run=self.run_state()
            if run['level']==2:
                if run['curPos']!=12:
                    self.walk(12)
                self.battle(True)
        with self.video('floors'):
            while self.run_state()['mainId']==1:
                level=self.run_state()['level']
                self.walk(self.exit_tile())
                if level==10:
                    self.battle(False)
                    break
                assert self.run_state()['level']==level+1
        with self.video('settlement-sweep'):
            self.settle()
        self.restart()


if __name__=='__main__':
    main(Explore)
