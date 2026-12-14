"""Use the historical last pending claim to test the final popup and runner contracts."""
import sys, time, json, hashlib
from pathlib import Path
HERE=Path(__file__).resolve().parent
sys.path.insert(0,str(HERE.parent/'task-dialogue-guide-foundation/acceptance'))
from run076 import LAST, snapshot, open_tasks, popup, restart
from branch import enter, main, press, viewport, page

def check(r):
    observer=HERE/'route/cache/probe-route'
    meta=json.loads((observer/'review.json').read_bytes())
    assert hashlib.sha256((observer/'HeroReview.dll').read_bytes()).hexdigest()==meta['sha256']
    enter(r,LAST,observer)
    before=snapshot(r,'before')
    assert before['tracked']==60756 and before['status']=='Completed'
    with r.video('chapter-boundary',True):
        open_tasks(r)
        popup(r,60756)
        r.wait(lambda:json.loads(r.call('Chapter076Observer','Pointer','FeatureCloseClick',0,False)),
               'feature top raycast',18)
        time.sleep(1.1)
        r.note('unlocked',r.observe())
        r.cli('screenshot','--dst',str(r.output/'unlock.png'))
        press(r,'FeatureCloseClick')
        time.sleep(.55)
        view=viewport(r,2160,False)
        assert len(view['rows'])==6
        fourth=view['rows'][3]['id']
        r.note('wheel',r.call('Chapter076Observer','Scroll','Tasks',-130))
        time.sleep(.65)
        data=r.note('after-wheel',page(r))
        rect=next(row for row in data['rows'] if row['id']==fourth)['rect']
        area=next(a for a in data['areas'] if a['name']=='Tasks')['rect']
        assert area[1]<=rect[1] and rect[3]<=area[3],(area,rect)
        r.cli('screenshot','--dst',str(r.output/'after-wheel.png'))
        press(r,'InspectClick',fourth)
        r.wait(lambda:page(r)['preview'],'original reward info',12)
        time.sleep(.55)
        press(r,'PreviewClose')
        viewport(r,1920,False)
        press(r,'BackClick')
        time.sleep(.7)
    after=snapshot(r,'after')
    assert after['chapter']==7 and after['save']['receipts'].count(60756)==1
    assert after['save']['items']['70001']==before['save']['items']['70001']+3000
    restored=restart(r)
    assert restored['chapter']==7 and after['tracked']==restored['tracked']
    assert restored['save']['receipts']==after['save']['receipts']
    r.note('proof',dict(chapter=7,receipt=60756,coinDelta=3000,tracked=restored['tracked'],inspect=fourth))

if __name__=='__main__':
    main(check,'MW054-unlock')
