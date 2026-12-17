"""Affected cases on separate historical branches. Never select hidden outcomes."""
import time
from recheck import Verify, main


class Edges(Verify):
    def gate(self):
        for i in range(12):
            self.tap('cancelBtn')
            self.tap('','Main',realmGrid=3)
            self.tap('','Main',realmGrid=4)
            self.mark('revisit-'+str(i))
            assert self.run_state()['ap']==82-6*(i+1)
        self.tap('fightBtn')
        self.tap('battleBtn')
        self.mark('last-fee')
        assert self.run_state()['ap']==0
        time.sleep(1.5)
        self.tap('jumpBtn')
        self.tap('bg',u=.09,v=.08)
        self.mark('depleted')
        assert self.run_state()['level']==10
        self.picture('reopened-gate')
        self.tap('fightBtn')
        self.picture('insufficient')
        self.tap('cancelBtn')

    def sweep_worker(self):
        self.tap('freeBtn','Worker')
        self.tap('checkBox1')
        self.tap('saveBtn')
        self.picture('no-badge')
        self.tap('checkBox0')
        self.tap('saveBtn')
        self.tap('battleBtn')
        self.mark('debit')
        assert self.run_state()['pending']
        time.sleep(2)
        self.tap('jumpBtn')
        self.tap('bg',u=.09,v=.08)
        self.mark('rescued')
        assert self.run_state()['cells'][0]['status']==4
        self.picture('sweep-return')
        self.tap('recruitBtn','Worker')
        self.tap('cancelBtn')
        self.tap('endBtn')
        self.mark('ended')
        assert not self.run_state()

    def representative(self):
        self.arguments.deadline=float('inf')
        self.misses=0
        self.row_samples={}
        self.enter(self.arguments.source)
        with self.video('edge'):
            self.resume_map()
            run=self.run_state()
            if run['sweep']:
                self.sweep_worker()
            else:
                if run['level']==10:
                    self.gate()
                elif run['level']==2:
                    self.hire()
                elif run['cells'][run['curPos']]['status']==6:
                    self.tap('choiceBtn2')
                    self.mark('worker-choice')
                    assert self.run_state()['cells'][24]['status']==3
                    self.tap('checkBox1')
                    self.tap('saveBtn')
                    self.picture('denial')
                    self.tap('cancelBtn')
                else:
                    self.walk(24)
                self.tap('closeBtn','Main')
                self.tap('cancelBtn')
            self.leave()
        self.restart()


if __name__=='__main__':
    main(Edges)
