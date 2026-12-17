"""MW-056 fourth round. Only the missing promotion and first-render evidence, no task claims."""
import csv
import ctypes
import sys
import time
from route056 import Continuation, BACKUP, r, idle, HERE

cases={
    63307:('R1Max',4),63406:('R1Max',40),63506:('R1Sample',2),
    63606:('R1Continue',46),63706:('R1Continue',64),63806:('R1Continue',82),
    63303:('Preflight',1),63304:('Preflight',5),63305:('Preflight',7)
}

class Presentation(Continuation):
    branch='presentation'
    budget=360

    def independent(self):
        i=self.subject
        task,before=self.previous
        assert r.current(task,i)['status']==0 and self.progress()['tracked']==i
        self.progress_task(i)
        task,after=self.mark('displayed-'+str(i))
        assert r.current(task,i)['status']==1
        assert before['receipts']==after['receipts']==self.original['receipts']
        assert before['fightReceipts']==after['fightReceipts']
        assert before['tower']['victories']==after['tower']['victories']
        idle(after)

    def visible_task(self,i):
        view=super().visible_task(i)
        time.sleep(1)
        return view

    def button(self,name,click=True):
        if name=='ResultCloseClick' and click:
            super().button(name,False)
            time.sleep(3)
            self.picture('promotion')
        result=super().button(name,click)
        if name=='ResultCloseClick' and click:
            time.sleep(.8)
        return result

    def form(self,owner,name,corner=False):
        if owner=='UIBlacksmithUpgrade':
            time.sleep(2)
            self.picture('formulas')
        result=super().form(owner,name,corner)
        if owner=='UIBlacksmithUpgrade':
            time.sleep(1)
        return result

def check(i):
    parent,index=cases[i]
    folder,=(r.ROOT/('MW056-'+parent)).iterdir()
    source=folder/'checkpoints'/f'{index:05}.json'
    restore=r.read(folder/'restoration.json')
    assert restore['exactNamespace'] and restore['exactTyped'] and not BACKUP.exists()
    with (HERE.parent/'evidence/events.csv').open(encoding='utf-8-sig') as f:
        row,=[x for x in csv.DictReader(f) if x['case']==folder.parent.name and int(x['index'])==index]
    assert r.digest(source)==row['sha256']
    t,v=r.roundtrip(r.read(source))
    assert r.current(t,i)['status']==0 and i not in v['receipts']
    idle(v)
    return source,row['sha256']

if __name__=='__main__':
    assert __debug__
    sources={i:check(i) for i in cases}
    print('verified isolated inputs',list(sources),flush=True)
    if len(sys.argv)==1:
        raise SystemExit
    assert sys.argv[1:]==['--execute']
    state=ctypes.windll.kernel32.SetThreadExecutionState
    try:
        state(0x80000003)
        for i,(source,sha) in sources.items():
            case='MW056-SideR4-'+str(i)
            assert not BACKUP.exists() and not (r.ROOT/case).exists()
            Presentation.subject=i
            try:
                r.execute(Presentation,case,'PlunderMW056ENew',source,sha)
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
