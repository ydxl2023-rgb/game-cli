"""R5 single product freeze. Real clicks, four actual GameView heights, no inventory alteration."""
import sys,json,time
from pathlib import Path
import dining,last_cases
from last_cases import b,f,r,service_case,CALL

class Bounds:
    def positions(self, seconds):
        end=time.monotonic()+seconds
        while time.monotonic()<end:
            view=json.loads(self.call('WaitingBoundsReview','Read'))
            self.journal('positions',**view)
            time.sleep(.45)

class Shop(Bounds,last_cases.Store):pass
class Patient(Bounds,last_cases.Patient):pass
class Dinner(Bounds,dining.Diner):pass
class TownCards(Bounds,b.Door):
    def pointer(self,name,*args,**kwargs):
        if name=='CandidatePreviewCloseClick' and kwargs.get('click',True):
            original=self.page(CALL)
            for index in range(3):
                super().pointer('PreviewSkill'+str(index)+'Click',owner=CALL)
                super().pointer('BubbleDismissClick',owner=CALL,click=False,u=.08,v=.08)
                time.sleep(.95)
                bubble=self.page(CALL)
                assert bubble['BubbleVisible'] and bubble['BubbleName']
                hit=json.loads(self.call('SkillHitReview','Inspect'))
                self.journal('skill-hits',**hit)
                if hit['kind']!='none':
                    time.sleep(.85)
                    inspected=self.page(CALL)
                    if inspected.get('LinkVisible'):
                        super().pointer('LinkDismissClick',owner=CALL,u=.08,v=.08)
                        backed=self.page(CALL)
                        assert not backed['LinkVisible'] and backed['BubbleVisible']
                super().pointer('BubbleDismissClick',owner=CALL,u=.08,v=.08)
                returned=self.page(CALL)
                assert returned['HeroName']==original['HeroName'] and returned['HeroVisible']
        return super().pointer(name,*args,**kwargs)


    def walk_to(self, resident):
        super().walk_to(resident)
        if resident in (60018,60004):
            for height in (1920,2160,2340,2400):
                self.size(height,height in (1920,2400))
                self.positions(1.25)
            self.size(1920,False)
            self.home()

cases={'store':(Shop,'sign'),'door':(TownCards,'door'),
       'service':(Patient,'sign'),'inn':(Dinner,'sign')}
if __name__=='__main__':
    label,action,*args=sys.argv[1:]
    assert __debug__ and label.isalnum()
    manifest=r.ROOT/(label+'.json')
    record=r.reviewed(label)
    record['batch']={p.name:r.digest(p) for p in map(Path,[__file__,dining.__file__,last_cases.__file__,b.__file__,b.review.__file__,f.__file__,service_case.__file__])}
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







