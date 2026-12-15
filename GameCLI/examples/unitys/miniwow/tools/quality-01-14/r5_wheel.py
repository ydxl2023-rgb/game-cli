"""R5 supplementary scroll observation. No draw, costs, save edits or completion injection."""
import sys,json,time
from pathlib import Path
import dining,last_cases
from last_cases import b,f,r,service_case,CALL

class Scroll(f.Door):
    def detail(self,card):
        self.pointer(card+'CandidateClick',owner=CALL)
        self.pointer('PreviewSkill0Click',owner=CALL)
        self.pointer('BubbleDismissClick',owner=CALL,click=False,u=.08,v=.08)
        time.sleep(.7)
        orig=self.page(CALL)
        assert orig['BubbleVisible']
        for _ in range(40):
            hit=json.loads(self.call('SkillWheelReview','Inspect'))
            self.journal('wheel-hits',skill=orig['BubbleName'],**hit)
            if hit['kind']=='none' or hit['after']<=.001 or hit['before']<=hit['after']:break
        time.sleep(1.1)
        after=self.page(CALL)
        assert after['BubbleVisible'] and not after.get('LinkVisible') and after['BubbleName']==orig['BubbleName']
        self.pointer('BubbleDismissClick',owner=CALL,u=.08,v=.08)
        self.pointer('CandidatePreviewCloseClick',owner=CALL,u=.1,v=.08)
        self.see('DrawClick')

    def representative(self):
        self.group=self.current_case='scroll'
        self.enter(self.arguments.source)
        self.home()
        with self.segment('real-wheel'):
            self.walk_to(60004)
            self.pointer('HornClick')
            self.see('DrawClick')
            _,start=self.mark('ordinary-entry')
            self.detail('Third')
            _,one=self.mark('first-skill')
            assert one['recruit']==start['recruit'] and one['recruit']['callFreeRefreshes']>0
            self.pointer('RefreshClick',owner=CALL)
            self.see('FreeRefreshClick')
            time.sleep(1)
            self.pointer('FreeRefreshClick',owner=CALL)
            self.see('DrawClick')
            _,fresh=self.mark('refresh')
            self.detail('First')
            self.pointer('CloseClick',owner=CALL)
            self.home()
            _,end=self.mark('exit')
            assert fresh['recruit']==end['recruit'] and all(start[k]==end[k] for k in ('items','receipts','heroGoldById'))

cases={'wheel':(Scroll,'door')}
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








