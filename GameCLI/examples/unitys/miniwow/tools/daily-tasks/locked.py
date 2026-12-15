"""MW-037 signed input only. Exercise the locked entry and shared manual page route."""
import json,time,sys,traceback
from mw037_preflight import run,archive
from retest import claimed


def check(r,formal):
    r.call('MiniwowPrebattleProbe','RestoreUser',str(claimed))
    time.sleep(2.5)
    r.full_restart()
    run.listen(r)
    initial=run.ready(r,'automatic')
    before=archive(r,'loaded')
    failures=[]
    def size(height,safe):
        r.call('MiniwowHomeProbe','SetResolution',1080,height)
        r.wait(lambda:run.state(r)['height']==height,'height',15)
        r.note('insets',json.loads(r.call('EquipmentReviewObserver','ApplySafeArea',safe)))
        time.sleep(.6)
        key=str(height)+str(safe)
        run.shot(r,key)
        value=run.state(r,key)
        assert value['height']==height and value['width']==1080
        assert not json.loads(r.call('DailyObservation','Locked'))['visible']
        if height==2400:
            run.press(r,'Day4' if safe else 'Day5')
            time.sleep(.55)
            run.shot(r,'selected'+key)
    with r.video('shared',True):
        run.press(r,'CloseClick')
        time.sleep(.65)
        run.entry(r)
        manual=run.ready(r,'manual')
        for h,safe in [(2160,False),(2340,False),(2400,False),(2400,True),(1920,False)]:
            try:size(h,safe)
            except Exception:failures.append((h,safe,traceback.format_exc()))
        run.press(r,'CloseClick')
        time.sleep(.65)
    r.note('failed-cases',failures)
    after=archive(r,'closed')
    assert not initial['events'] and not run.state(r,'final')['open']
    event,=manual['events']
    assert event['rendered'] and event['param1']==4
    assert all(not v['accepted'] and v['progress']==0 for v in event['isolated'] if v['Param1']==1)
    assert before['tasks']==after['tasks'] and before['save']['receipts']==after['save']['receipts']
    assert not failures

if __name__=='__main__':
    assert sys.argv[1]=='R1'
    assert not list(run.cache.glob('*-R1'))
    run.test=check
    run.main()


