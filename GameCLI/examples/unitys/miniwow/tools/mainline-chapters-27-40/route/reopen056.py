"""Cold first village render and completed chapter re-entry only."""
import ctypes
import sys
import time
from presentation056 import check
from route056 import Continuation, BACKUP, r, idle, chapters

def terminal():
    run=r.ROOT/'MW056-R3B/20261217-120105-602e7a8b'
    source=run/'checkpoints/00061.json'
    sha='1f4320af9be0c08f9f23d77af349f2c377453a764f0c8aec3e59964208ec85c4'
    assert r.digest(source)==sha and r.read(run/'restoration.json')['exactNamespace']
    task,v=r.roundtrip(r.read(source))
    idle(v)
    assert task['chapterId']==40 and len(v['receipts'])==326
    assert all(r.current(task,i)['status']==2 for i in chapters[40])
    return source,sha

class Reopen(Continuation):
    branch='reopen'
    budget=360

    def independent(self):
        i=self.subject
        start,before=self.previous
        self.home()
        with self.video('open-'+str(i)):
            if i==63825:
                assert not self.progress()['tracked']
                for n in ('first','again'):
                    self.pointer('TaskChapterPlate')
                    r.ready(self,'chapter',lambda p:p['chapter'])
                    time.sleep(1)
                    page=r.page(self)
                    self.note(n,page)
                    self.picture(n)
                    self.pointer('BackClick',owner='UIChapterTask')
                    self.home()
                    assert not r.page(self)['chapter'] and not self.progress()['tracked']
                    assert sorted(t['id'] for t in page['rows'])==sorted(chapters[40])
                    assert all(t['claimed'] and not t['claim'] and not t['jump'] for t in page['rows'])
            else:
                assert self.progress()['tracked']==i
                self.jump(i)
                self.hit('Main/MainPage/LeaderCom')
                self.wait(lambda:self.shown('UIHomeSettlement'),'first village page',60)
                self.note('village',self.observe_page('UIHomeSettlement'))
                time.sleep(1.5)
                self.picture('ready')
        task,after=self.mark('displayed-'+str(i))
        assert start['chapterId']==task['chapterId']
        assert [(t['id'],t['status']) for t in task['tasks']]==[(t['id'],t['status']) for t in start['tasks']]
        for k in ('receipts','fightReceipts','settlementLevel','passedStages'):
            assert before[k]==after[k]==self.original[k]
        idle(after)

if __name__=='__main__':
    assert __debug__
    sources={i:check(i) for i in (63506,63806)}
    sources[63825]=terminal()
    print('verified isolated inputs',list(sources),flush=True)
    if len(sys.argv)==1:
        raise SystemExit
    assert sys.argv[1:]==['--execute']
    state=ctypes.windll.kernel32.SetThreadExecutionState
    try:
        state(0x80000003)
        for i,(source,sha) in sources.items():
            case='MW056-SideR5-'+str(i)
            assert not BACKUP.exists() and not (r.ROOT/case).exists()
            Reopen.subject=i
            try:
                r.execute(Reopen,case,'PlunderMW056GNew',source,sha)
            except Exception:
                import traceback
                traceback.print_exc()
                # Do not continue after an unknown result, capture failure or failed cleanup.
                raise
            run,=(r.ROOT/case).iterdir()
            end=r.read(run/'restoration.json')
            assert end['exactNamespace'] and end['exactTyped'] and not end['backupActive']
            assert not end['recordingPids'] and not end.get('errors') and not BACKUP.exists()
            assert not r.read(run/'final-console.json')['totalCount']
    finally:
        state(0x80000000)
