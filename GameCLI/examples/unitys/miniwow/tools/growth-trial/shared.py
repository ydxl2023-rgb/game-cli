"""Use the existing protected shared activity route only. No trial state injection."""
from pathlib import Path
import json, sys, shutil
root = Path(__file__).resolve().parents[2]
cache = root/'client/Library/GameCLI/MW040'
if sys.argv[1]=='build':
    sys.path.insert(0,str(root/'tools/hero-system/acceptance'))
    import compile_observer as compiler
    compiler.CACHE=cache
    compiler.HERE=cache/(sys.argv[2]+'-sources')
    compiler.HERE.mkdir(exist_ok=False)
    for name in ('FirstRechargeObserver.cs','Chapter076Observer.cs'):
        shutil.copyfile(root/'client/Library/GameCLI/MW037/pre01-sources'/name,compiler.HERE/name)
    shutil.copyfile(Path(__file__).with_name('TrialObservation.cs'),compiler.HERE/'TrialObservation.cs')
    compiler.build(sys.argv[2])
    sys.exit()
sys.path.insert(0,str(root/'tools/first-recharge/review'))
import run
run.cache=cache
original=run.archive

def locked(r):
    value=json.loads(r.call('TrialObservation','Locked'))
    assert value['rows']==85 and value['stamp']>2**53 and value['gate']==61422
    assert not any(value[k] for k in ('claimed','visible','open','count'))
    assert value['result']=='Invalid'
    return value

def archive(r,label):
    result=original(r,label)
    prefs=json.loads(r.call('MiniwowChapterProbe','CapturePreferences'))
    village=json.loads(prefs['home.homeentity.village'])
    r.note(label+'-trial',locked(r))
    assert not village.get('growthTrial')
    return result


def check(r,formal):
    from retest import claimed
    import time, traceback
    r.call('MiniwowPrebattleProbe','RestoreUser',str(claimed))
    time.sleep(2.5)
    r.full_restart()
    run.listen(r)
    initial=run.ready(r,'automatic')
    before=archive(r,'loaded')
    failures=[]
    with r.video('shared',True):
        run.press(r,'CloseClick')
        time.sleep(.65)
        run.entry(r)
        manual=run.ready(r,'manual')
        for h,safe in [(2160,False),(2340,False),(2400,False),(2400,True),(1920,False)]:
            try:
                r.call('MiniwowHomeProbe','SetResolution',1080,h)
                r.wait(lambda:run.state(r)['height']==h,'height',15)
                r.note('insets',json.loads(r.call('EquipmentReviewObserver','ApplySafeArea',safe)))
                time.sleep(.6)
                key=str(h)+str(safe)
                run.shot(r,key)
                v=run.state(r,key)
                assert v['height']==h and v['width']==1080
                r.note(key+'-trial',locked(r))
                if h in (2400,1920):
                    run.press(r,'Day4' if safe else 'Day5')
                    time.sleep(.55)
                    run.shot(r,'selected'+key)
            except Exception:
                failures.append((h,safe,traceback.format_exc()))
        run.press(r,'CloseClick')
        time.sleep(.65)
    r.note('failed-cases',failures)
    after=archive(r,'closed')
    assert not initial['events'] and not run.state(r,'final')['open']
    event,=manual['events']
    assert event['rendered'] and event['param1']==4
    assert before['tasks']==after['tasks'] and before['save']['receipts']==after['save']['receipts']
    assert not failures

run.archive=archive
if sys.argv[1]!='preflight':
    run.test=check
    assert sys.argv[1]=='R1' and not list(cache.glob('*-R1'))
run.main()
