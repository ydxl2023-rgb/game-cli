"""R2 affected paths on protected branches. No changes to the source save."""
import time
from explore import Explore, main


class Verify(Explore):
    def combat(self, rescue, small=False):
        before=self.run_state()
        original=before['ap']
        self.tap('saveBtn' if rescue else 'fightBtn')
        self.tap('upBtn')
        self.picture('full-deploy')
        if small:
            for team in range(3):
                for col in range(4,0,-1):
                    self.pointer(f'heroCom{team}_{col}',owner='UIManorDungeonDialogs',timeout=5)
            self.picture('manual')
        self.tap('battleBtn')
        self.mark('paid')
        report=self.run_state()['pending']
        assert report and before['cells'][before['curPos']]['battleId']==report['stageId']
        assert original>self.run_state()['ap']
        self.tap('speedBtn')
        time.sleep(1.8)
        self.picture('live')
        if not small:
            self.tap('jumpBtn')
        self.pointer('bg',owner='UIManorDungeonDialogs',u=.09,v=.08,timeout=100,click=False)
        self.picture('result')
        time.sleep(1.1)
        self.tap('bg',u=.09,v=.08)
        time.sleep(1.25)
        self.mark('resolved')
        assert not self.run_state()['pending']
        return report['won']

    def hire(self):
        roster=self.previous[1]['manor']['workers']
        self.tap('recruitBtn')
        self.tap('confirmBtn')
        for i in range(3):
            self.picture('roster-'+str(i))
            self.pointer('fireBtn',owner='UIManorDungeonDismiss',dismissRow=0,timeout=6)
            time.sleep(.5)
            self.tap('confirmBtn')
            _,v=self.mark('dismiss-'+str(i))
            assert len(v['manor']['workers'])==len(roster)-1-i
        self.tap('deployBtn')
        _,v=self.mark('hire')
        assert self.run_state()['cells'][12]['status']==5 and len(v['manor']['workers'])==4

    def representative(self):
        self.arguments.deadline=float('inf')
        self.misses=0
        self.row_samples={}
        self.enter(self.arguments.source)
        with self.video('recheck'):
            self.resume_map()
            run=self.run_state()
            if run['level']==10:
                self.picture('gate')
                if not self.combat(False,True):
                    self.picture('retry')
                    assert self.combat(False)
                assert self.run_state()['mainId']==2
            elif run['level']==2:
                self.tap('checkBox1')
                self.tap('saveBtn')
                self.picture('denied')
                self.tap('checkBox0')
                assert self.combat(True)
                self.hire()
                self.walk(14)
                if self.run_state()['cells'][14]['status']==3:
                    self.tap('cancelBtn')
            elif run['level']==3:
                self.walk(24)
            self.tap('closeBtn','Main')
            self.tap('cancelBtn')
            self.leave()
        self.restart()


if __name__=='__main__':
    main(Verify)
