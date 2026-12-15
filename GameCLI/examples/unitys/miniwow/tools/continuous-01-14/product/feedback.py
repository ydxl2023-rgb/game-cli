"""Historical dual shortage, resource HUD and rejected armor forging. Local validation by default."""
import argparse
from collections import Counter
from pathlib import Path
import sys

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from verified_session import Session, execute, verify, read, digest
from history import RECRUITED, DRAW_HASH
from late import config, verify_prefix
from preflight_chain import LEGACY

RECIPE = 110111
PANEL = 'UIBlacksmithConfirm'
STORE = 'UIBlacksmith'


def shortages(home, settled=True):
    return {key: sorted(v['heroId'] for v in home[key]['visits'].values()
                        if v['waitReason'] == 3 and v['phase'] in ((1,) if settled else (0, 1)))
            for key in ('hospital', 'inn')}


def forge_check(home):
    recipe = config('BlacksmithRecipe')[str(RECIPE)]
    assert recipe['BuildingID'] == 60016 and recipe['Level'] == 2 and not recipe['PaperID']
    assert home['buildings']['60016'] >= recipe['Level']
    costs = {r['ItemID']:r['Amount'] for r in config('BlacksmithCost').values() if r['RecipeID'] == RECIPE}
    assert costs == {76001:18, 76006:8, 70001:67}
    assert all(config('BlacksmithMaterial')[str(i)]['BuyoutPrice'] == 0 for i in costs)
    assert home['items'].get('76006', 0) < costs[76006]


def validate(label):
    assert label.isalnum()
    def manifest(name):
        return read(LEGACY/'cache'/(name+'-route')/'review.json')
    baseline, candidate = manifest(verify('T3')), manifest(label)
    assert Counter(baseline['sources'].values()) == Counter(candidate['sources'].values())
    assert digest(Path(candidate['dll'])) == candidate['sha256']
    assert digest(RECRUITED) == DRAW_HASH
    tasks, home = verify_prefix(read(RECRUITED))
    assert tasks['chapterId'] == 11 and 141 in home['recruit']['heroes']
    assert not home['recruit']['pendingCall'] and not home['recruit']['pendingRewards']
    assert shortages(home, False) == dict(hospital=[133,137,138,141], inn=[125,127,129,139,143])
    assert not home['hospital']['automatic'] and not home['inn']['automatic']
    assert home['items']['76006'] == 5
    forge_check(home)
    print('Verified T1 sources and historical dual shortage, recipe 110111, missing 76006', flush=True)


class Feedback(Session):
    def dual(self):
        def active():
            state = self.progress(True)
            rows = shortages(state['save'])
            if state['input'] and all(rows.values()):
                return dict(frame=state['frame'], stamp=state['stamp'], rows=rows)
        self.note('dual-shortage', self.wait(active, 'waiting visitors in both buildings', 45))
        self.note('resource-hud', self.heroes.call('Page', 'UIHome'))

    def panel(self):
        view = self.note('confirm', self.heroes.call('Page', PANEL))
        page, = view['pages']
        vm = page['bindings']
        assert page['active'] and vm['ForgeVisible'] and not vm['SaleVisible']
        assert vm['Quantity'] == '1' and vm['EquipmentIcon'] == config('BlacksmithRecipe')[str(RECIPE)]['IconPath']
        assert not vm['SupplyPanel']
        return page

    def representative(self):
        self.save('feedback-route', dict(sha256=digest(Path(__file__)), historicalOnly=True))
        self.enter(RECRUITED)
        self.home()
        with self.segment('dual-shortage'):
            self.dual()
            for building in (60018, 60016):
                self.note('before-walk', self.parsed('Navigation', building))
                self.walk_to(building)
                self.dual()
                self.note('after-walk', self.parsed('Navigation', building))
            self.mark('dual')
        with self.segment('armor-no-material'):
            self.pointer('ArmorClick', owner='UIHomeBuildingEntries')
            self.pointer('RecipesClick', owner=STORE, click=False, timeout=35)
            self.pointer('SelectClick', owner='UIBlacksmithEntry', identity=RECIPE)
            self.pointer('ConfirmClick', owner=PANEL, click=False)
            assert not self.panel()['bindings']['TransientFeedback']
            _, before = self.mark('before-rejection')
            forge_check(before)
            self.pointer('ConfirmClick', owner=PANEL)
            page = self.panel()
            assert page['bindings']['TransientFeedback'] == '材料不足'
            assert any(t['name'] == 'TransientFeedback' and t['text'] == '材料不足' for t in page['texts'])
            _, after = self.mark('after-rejection')
            assert before['blacksmith'] == after['blacksmith'] and before['items'] == after['items']
            assert before['receipts'] == after['receipts']
            self.pointer('CancelClick', owner=PANEL)
            self.pointer('CloseClick', owner=STORE)
            self.home()
            _, closed = self.mark('closed')
            assert closed['blacksmith'] == before['blacksmith'] and closed['items'] == before['items']


if __name__ == '__main__':
    parser = argparse.ArgumentParser()
    parser.add_argument('--observer', default='productANew')
    parser.add_argument('--execute', action='store_true')
    args = parser.parse_args()
    if not __debug__:
        raise RuntimeError('Assertions required')
    validate(args.observer)
    if args.execute:
        execute(Feedback, 'feedback', args.observer, RECRUITED, DRAW_HASH)
