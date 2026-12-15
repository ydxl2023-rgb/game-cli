from flow import *
src=ROOT/'assisted/20261215-061400-93962393/checkpoints/00021.json'
sha='b8ed892397a0855665e0e5ad5c11bc1e21286e8b1c55511d920e7802f6d8e887'
checked_restore(src.parents[1])
assert digest(src)==sha
tasks,old=roundtrip(read(src))
assert current(tasks,60981)['status']==1 and 60981 not in old['receipts']
assert not old['lastFight']['won'] and old['lastFight']['stageId']==101005 and old['fightReceipts'].count(old['lastFight']['attemptId'])==1
class ChapterTen(Assisted):
    def enter(self,path):
        super().enter(path)
        t,s=self.previous
        assert current(t,60981)['status']==1 and 60981 not in s['receipts'] and old['fightReceipts']==s['fightReceipts']
    def fixed(self):
        s=self.money()
        assert self.progress()['tracked']==61194 and 101005 not in s['passedStages']
        for slot in ('armor','rings'):
            counted=lambda state:sum(config('BlacksmithRecipe')[str(v['recipeId'])]['Quality']>=1 for v in state['blacksmith'][slot].values())
            require(counted(s)>=5 and counted(s)>counted(old),'No unchanged retry')
        return super().fixed()
if __name__=='__main__' and sys.argv[1:]==['--execute']:
    assert verify('T3')=='productANew'
    execute(ChapterTen,'assisted','productANew',src,sha)
