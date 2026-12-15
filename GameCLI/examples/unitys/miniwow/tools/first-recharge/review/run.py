"""Protected access to the original pending claim, exclusively for the first recharge preview."""
from pathlib import Path
from datetime import datetime, timezone
from types import SimpleNamespace
import hashlib,json,signal,sys,time,traceback

ROOT=Path(__file__).resolve().parents[3]
sys.path.insert(0,str(ROOT/'tools/task-dialogue-guide-foundation/acceptance'))
from branch import press, runner, page
from run076 import open_tasks,popup
cache=ROOT/'client/Library/GameCLI/MW036'
source=ROOT/'client/Library/GameCLI/MW054/20261214-105718-late/0390-restart-60981-natural-preferences.json'

def state(r,label=None):
    result=json.loads(r.call('FirstRechargeObserver','State'))
    return r.note(label,result) if label else result

def archive(r,label):
    values=json.loads(r.call('MiniwowChapterProbe','CapturePreferences'))
    tasks=json.loads(values['task.taskcollectionentity.chapterid'])
    village=json.loads(values['home.homeentity.village'])
    assert tasks['chapterId']==10 and not any(x['id']==61201 for x in tasks['tasks'])
    return r.note(label,dict(tasks=tasks,day=village.get('firstRechargePopupDay',0),
                    save=r.observe()['save'],heroes=village['recruit']['heroes']))

def entry(r):
    r.note('entry',json.loads(r.call('MiniwowHomeProbe','ClickEntry',104)))

def shot(r,name):
    r.cli('screenshot','--dst',str(r.output/(name+'.png')))

def ready(r,name):
    r.wait_read(lambda:state(r)['ready'],'rendered '+name,12)
    time.sleep(.3)
    return state(r,name)

def listen(r):
    r.load_observer()
    r.note('subscription',r.call('FirstRechargeObserver','Listen'))

def test(r,formal):
    r.call('MiniwowPrebattleProbe','RestoreUser',str(source))
    time.sleep(2.5)
    r.full_restart()
    listen(r)
    r.wait_read(lambda:r.observe()['input'],'Home ready',45)
    old=archive(r,'before')
    assert old['day']==0 and 61194 not in old['save']['receipts']
    locked=state(r,'locked')
    assert not any(locked[k] for k in ['entry','guide','open','events'])
    class CaptureExit(Exception): pass
    try:
        with r.video('unlock'):
            open_tasks(r)
            popup(r,61194)
            r.wait(lambda:json.loads(r.call('Chapter076Observer','Pointer','FeatureCloseClick',0,False)),'feature',12)
            time.sleep(.7)
            shot(r,'feature')
            press(r,'FeatureCloseClick')
            auto=ready(r,'auto')
            shot(r,'automatic')
            press(r,'CloseClick')
            time.sleep(.45)
            if page(r)['chapter']: press(r,'BackClick')
            time.sleep(.7)
            if not formal: raise CaptureExit()
    except CaptureExit:
        assert all(m.process.poll() is not None for m in r.monitors)
        r.note('controlled-exit',True)
    claimed=archive(r,'claimed')
    assert not auto['events'] and claimed['day']>0 and claimed['save']['receipts'].count(61194)==1
    with r.video('manual',formal):
        entry(r)
        manual=ready(r,'manual')
        shot(r,'manual')
        if formal:
            from matrix import matrix
            matrix(r)
        press(r,'CloseClick')
        time.sleep(.5)
    closed=state(r,'closed')
    assert len(manual['events'])==1 and manual['events'][0]['rendered'] and manual['events'][0]['param1']==4
    assert not closed['open'] and closed['guide'] and closed['entry']
    r.login()
    time.sleep(2.5)
    r.full_restart()
    listen(r)
    time.sleep(1.5)
    restart=state(r,'restored')
    restored=archive(r,'persisted')
    assert not restart['open'] and restart['entry'] and restart['guide'] and not restart['events']
    for k in ['tasks','day','heroes']:assert claimed[k]==restored[k],k
    assert claimed['save']['receipts']==restored['save']['receipts']
    if formal:
        with r.video('reopen'):
            entry(r)
            ready(r,'reopened')
            press(r,'CloseClick')
            time.sleep(.55)
            entry(r)
            ready(r,'again')
            press(r,'CloseClick')
            time.sleep(.55)
        assert len(state(r,'ended')['events'])==2
        archive(r,'after-reopen')

def main():
    mode,dll=sys.argv[1:3]
    assert __debug__ and mode in ('preflight','R1','R2','R3')
    assert hashlib.sha256(source.read_bytes()).hexdigest()=='c662502481fddd75570a92efe6365ae17340a10148b768b6d9286cfc498216db'
    meta=json.loads((cache/dll/'compile.json').read_bytes())
    assert hashlib.sha256(Path(meta['dll']).read_bytes()).hexdigest()==meta['sha256']
    assert runner.FFMPEG.exists() and not runner.BACKUP.exists()
    if sys.argv[3:]!=['--execute']:return
    start=time.monotonic()
    output=cache/(datetime.now(timezone.utc).strftime('%Y%m%d-%H%M%S-')+mode)
    output.mkdir()
    print(output,flush=True)
    saved=Path(runner.protect_current_user()['protection'])
    runner.verify_original(saved)
    r=runner.Review(SimpleNamespace(mode=mode,protection=saved,observer=Path(meta['dll'])),output)
    def cancel(sig,frame): raise KeyboardInterrupt(sig)
    signals=(signal.SIGBREAK,signal.SIGINT,signal.SIGTERM)
    for sig in signals:signal.signal(sig,cancel)
    try:
        r.start()
        if mode=='R2':
            from retest import retest
            retest(r)
        else:test(r,mode!='preflight')
    except BaseException:
        r.save('failure',traceback.format_exc())
        raise
    finally:
        for sig in signals:signal.signal(sig,signal.SIG_IGN)
        try:r.cleanup()
        finally:r.save('duration',dict(seconds=time.monotonic()-start))

if __name__=='__main__':main()


