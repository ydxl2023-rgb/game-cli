"""MW-076 protected preflight. Uses original natural checkpoint and unmodified MP4/session helpers."""
from pathlib import Path
from types import SimpleNamespace
from datetime import datetime, timezone
import hashlib
import json
import signal
import sys
import time
import traceback

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0,str(ROOT/'tools/shop-market-system/acceptance'))
import runner

SOURCE = ROOT/'client/Library/GameCLI/MultiPartyBattle/acceptance/20261206-091959-party-natural-prefix/10010-claimed-natural-preferences.json'
SHA = '4bf000b8f5cee4d107921e775012257a64b0eb26d5c7e9d3972be8424225cd2f'
LINES = [a['Content'] for a in runner.read(ROOT/'research/config-study/tables/tbconversation.json') if a['GroupID']==3036]


def task(snapshot):
    return next(row for row in snapshot['tasks'] if row['id']==60432)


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


def main(test=play, label='preflight'):
    assert __debug__ and len(LINES)==2 and hashlib.sha256(SOURCE.read_bytes()).hexdigest()==SHA
    assert not runner.BACKUP.exists() and runner.FFMPEG.is_file()
    if sys.argv[1:] != ['--execute']:
        return
    start=time.monotonic()
    output=ROOT/'client/Library/GameCLI/MW076'/(datetime.now(timezone.utc).strftime('%Y%m%d-%H%M%S-')+label)
    output.mkdir(parents=True)
    print(output,flush=True)
    saved=Path(runner.protect_current_user()['protection'])
    runner.verify_original(saved)
    r=runner.Review(SimpleNamespace(mode='preflight',protection=saved),output)
    def cancel(sig,frame):
        raise KeyboardInterrupt(sig)
    signals=(signal.SIGBREAK,signal.SIGINT,signal.SIGTERM)
    for sig in signals:
        signal.signal(sig,cancel)
    try:
        r.start()
        test(r)
    except BaseException:
        r.save('failure',traceback.format_exc())
        raise
    finally:
        for sig in signals:
            signal.signal(sig,signal.SIG_IGN)
        try:
            r.cleanup()
        finally:
            r.save('duration',dict(seconds=time.monotonic()-start))


if __name__=='__main__':
    main()
