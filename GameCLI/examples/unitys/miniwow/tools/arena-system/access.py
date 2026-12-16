"""User-authorized test checkpoint only. The protected runner always restores the original after inspection."""
import json
from pathlib import Path
import sys
import time
from check import Locked, ROOT, execute, read, digest
from late import current, roundtrip, popup, page

base = ROOT / 'client/Library/GameCLI/ArenaSystem'
key = 'task.taskcollectionentity.chapterid'


class Access(Locked):
    def inspect(self, name):
        state = self.note(name, json.loads(self.call('MiniwowProgressProbe', 'Read')))
        print(name, state['chapter'], state['tracked'], state['status'], state['top'], flush=True)
        return state

    def picture(self, name):
        self.cli('screenshot', '--dst', str(self.output / (name + '.png')))

    def representative(self):
        try:
            self.enter(self.arguments.source)
            before = self.inspect('arrival')
            assert before['chapter'] == 15 and before['tracked'] == 61501
            with self.video('brother'):
                self.jump(61501)
                self.wait(lambda:self.shown('UIRecruit'),'brother speaking',60)
                time.sleep(3.5)
                self.inspect('conversation')
                self.picture('conversation')
                self.hit('ContinueClick')
                time.sleep(.6)
                if any(b['name']=='ContinueClick' for b in self.inspect('after-continue')['buttons']):
                    self.hit('ContinueClick')
                self.home()
                self.wait(lambda:self.observe()['tracked']==61501 and current(self.observe(),61501)['status']=='Completed','talk done',12)
                self.visible_task(61501)
                popup(self,61501)
                self.wait(lambda:self.shown('UIFeatureUnlock'),'trial and arena',15)
                time.sleep(.8)
                self.picture('unlock')
                self.hit('FeatureCloseClick')
                self.hit('BackClick')
                self.home()
                self.inspect('claimed')
                data=json.loads(self.call('MiniwowChapterProbe','CapturePreferences'))
                tasks, village = roundtrip(data)
                assert current(tasks,61501)['status']==2 and current(tasks,61502)['status']==0
                assert village['receipts'].count(61501)==1 and village['items']['70041']==1
                assert village['arena']['participation']==0
                self.save('claimed-access',data)
            self.login()
            self.full_restart()
            self.load_observer()
            self.home()
            with self.video('entry'):
                self.inspect('restart')
                self.pointer('OpenClick',owner='UIHomeEntry',identity=404)
                time.sleep(1.6)
                self.inspect('trial')
                self.picture('trial')
                self.pointer('Enter',owner='UIArena')
                time.sleep(1)
                self.inspect('rank')
                self.picture('rank')
                self.pointer('Challenge',owner='UIArena')
                time.sleep(.7)
                self.inspect('opponents')
                self.picture('opponents')
        except BaseException:
            self.picture('interrupted')
            self.inspect('interrupted-page')
            raise


if __name__=='__main__':
    assert sys.argv[1:] == ['--stage-user-copy'] and __debug__
    protection=read(Path(read(base/'before-access.json')['protection']))
    data=read(Path(protection['typed']))
    tasks,home=roundtrip(data)
    assert tasks['chapterId']==5 and 60321 in home['receipts'] and 61501 not in home['receipts']
    assert not any(t['id'] in (61501,61502) for t in tasks['tasks'])
    tasks['chapterId']=15
    tasks['tasks'] += [dict(id=i,progress=0,status=0) for i in (61501,61502)]
    data[key]=json.dumps(tasks,ensure_ascii=False,separators=(',',':'))
    stage=base/'access-input.json'
    stage.write_text(json.dumps(data,ensure_ascii=False),encoding='utf8')
    execute(Access,'arena-access','ArenaAccessNew',stage,digest(stage))
