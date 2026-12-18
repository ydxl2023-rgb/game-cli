"""Use the verified chapter 40 chain and the actual recruit screen; no task injection."""
import sys
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parents[1]/'hero-resource-rollout'))
from accept import Acceptance, build, r, idle, source, sha, BACKUP
from reopen056 import Reopen

class Joint(Acceptance):
    subject=63825
    def independent(self):
        if section=='label':
            self.home()
            with self.video('area-label'):
                self.picture('area-hud')
                self.pointer('TaskChapterPlate')
                r.ready(self,'chapter',lambda p:p['chapter'])
                import time
                time.sleep(.9)
                self.note('label-page',r.page(self))
                self.picture('label-chapter')
                self.pointer('BackClick',owner='UIChapterTask')
                self.home()
            after,v=self.mark('unchanged')
            assert r.current(after,63501)==r.current(t,63501) and 63501 not in v['receipts']
            return
        if section!='draw':
            Reopen.independent(self)
            with self.video('world-return'):
                self.open_land()
                self.picture('world')
                self.leave()
            self.home()
        if section!='end':
            before=self.previous[1]
            self.recruit()
            after=self.previous[1]
            assert before['recruit']['regularCount']+1==after['recruit']['regularCount']
            assert before.get('taskCalls',{})==after.get('taskCalls',{})
            assert before['receipts']==after['receipts']

if __name__=='__main__':
    assert __debug__ and not BACKUP.exists()
    section,label,round_id=sys.argv[1:]
    assert section in ('both','draw','end','label') and round_id in ('build','R1','R2','R3')
    if section=='label':
        source=r.ROOT/'MW056-R1Squad/20261217-112236-f180c78b/checkpoints/00006.json'
        sha='da165d791ec5ace3c9dfc3519fbb1736ed97417350020cdcba883596f129e546'
    assert r.digest(source)==sha and r.read(source.parents[1]/'restoration.json')['exactNamespace']
    t,v=r.roundtrip(r.read(source))
    idle(v)
    assert (section=='label' and t['chapterId']==35 and r.current(t,63501)['status']==1) or t['chapterId']==40 and not v['recruit']['callDrawn'] and v['items']['81001']>0
    if round_id=='build':
        build(label)
    else:
        case='JointHome-'+round_id+'-'+section
        assert not (r.ROOT/case).exists()
        r.execute(Joint,case,label,source,sha)
