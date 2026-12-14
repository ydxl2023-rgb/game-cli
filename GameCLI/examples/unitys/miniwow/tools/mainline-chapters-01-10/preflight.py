"""Verify the revised talk entrance with the original MW076 protected runner and natural input."""
import sys
import time
from pathlib import Path
sys.path.insert(0, str(Path(__file__).resolve().parents[1]/'task-dialogue-guide-foundation'))
from mw076_preflight import main, SOURCE, LINES, task

def play(r):
    r.call('MiniwowPrebattleProbe','RestoreUser',str(SOURCE))
    time.sleep(2.5)
    r.full_restart()
    before = r.wait_read(lambda: v if (v:=r.observe())['input'] else None,'ready Home',45)
    r.note('before',before)
    assert before['tracked']==60432 and task(before)['status']=='Active'
    assert 60432 not in before['save']['receipts']
    class CaptureExit(Exception):
        pass
    try:
        with r.video('interrupt'):
            r.button('TaskChapterPlate')
            r.button('BackClick',False)
            time.sleep(.7)
            raise CaptureExit
    except CaptureExit:
        r.note('controlled-exception',{'closed':all(p.process.poll() is not None for p in r.monitors)})
    r.button('BackClick')
    time.sleep(.45)
    with r.video('natural'):
        r.button('TaskClick')
        time.sleep(6)
        r.note('entrance',r.observe())
        r.button('ForgeClick')
        for i,line in enumerate(LINES):
            current=r.wait(lambda: v if (v:=r.observe()) and any(t['name']=='Dialogue' and t['text']==line
                for t in v['texts']) else None,'natural line '+str(i),40)
            assert task(current)['status']=='Active'
            r.note('line'+str(i),current)
            r.button('ContinueClick')
        completed=r.wait(lambda:v if task(v:=r.observe())['status']=='Completed' else None,'pending',12)
        r.note('completed',completed)
        assert task(completed)['progress']==1 and 60432 not in completed['save']['receipts']
        r.button('TaskClick')
        claimed=r.wait(lambda:v if task(v:=r.observe())['status']=='Claimed' else None,'manual',12)
        r.note('claimed',claimed)
        for k,n in [('76001',30),('76002',15)]:
            assert claimed['save']['items'][k]-completed['save']['items'].get(k,0)==n
        assert claimed['save']['receipts'].count(60432)==1 and claimed['tracked']!=60432
        time.sleep(1.4)
    r.login()
    time.sleep(2.5)
    r.full_restart()
    after=r.wait_read(lambda:v if (v:=r.observe())['input'] else None,'restored Home',45)
    r.note('restored',after)
    assert task(after)==task(claimed) and after['save']['receipts'].count(60432)==1
    assert after['tracked']==claimed['tracked']
    r.note('proof',dict(task=60432,next=after['tracked'],delta={76001:30,76002:15},receiptCount=1))


if __name__ == '__main__': main(play, 'MW054-preflight')
