"""Check the real old-format input and pointer/viewport DTOs with the shared protected runner."""
from pathlib import Path
import hashlib
import json
import sys
import time

HERE=Path(__file__).resolve().parent
sys.path.insert(0,str(HERE.parent/'task-dialogue-guide-foundation/acceptance'))
from branch import ROOT, main, enter, page, press, viewport
from run076 import ARCH, open_tasks, snapshot, restart

OLD=ARCH/'20261207-181906-party-growth-first-weapon-hero125/026-actual-blacksmith-upgrade-natural-preferences.json'
SHA='8d25adb50769745b2a13d265389ec35247fd052ff9f8f58be9a4602250c5f959'
DLL=HERE/'route/cache/check1-route'
assert hashlib.sha256(OLD.read_bytes()).hexdigest()==SHA
assert hashlib.sha256((DLL/'HeroReview.dll').read_bytes()).hexdigest()==json.loads((DLL/'review.json').read_bytes())['sha256']

def audit(r):
    src=json.loads(OLD.read_bytes())
    key='task.taskcollectionentity.chapterid'
    original=json.loads(src[key])
    assert original['chapterId']==6
    enter(r,OLD,DLL)
    def read(label):
        state=snapshot(r,label)
        raw=json.loads(r.call('MiniwowChapterProbe','CapturePreferences'))
        current=json.loads(raw[key])
        tasks={x['id']:x for x in current['tasks']}
        assert len(tasks)==len(current['tasks']) and current['chapterId']==7
        assert set(tasks)=={x['id'] for x in original['tasks']}|{60972}
        for item in original['tasks']:
            if item['status']>0:
                assert all(tasks[item['id']].get(k)==v for k,v in item.items()),item
        old=json.loads(src['home.homeentity.village'])
        assert sorted(old['receipts'])==sorted(state['save']['receipts'])
        return current
    current=read('migration')
    with r.video('old-format',True):
        open_tasks(r)
        for h in [1920,2160,2340,2400]:
            result=viewport(r,h,h==2400)
            assert len(result['rows'])==6
            r.cli('screenshot','--dst',str(r.output/f'chapter-{h}.png'))
        press(r,'BackClick')
        time.sleep(.6)
        press(r,'TaskChapterPlate')
        r.wait(lambda:page(r)['chapter'],'chapter shown')
        viewport(r,1920,False)
        press(r,'BackClick')
        time.sleep(.6)
    restart(r)
    after=read('persisted')
    assert current['tasks']==after['tasks']
    r.note('proof',dict(original=SHA,chapter=7,count=len(after['tasks']),receipts='unchanged'))

if __name__=='__main__':
    main(audit,'MW054-old-format')
