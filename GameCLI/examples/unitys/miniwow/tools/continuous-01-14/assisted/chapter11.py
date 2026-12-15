"""Continue the accepted 10 to 11 boundary with the existing automatic offer case."""
from flow import *
from history import History
src=ROOT/'assisted/20261215-062237-872cfa77/checkpoints/00021.json'
sha='e959141d55f37bf9b47bbe2b48e92d4c9cf3c9b3e09b25a7ada8fb83f10c3e6c'
checked_restore(src.parents[1])
assert digest(src)==sha
tasks,old=roundtrip(read(src))
assert tasks['chapterId']==11 and not paid(old) and not old['firstRechargePopupDay']
assert old['lastFight']['won'] and 101005 in old['passedStages'] and old['receipts'].count(61194)==1
assert current(tasks,61195)['progress']==6 and current(tasks,61201)['status']==0
class OfferEntry(Assisted):
    def enter(self,path):
        self.pending=None
        self.login()
        assert not json.loads(self.call('MiniwowRuntimeProbe','Snapshot'))['instances']
        History.enter(self,path)
        t,s=self.mark('chapter11-auto')
        assert t['chapterId']==11 and s['receipts']==old['receipts'] and s['fightReceipts']==old['fightReceipts']
        assert current(t,61195)['progress']==6 and current(t,61201)['status']==0
        assert s['firstRechargePopupDay'] and not paid(s)
if __name__=='__main__' and sys.argv[1:]==['--execute']:
    assert verify('T3')=='productANew'
    execute(OfferEntry,'assisted','productANew',src,sha)
