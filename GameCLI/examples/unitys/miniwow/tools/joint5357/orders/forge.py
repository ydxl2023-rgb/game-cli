"""Exercise a real deployment change and original blacksmith recommendation chain."""
import argparse
import time
from play import Player, work, FORGE
from proof import audit, get, rules, source, table, total


def chain():
    raw = {row['ID']: row for row in source('tbguidetask')}
    node = table('Task')[str(rules['forge'])]['GuideID']
    visited = {}
    while node > 0:
        assert node not in visited
        cfg = table('TaskGuide')[str(node)]
        orig = raw[node]
        assert orig['NextID'] == cfg['NextID'] and orig['FNextID'] == cfg['FailureNextID']
        assert orig['GuideType']['name'] == 'Weak' and not orig['NeedSave']
        arg, = orig['ActionParam']
        expr = {'GuideFinger': 'GuideFinger("' + arg + '")', 'Wait': 'Wait(' + arg + ')',
                'Navigation': 'Navigate(' + arg.split('/')[0].split('_')[-1] + ')'}[orig['Action']]
        assert expr == cfg['ActionExpression'], (expr, cfg)
        visited[node] = (orig['Action'], arg)
        node = cfg['NextID']
    return visited


def deployment(pair):
    return {s['ownedHeroId'] for s in pair[1]['deployment']['slots']}


class Forge(Player):
    def call(self, owner, member, *args):
        if owner == 'OrderPointer':
            owner = 'DeploymentPointer'
        return super().call(owner, member, *args)

    def deploy(self, old, new):
        page = 'UIBattleDeployment'
        before = self.ledger('before-deploy')
        original = deployment(before)
        assert new not in original and str(new) in before[1]['growth']
        if not self.visible(page):
            if not self.visible('UIHero', 'DeployClick'):
                self.click('UIHomeEntry', 'OpenClick', 402)
            self.click('UIHero', 'DeployClick')
        trade = table('BlacksmithHero')[str(new)]['Trade']
        self.click(page, ('Tank', 'Captain', 'Ranger', 'Mage', 'Healer')[trade] + 'Click')
        self.snap('filtered')
        if old:
            assert old in original
            self.click('UIBattleDeploymentSlot', 'RemoveClick', old)
            assert deployment(self.ledger('removed')) == original - {old}
        self.click('UIBattleDeploymentHero', '', new)
        self.snap('deployed')
        self.click(page, 'CloseClick')
        after = self.ledger('after-deploy')
        assert deployment(after) == (original - {old}) | {new}
        assert get(before, 'forge') == get(after, 'forge')
        self.note('swapped', dict(before=sorted(original), after=sorted(deployment(after))))

    def guide(self):
        sequence = chain()
        self.note('chain', sequence)
        before = self.ledger('before-guide')
        assert get(before, 'forge')['status'] == 0
        forged = None
        for node, (kind, arg) in sequence.items():
            tag = str(node)
            if kind == 'Navigation':
                self.jump('forge')
                self.wait(lambda: self.visible(FORGE, 'RecipesClick'), 'real weapon store', 65)
            elif kind == 'Wait':
                time.sleep(float(arg))
            elif kind == 'GuideFinger':
                if '/dealList/' in arg and not self.visible(FORGE, 'DealClose'):
                    time.sleep(1.3)
                    self.snap(tag + '-closed')
                    self.note('unavailable-' + tag, dict(target=arg, reason='prior deal closed the page'))
                    break
                # The second recommendation opens a buyer popup. Close it by its own
                # real control while the guide is still resolving the underlying row.
                if forged and arg.endswith('/recommendCom'):
                    self.click('', arg, timeout=12, settle=0)
                    self.click(FORGE, 'DealClose', timeout=4)
                else:
                    self.click('', arg, timeout=12)
                if arg.endswith('/forgeBtn'):
                    forged = self.ledger('forge-submitted')
                    delta = total(forged[1]) - total(before[1])
                    assert delta == 1, 'No single confirmed output. Inspect material inventory and quote.'
                    self.note('production', audit(before, forged, 'forge', delta))
                if '/dealList/' in arg:
                    self.ledger('deal-' + tag)
            self.snap('step-' + tag)
        assert forged
        after = self.ledger('guide-result')
        assert total(after[1]) == total(forged[1]) and get(after, 'forge') == get(forged, 'forge')
        self.note('guide-progress', get(after, 'forge'))

    def execute(self, options):
        with self.record() as self.recorder:
            self.call('System.Reflection.Assembly', 'LoadFrom', str(work / 'DeploymentPointer.dll'))
            try:
                if options.action == 'deploy':
                    self.deploy(options.remove, options.add)
                else:
                    self.guide()
            finally:
                self.snap('end')
                self.ledger('end')


if __name__ == '__main__':
    parser = argparse.ArgumentParser()
    parser.add_argument('mode')
    parser.add_argument('action', choices=['deploy', 'guide', 'chain'])
    parser.add_argument('--remove', type=int, default=149, help='use 0 if a position is already free')
    parser.add_argument('--add', type=int, default=125)
    args = parser.parse_args()
    if args.action == 'chain':
        print(chain())
    else:
        Forge(args.mode).execute(args)
