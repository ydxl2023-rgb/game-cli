"""Last frozen pass. No edits to already sealed qa3 drivers and no replay of submitted actions."""
import time,sys,json
from pathlib import Path
import batch_cases as b
from batch_cases import r,f,CALL,service_case

class Patient(service_case.Service):
    def exercise(self):
        with self.segment('direct-from-production'):
            self.walk_to(60018)
            _,start=self.mark('shortage')
            assert not start['hospital']['automatic'] and r.balance(start,77001)>0
            self.pointer('EnterClick',owner='UIHomeBuildingEntries')
            self.pointer('AutoClick',owner='UIHospital')
            self.pointer('CloseClick',owner='UIHospital')
            self.home()
            # Travel while production is actually running. No waiting for a screenshot or a fixed patient.
            self.walk_to(60003)
            self.press('UIHomeBuildingEntries','AccessoriesClick')
            self.press(r.equip.FORGE,'HeroClick')
            pair=self.select_patient()
            if pair:
                self.reserve(*pair)
            else:
                self.note('missed-window',dict(attempted=False))
                self.press(r.equip.FORGE,'CloseClick')
            self.home()
            self.positions(2)
            _,after=self.mark('after-service')
            self.check_stock(start,after)
    def select_patient(self):
        deadline=time.monotonic()+12
        while time.monotonic()<deadline:
            snapshot=self.progress(True)
            for _,_,hero,visit in service_case.patients(snapshot):
                # press() uses the same scroll-wheel reveal as ordinary equipment selection.
                if hero==143 or self.parsed('ShopPointer','UIBlacksmithHero','DealClick',hero,False):
                    self.press('UIBlacksmithHero','DealClick',hero,timeout=3)
                    return hero,visit
            time.sleep(.12)

class Store(f.Store):
    held=False
    def press(self,owner,name='',identity=0,click=True,timeout=16):
        if not self.held and owner==r.equip.FORGE and name=='CloseClick' and click:
            self.held=True
            time.sleep(2.35)
        return super().press(owner,name,identity,click,timeout)

class Cards(b.Door):
    def pointer(self,name,*args,**kwargs):
        if name=='CandidatePreviewCloseClick' and kwargs.get('click',True):
            original=self.page(CALL)
            for index in range(3):
                super().pointer('PreviewSkill'+str(index)+'Click',owner=CALL)
                super().pointer('BubbleDismissClick',owner=CALL,click=False,u=.08,v=.08)
                time.sleep(.95)
                bubble=self.page(CALL)
                assert bubble['BubbleVisible'] and bubble['BubbleName']
                super().pointer('BubbleDismissClick',owner=CALL,u=.08,v=.08)
                returned=self.page(CALL)
                assert returned['HeroName']==original['HeroName'] and returned['HeroVisible']
        return super().pointer(name,*args,**kwargs)

class World(b.World):
    def exercise(self):
        super().exercise()
        with self.segment('score-item'):
            _,before=self.previous
            self.pointer('OpenClick',owner='UIHomeEntry',identity=202)
            self.pointer('ScoreClick',owner='UIDailyTask')
            time.sleep(1.4)
            self.pointer('Preview',owner='UIDailyTask',u=.12,v=.12)
            self.pointer('CloseClick',owner='UIDailyTask',u=.10,v=.045)
            self.home()
            _,after=self.mark('score-unpaid')
            assert all(after[k]==before[k] for k in ('daily','items','receipts'))

cases={'service':(Patient,'sign'),'store':(Store,'sign'),'door':(Cards,'door'),'map':(f.World,'entry'),
       'world':(World,'entry'),'daily':(b.review.DailyOnly,'dailywindow')}
if __name__=='__main__':
    label,action,*args=sys.argv[1:]
    assert __debug__ and label.isalnum()
    manifest=r.ROOT/(label+'.json')
    record=r.reviewed(label)
    record['batch']={p.name:r.digest(p) for p in map(Path,[__file__,b.__file__,b.review.__file__,f.__file__,service_case.__file__])}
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

