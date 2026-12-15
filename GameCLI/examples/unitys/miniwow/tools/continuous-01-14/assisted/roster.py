"""Roster action before the ninth buyer can visit the store. No supplemental credit."""
from equipment_case import *
src=ROOT/'assisted/20261215-064250-615333c0/checkpoints/00002.json'
sha='5452bed17b2dc14e3111a6e9b2d613566374fe9126645da5f6f88a1c35a1e80a'
checked_restore(src.parents[1])
assert digest(src)==sha
t,s=roundtrip(read(src))
roster=({s['heroId']}|set(s['recruit']['heroes']))&ready
def deployed(state):
    return {r['ownedHeroId'] for r in state['deployment']['slots']}
assert config('HomeSettlement')[str(s['settlementLevel'])]['DeployHero']==len(roster)==9
assert roster-deployed(s)=={137} and current(t,61203)['progress']==7
class Roster(Assisted):
    def enter(self,path):
        super().enter(path)
        assert self.previous[1]['heroGoldById']==s['heroGoldById']
        self.home()
        self.recruit_or_deploy()
        _,after=self.mark('ninth-buyer')
        assert deployed(after)==roster and after['blacksmith']==s['blacksmith']
if __name__=='__main__' and sys.argv[1:]==['--execute']:
    assert verify('T3')=='productANew'
    execute(Roster,'assisted','productANew',src,sha)
