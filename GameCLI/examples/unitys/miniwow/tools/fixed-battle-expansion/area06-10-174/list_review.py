"""Focused review of the forty-entry list. Uses a restored, already settled route."""
from live import Batch, r, idle, stages, continuation, safety, restored, prefix, first
import sys,time
from pathlib import Path

class ListReview(Batch):
    def independent(self):
        self.home()
        before=self.previous[1]
        idle(before)
        assert before['lastFight']['stageId']==107006 and before['explore']['currentAreaId']==7
        self.layout()
        with self.video('forty-rows'):
            self.stage_list()
            ids=stages[7]
            for stage in (ids[0],ids[19],ids[-1],ids[5],ids[6]):
                self.pointer('SelectClick',owner='UIBattleStage',identity=stage,click=stage in ids[5:7],scroll=True)
                time.sleep(.65)
                self.picture('row-'+str(stage))
            self.pointer('GatherClick',owner='UIBattleEntry',click=False)
            self.pointer('StageBackClick',owner='UIBattleEntry')
            self.pointer('CloseClick',owner='UIBattleEntry')
            self.home()
            _,after=self.mark('list-return')
            idle(after)
            for key in ('lastFight','fightReceipts','passedStages','receipts'):
                assert before[key]==after[key]
            assert after['explore']['currentAreaId']==7

if __name__=='__main__':
    assert __debug__
    safety()
    source,v=continuation(True)
    expected='dc1a3a740042dcb87c867f1740ba406d1b935eb47d8484e1345f265b50b7fd12'
    assert r.digest(source)==expected and not first.BACKUP.exists()
    if sys.argv[1:]==['--execute']:
        case=prefix+'R2'
        assert not (r.ROOT/case).exists()
        r.execute(ListReview,case,'DF174B',source,expected)
        folder,=(r.ROOT/case).iterdir()
        restored(folder)
        safety()
