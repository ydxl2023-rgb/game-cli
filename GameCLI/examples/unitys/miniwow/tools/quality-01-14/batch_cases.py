"""Additional frozen rounds. Only real pointers. No save mutations, grant retries or clock changes."""
from pathlib import Path
import json,sys,time
import final_cases as f
from final_cases import r
import review,service_case
from door import CALL

class World(f.World):
    def exercise(self):
        super().exercise()
        with self.segment('stage-images'):
            _,before=self.previous
            assert r.balance(before,20005)==0
            self.pointer('OpenClick',owner='UIHomeEntry',identity=202)
            for height in (1920,2160,2340,2400):
                if height!=1920:self.size(height,height==2400)
                for box in ('Box0','Box1'):
                    self.pointer(box,owner='UIDailyTask')
                    time.sleep(.94)
                    self.pointer('Preview',owner='UIDailyTask',u=.12,v=.12)
            self.pointer('CloseClick',owner='UIDailyTask',u=.10,v=.045)
            self.size(1920,False)
            self.home()
            _,after=self.mark('previews-unpaid')
            assert all(after[k]==before[k] for k in ('daily','items','receipts'))

class Store(f.Store,r.Tall):
    def exercise(self):
        super().exercise()
        with self.segment('shared-panel-resize'):
            _,before=self.previous
            self.open_store(60016)
            for height in (2160,2340,2400,1920):
                self.size(height,height==2400)
                self.pointer('SelectClick',owner='UIBlacksmithEntry',identity=110111)
                self.pointer('CancelClick',owner='UIBlacksmithConfirm',click=False)
                time.sleep(.8)
                self.pointer('CancelClick',owner='UIBlacksmithConfirm')
            self.press(r.equip.FORGE,'CloseClick')
            self.home()
            _,after=self.mark('cancel-four')
            assert all(after[k]==before[k] for k in ('blacksmith','items','receipts','heroGoldById'))

class Door(f.Door,r.Tall):
    def mark(self,name):
        before=super().mark(name)
        if name not in ('first-view','fresh'):return before
        panels=self.page(CALL)
        for index,pos in enumerate(('First','Second','Third')):
            if name=='fresh':self.size((2400,2340,2160)[index],index==0)
            self.pointer(pos+'CandidateClick',owner=CALL)
            self.pointer('CandidatePreviewCloseClick',owner=CALL,click=False,u=.10,v=.08)
            time.sleep(.85)
            preview=self.page(CALL)
            if 'HeroName' in preview and pos+'Name' in panels:
                assert preview['HeroName']==panels[pos+'Name']
            self.pointer('CandidatePreviewCloseClick',owner=CALL,u=.10,v=.08)
            self.see('DrawClick')
        if name=='fresh':self.size(1920,False)
        after=super().mark(name+'-inspected')
        assert all(before[1][k]==after[1][k] for k in ('recruit','items','receipts','heroGoldById'))
        return after

cases={'service':(service_case.Service,'sign'),'world':(World,'entry'),'store':(Store,'sign'),'door':(Door,'door'),
       'daily':(review.DailyOnly,'dailywindow'),'rings':(f.Store,'sign'),'map':(f.World,'entry')}
if __name__=='__main__':
    label,action,*args=sys.argv[1:]
    assert __debug__ and label.isalnum()
    manifest=r.ROOT/(label+'.json')
    record=r.reviewed(label)
    record['batch']={p.name:r.digest(p) for p in (Path(__file__),Path(review.__file__),Path(f.__file__),Path(service_case.__file__))}
    if action=='seal':
        with manifest.open('x') as log:json.dump(record,log,indent=2)
        print(record['core'],r.digest(manifest))
    else:
        assert action in cases and args==[r.digest(manifest),'--execute'] and record==r.read(manifest)
        case,src=cases[action]
        mode='quality-'+label+'-'+action
        assert not (r.ROOT/mode).exists()
        r.execute(case,mode,label+'New',*r.original(src))
        run,=(r.ROOT/mode).iterdir()
        r.checked_restore(run)
        assert r.read(run/'actual-input.json')['sha256']==r.original(src)[1]

