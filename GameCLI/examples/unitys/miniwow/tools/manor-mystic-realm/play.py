"""Native, protected pointer route. Reads only the checkpoint issued by gameplay."""
from route049 import Mystic, main, current, page, ready, press, balance
import time
import json


class Driver(Mystic):
    def tap(self, name, screen='Dialogs', **kw):
        self.pointer(name, owner='UIManorDungeon'+screen, timeout=8, **kw)
        time.sleep(.55)

    def start_page(self):
        self.open_land()
        self.ui('FunctionButton0')
        time.sleep(.75)

    def resume_map(self):
        self.start_page()
        self.tap('backBtn','Start')
        time.sleep(1)

    def run_state(self):
        return self.previous[1]['mysticRealm']['run']

    def walk(self, target):
        while self.run_state()['curPos'] != target:
            run=self.run_state()
            pos=run['curPos']
            dst=pos+(1 if pos%5<target%5 else -1) if pos%5!=target%5 else pos+(5 if target>pos else -5)
            tile=run['cells'][dst]
            self.tap('','Main',realmGrid=dst)
            if tile['nodeType']==2:
                time.sleep(1.6)
            self.mark('step-'+str(run['sceneId'])+'-'+str(dst))
            after=self.run_state()
            if after['sceneId']!=run['sceneId']:
                assert tile['nodeType']==2
                return
            assert after['curPos']==dst
            if tile['status']==1 and tile['nodeType']==3 and after['cells'][dst]['nodeType'] not in (4,8):
                self.tap('continueBtn')
            if after['cells'][dst]['status']==6:
                self.tap('choiceBtn0')
                self.mark('chosen')
                if self.run_state()['cells'][dst]['nodeType'] not in (4,8):
                    self.tap('continueBtn')
            if self.run_state()['cells'][dst]['status'] in (3,4) and dst!=target:
                self.tap('cancelBtn')

    def exit_tile(self):
        return next(i for i,c in enumerate(self.run_state()['cells']) if c['nodeType']==2)

    def finish_task(self):
        with self.video('claim-62810'):
            t,v=self.mark('pending-62810')
            assert current(t,62810)['status']==1 and 62810 not in v['receipts']
            self.visible_task(62810)
            self.picture('pending-62810')
            press(self,'ReceiveClick',62810)
            ready(self,'reward',lambda v:v['popup'])
            time.sleep(1.5)
            self.picture('reward-62810')
            self.pointer('CloseClick',owner='UIChapterReward',u=.06,v=.12)
            ready(self,'dismissed',lambda v:not v['popup'])
            time.sleep(.7)
            if page(self)['chapter']:
                self.pointer('BackClick',owner='UIChapterTask')
            self.home()
            t,end=self.mark('claimed-62810')
            assert current(t,62810)['status']==2 and balance(end,70001)==balance(v,70001)+10
        self.restart()
        assert not self.progress()['tracked'] and current(self.previous[0],62810)['status']==2
        assert self.run_state()==end['mysticRealm']['run']

    def inside(self):
        with self.video('clear-first'):
            self.walk(self.exit_tile())
            assert self.run_state()['level']==2
            assert self.previous[1]['mysticRealm']['completed']['1']==1
            self.picture('floor-two')
            self.tap('checkResBtn','Main')
            self.picture('backpack')
            self.tap('closeBtn')
            self.tap('closeBtn','Main')
            self.tap('cancelBtn')
            self.leave()
        self.finish_task()

    def representative(self):
        self.arguments.deadline=float('inf')
        self.misses=0
        self.row_samples={}
        self.enter(self.arguments.source)
        status=current(self.previous[0],62810)['status']
        if status==1:
            self.finish_task()
        elif not status:
            if self.run_state():
                with self.video('continue'):
                    self.resume_map()
            else:
                self.enter_realm()
            self.inside()
        else:
            self.restart()
            assert not self.progress()['tracked']


if __name__=='__main__':
    main(Driver)
