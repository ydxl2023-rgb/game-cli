"""Separate legal chapter-four branch. Never counted as a new-save receipt."""
from boundary import HERE, enter, main, press, viewport, page, snapshot, restart, open_tasks, json, time
from run076 import SOURCE, LINES, task, line
def branch(r):
    enter(r,SOURCE,HERE/'route/cache/play-route')
    before=snapshot(r,'before')
    assert before['tracked']==60432 and task(before)['status']=='Active'
    with r.video('visit',True):
        open_tasks(r)
        viewport(r,2400,True)
        press(r,'JumpClick',60432)
        press(r,'ForgeClick')
        r.wait(lambda:any(t['name']=='Dialogue' and t['text']==LINES[0] for t in r.observe()['texts']),'original first',28)
        assert task(snapshot(r,'unfinished'))['status']=='Active'
    r.login()
    time.sleep(2.5)
    r.full_restart()
    r.load_observer()
    data=r.wait_read(lambda:v if (v:=r.observe())['input'] or any(t['name']=='Dialogue' for t in v['texts']) else None,'real return',45)
    assert task(data)['status']=='Active' and 60432 not in data['save']['receipts']
    with r.video('conversation'):
        if not any(t['name']=='Dialogue' for t in data['texts']):
            press(r,'TaskClick')
            press(r,'ForgeClick')
        for content in LINES:
            line(r,content)
        r.wait(lambda:task(r.observe())['status']=='Completed','actual talk',15)
        pending=snapshot(r,'pending')
        assert 60432 not in pending['save']['receipts']
        time.sleep(.9)
    assert task(restart(r))['status']=='Completed'
    with r.video('collect'):
        clicks=r.note('double',json.loads(r.call('Chapter076Observer','DoubleTap','TaskClick')))
        assert clicks[0]['accepted']
        r.wait(lambda:json.loads(r.call('Chapter076Observer','Pointer','FeatureCloseClick',0,False)),'actual unlock',18)
        time.sleep(1.2)
        r.cli('screenshot','--dst',str(r.output/'feature.png'))
        press(r,'FeatureCloseClick')
        time.sleep(1.2)
        paid=snapshot(r,'paid')
        assert paid['save']['receipts'].count(60432)==1
        for k,n in [('76001',30),('76002',15)]:
            assert paid['save']['items'][k]-pending['save']['items'].get(k,0)==n
    restored=restart(r)
    assert restored['tracked']==60330 and restored['save']['receipts'].count(60432)==1
    r.note('proof',dict(task=60432,next=60330,receipt=1,material=[30,15]))
if __name__=='__main__':
    main(branch,'MW054-talk')
