"""Exercise 15-2 on a protected copy only. Never install the post-battle file."""
from access import Access, base, execute, digest, read, roundtrip, current, json, time, sys
from late import popup


class Participation(Access):
    def representative(self):
        try:
            self.enter(self.arguments.source)
            state=self.inspect('ready')
            assert state['tracked']==61502
            with self.video('guide'):
                self.jump(61502)
                self.hit('Main/MainPage/Tabs/2',timeout=6)
                self.hit('PlayMode/PlayModePage/list/0/enterBtn',timeout=7)
                self.hit('PvPArena/PvPRankPage/challengeBtn',timeout=7)
                path='PvPArena/PvPArenaPreparePage/'
                self.hit(path+'playerList/4/challengeBtn', timeout=7)
                time.sleep(.6)
                self.inspect('prepare')
                self.picture('prepare')
                for i in range(4):
                    self.hit(path+'heroList/'+str(i),timeout=5)
                time.sleep(1.4)
                self.inspect('team')
                self.picture('team')
                self.pointer('AttackConfirm',owner='UIArena')
                time.sleep(3.8)
                self.picture('combat')
                self.inspect('combat')
                self.pointer('ResultExit',owner='UIArena',click=False,timeout=100)
                self.picture('result')
                self.inspect('result')
                self.hit('ResultExit')
                time.sleep(.6)
                if any(b['name']=='HistoryExit' for b in self.inspect('after-result')['buttons']):
                    self.hit('HistoryExit')
                self.hit('RankExit')
                self.home()
                task,village=roundtrip(json.loads(self.call('MiniwowChapterProbe','CapturePreferences')))
                assert current(task,61502)['status']==1 and village['arena']['participation']==1
                assert village['arena']['pending']==0 and not village['items'].get('70041')
                self.visible_task(61502)
                self.picture('participation')
                popup(self,61502)
                self.hit('BackClick')
                self.home()
                self.inspect('paid')
                task,end=roundtrip(json.loads(self.call('MiniwowChapterProbe','CapturePreferences')))
                assert current(task,61502)['status']==2 and end['receipts'].count(61502)==1
                assert end['items']['70042']==village['items']['70042']+10 and task['chapterId']==15
                assert not {61506,61507,61505}.intersection(t['id'] for t in task['tasks'])
        except BaseException:
            self.picture('interrupted')
            self.inspect('interrupted-page')
            raise


if __name__=='__main__':
    assert sys.argv[1:]==['--protected-copy'] and __debug__
    path=base/'user-ready.json'
    execute(Participation,'arena-participation','ArenaAccessNew',path,digest(path))
