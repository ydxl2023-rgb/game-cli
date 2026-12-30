from window_run import Run,work
import json,time,sys
r=Run(sys.argv[1])
with r.record() as rec:
    r.call('System.Reflection.Assembly','LoadFrom',str(work/'ChapterInput.dll'))
    r.call('ChapterInput','Begin',rec.process.pid,'middle',480,940)
    time.sleep(1.6)
    result=json.loads(r.call('ChapterInput','Read'))
    r.save('scroll',result)
    assert not result['active'] and not any('error' in step for step in result['events'])
    r.snap('scrolled')
    r.pointer(rec,'UIChapterTaskRow','JumpClick',64224)
    time.sleep(.9)
    r.pointer(rec,'','Main/MainPage/WorldBtn',0)
    time.sleep(3)
    r.ledger('manor')
