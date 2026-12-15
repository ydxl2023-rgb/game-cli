"""Use the normal Login entry once, without a redundant domain cycle after staging."""
import json
from collections import Counter
from continuous import Continuous, read, roundtrip
from preflight_chain import BASE, execute


class DirectLogin(Continuous):
    def enter(self,path):
        self.login()
        assert not json.loads(self.call('MiniwowRuntimeProbe','Snapshot'))['instances']
        self.call('MiniwowPrebattleProbe','RestoreUser',str(path.resolve()))
        original=read(path)
        assert json.loads(self.call('MiniwowChapterProbe','CapturePreferences'))==original
        self.call('MiniwowSessionProbe','ClickStart')
        self.wait_read(lambda:self.call('MiniwowPrebattleProbe','IsOpeningReady').lower()=='true','Home',60)
        self.load_observer()
        state=self.wait(lambda:s if (s:=self.observe())['input'] else None,'Home input',45)
        tasks,home=roundtrip(original)
        self.note('loaded',state)
        assert state['chapter']==tasks['chapterId']
        assert {t['id'] for t in state['tasks'] if t['status']=='Claimed'}=={t['id'] for t in tasks['tasks'] if t['status']==2}
        assert Counter(state['save']['receipts'])==Counter(home['receipts'])
        self.mark('loaded')


    def select_stage(self,stage):
        return self.note('selected-'+str(stage),self.pointer('SelectClick',owner='UIBattleStage',identity=stage))


class Fault(DirectLogin):
    def representative(self):
        self.enter(self.arguments.source)
        self.home()
        with self.video('ordinary-map/101006'):
            self.button('MapClick')
            self.button('StageClick')
            self.select_stage(101006)
            def selected():
                page=json.loads(self.call('Chapter076Observer','Page'))
                if any(x['stageId']==101006 and x['Selected'] for x in page['stage']):
                    return page
            self.note('stage',self.wait(selected,'stage selected',15))
            self.pointer('GatherClick',click=False)
            self.mark('before-recorder-exit')
            self.media.roll('preserve-stage')
            recorder=self.media.active[0].process
            recorder.terminate()
            recorder.wait(timeout=10)
            self.media.done.wait(1)
            self.media.check()
            raise AssertionError('Expected recorder exit guard')


if __name__=='__main__':
    import sys
    if len(sys.argv)==3 and sys.argv[2]=='--execute':
        execute(Fault,'fault',sys.argv[1],
                BASE/'MW078/history/20261215-042511-late/0034-claimed-61201-natural-preferences.json',
                'c939083ec7e9de2b582469575f76babe45e4b1b1f84b5e5002ae296e038505c1')
