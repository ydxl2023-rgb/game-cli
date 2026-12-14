"""Offline preparation by default. Only the exclusive Unity operator may pass --execute."""
from pathlib import Path
import argparse
import json
import os
import re
import sys
import time

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
SHOP = ROOT / "tools/shop-market-system/acceptance"
CACHE = ROOT / "client/Library/GameCLI/EquipmentSystem"
sys.path.insert(0, str(SHOP))
import runner
from prepare import compile_observer, sha
from reconcile_preflight import reconcile
from cases import open_auction, use_offer, wait_home, enter_again, state, balance, table

runner.CACHE = CACHE / "observers"
runner.RUNS = CACHE / "runs"
runner.HERE = HERE


def build(label):
    """Extend only the staged 075 projection. Preserve pointer delivery and the 072 resident route."""
    assert re.fullmatch(r'[a-zA-Z0-9_-]+', label)
    stage = runner.CACHE / (label + '-sources')
    stage.mkdir(parents=True, exist_ok=False)
    sources = [HERE / 'EquipmentContracts.cs', SHOP / 'ShopObserver.cs', ROOT / 'tools/random-dungeon-system/CompletionObserver.cs']
    for path in sources:
        text = path.read_text(encoding='utf-8-sig')
        if path.name == 'ShopObserver.cs':
            replacements = {
                'foreach (var button in buttons)':
                'foreach (var button in buttons)\n'
                '        foreach (var uv in name == "DetailClose" || name == "ResultClose" || name == "BatchClose"\n'
                '            ? new[] { new Vector2(.5f,.5f), new Vector2(.12f,.78f), new Vector2(.88f,.2f),\n'
                '                new Vector2(.5f,.08f), new Vector2(.08f,.5f), new Vector2(.5f,.92f) }\n'
                '            : new[] { new Vector2(.5f,.5f) })',
                'var point = new Vector2((bounds[0] + bounds[2]) / 2, (bounds[1] + bounds[3]) / 2);':
                'var point = new Vector2(Mathf.Lerp(bounds[0], bounds[2], uv.x), Mathf.Lerp(bounds[1], bounds[3], uv.y));',
                'var key = name == "UIHomeEntry"':
                'if (model is VMBlacksmithEntry entry && !entry.shelf)\n'
                '            return checked((int)entry.identity);\n\n'
                '        var key = name == "UIHomeEntry"',
                'bool observe = name == "RefreshConfirm"':
                'bool observe = name == "CollectClick" || name == "RefreshConfirm"',
                '"UIShop", "UIMarketShop", "UIShopPurchase"':
                '"UIShop", "UIMarketShop", "UIShopPurchase", "UIBlacksmith", "UIBlacksmithConfirm"',
                'var data = village.Snapshot();':
                'var data = village.Snapshot();\n        var forge = entities.QueryEntity<BlacksmithEntity>();',
                'data.items, data.purchases,':
                'data.items, data.purchases, data.blacksmith, data.healthPoints, data.buildings,\n'
                '            data.explore.unlockedAreas,\n'
                '            scene = UnityEngine.Object.FindObjectOfType<HomeScene>().gameObject.scene.path,\n'
                '            cameras = Camera.allCameras.Select(camera => camera.name).ToArray(),\n'
                '            selection = forge.selectedRecipe,\n'
                '            batch = forge.quantity,'
            }
            for old, new in replacements.items():
                assert text.count(old) == 1, old
                text = text.replace(old, new)
        (stage / path.name).write_text(text, encoding='utf8')
    compile_observer.HERE = stage
    compile_observer.CACHE = runner.CACHE
    dll = compile_observer.build(label)
    compile_data = runner.read(dll.with_name('compile.json'))
    files = [ROOT / name for name in compile_data['sources']]
    files.extend(sources + [Path(__file__), HERE/'reconcile_preflight.py', SHOP/'runner.py', SHOP/'cases.py', Path(compile_observer.__file__)])
    dll.with_name('review.json').write_text(json.dumps({
        'sources': {str(p.relative_to(ROOT)): sha(p) for p in files},
        'references': compile_data['references'], 'dll': str(dll), 'sha256': sha(dll)
    }, indent=2), encoding='utf8')


def inputs(path):
    raw = json.loads(path.read_bytes())
    saved = json.loads(raw['home.homeentity.village'])
    costs = {row['ItemID']:row['Amount'] for row in table('BlacksmithCost').values()
             if row['RecipeID'] == 110001}
    recipe = table('BlacksmithRecipe')['110001']
    assert recipe['BuildingID'] == 60002 and recipe['PaperID'] == 0
    level = saved['buildings']['60002']
    assert 110001 in table('HomeBuildingLevel')[str(60002000 + level)]['NormalFormula']
    assert costs == {76001:12, 76002:5, 70001:67} and saved['blacksmith']['revenue'] > 0
    item = table('ShopGoods')['6011']
    assert item['ItemID'] == 76001 and item['Amount'] == 1 and item['CurrencyIDs'] == [70001]
    assert balance(saved, 76001) == 0 and balance(saved, 76002) >= costs[76002]
    assert balance(saved, 70001) >= item['Prices'][0] * costs[76001] + costs[70001]
    return costs


def verify_money(pointer, deltas):
    before, after = pointer['before'], pointer['committed']
    assert before['frame'] == pointer['frame'] == after['frame']
    assert before['heroGold'] == after['heroGold'] and before['heroGoldById'] == after['heroGoldById']
    assert pointer['owns'] and pointer['result']['accepted']
    for key, delta in deltas.items():
        assert balance(after, key) - balance(before, key) == delta, (key, delta)
    return before['blacksmith'], after['blacksmith']


def execute(r, path, mode, groups):
    assert mode == 'preflight' and not groups
    r.group = 'single-forge'
    costs = inputs(path)
    r.enter(path)
    identity = 2**53 + 1
    api = r.note('detached-serialization', r.parsed('EquipmentContracts', str(identity)))
    assert api['change'] == 'ChangeEquipment' and api['clock'] == 'AdvanceShop'
    assert api['actions'] == ['Lock','Dismantle','Enhance','Buyback','Supply']
    assert api['listing']['item']['id'] == identity and api['listing']['item']['affixes'] == [1,1]
    assert all(line['ids'] == [identity] and line['price'] == identity and line['materials']['76055'] == identity
               and line['expires'] == api['listing']['expires'] for line in api['restored'])
    first = state(r, 'initial')
    assert first['scene'] and first['cameras'] and first['ticks'] > 2**53
    assert first['buildings']['60002'] == 2 and first['blacksmith']['revenue'] == 976
    r.note('geometry', json.loads(r.call('MiniwowHomeProbe', 'GameViewGeometry')))
    with r.video('one-forge'):
        open_auction(r)
        use_offer(r, 6011)
        r.press('UIShopPurchase', 'AddTen')
        r.press('UIShopPurchase', 'PlusClick')
        chosen = r.view('order')
        assert (chosen['selectedId'], chosen['quantity']) == (6011,12)
        order = r.press('UIShopPurchase', 'ConfirmClick')
        verify_money(order, {70001:-12 * table('ShopGoods')['6011']['Prices'][0], 76001:12})
        receipt = order['committed']['materialTrades'][-1]
        assert receipt['offerId'] == 6011 and receipt['packs'] == 12 and receipt['utcTicks'] > 2**53
        r.wait(lambda: not state(r)['flights'], 'release material flights', 12)
        r.press('UIShop', 'CloseClick')
        wait_home(r, 'UIShop')
        r.walk_to(60002)
        r.press('UIHomeBuildingEntries', 'ForgeClick')
        r.press('UIBlacksmithEntry', 'SelectClick', 110001)
        r.press('UIBlacksmithConfirm', 'ConfirmClick', click=False)
        selected = state(r, 'selected')
        assert selected['selection'] == 110001 and selected['batch'] == 1
        assert all(balance(selected, key) >= amount for key, amount in costs.items())
        r.view('confirmation')
        forge = r.press('UIBlacksmithConfirm', 'ConfirmClick')
        old, new = verify_money(forge, {key:-amount for key,amount in costs.items()})
        added = [piece for piece in new['shelf'] if piece['id'] == old['nextId']]
        assert len(added) == 1 and added[0]['recipeId'] == 110001 and new['nextId'] == old['nextId'] + 1
        assert new['forged']['110001'] == old['forged'].get('110001',0) + 1
        assert new['revenue'] == old['revenue'] and old['sold'] == new['sold']
        r.press('UIBlacksmith', 'DetailClose', click=False)
        r.view('manufactured')
        close = r.press('UIBlacksmith', 'DetailClose')
        time.sleep(.7)
        claim = r.press('UIBlacksmith', 'CollectClick')
        before, after = verify_money(claim, {70001:new['revenue']})
        assert before == new and after == dict(new, revenue=0)
        r.note('timing', dict(confirmation=forge['stamp'],closed=close['stamp'],claim=claim['stamp']))
        r.press('UIBlacksmith', 'CloseClick')
        wait_home(r, 'UIBlacksmith')
    enter_again(r)
    restored = state(r, 'after-restart')
    assert restored['blacksmith'] == after
    assert any(row == receipt for row in restored['materialTrades'])
    r.note('dispatch-at-restart',reconcile(claim['committed'],restored))
    r.note('dispatch-and-business',reconcile(first,restored,{
        70001:new['revenue']-costs[70001]-12*table('ShopGoods')['6011']['Prices'][0],
        76001:12-costs[76001],76002:-costs[76002]}))
    r.note('route', dict(completed=True,formalRound=False,requiresManualVideoReview=True))


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('label')
    group = parser.add_mutually_exclusive_group()
    group.add_argument('--build', action='store_true')
    group.add_argument('--execute', action='store_true')
    args = parser.parse_args()
    if not __debug__:
        raise RuntimeError('Enable assertions')
    if args.build:
        build(args.label)
    _, record = runner.check_tool(args.label)
    inputs(ROOT / record['path'])
    if not args.execute:
        print('Offline only. Native chain, MP4 and restoration remain unverified.')
        return
    os.environ.setdefault('DOTNET_ROLL_FORWARD', 'Major')
    runner.execute = execute
    sys.argv = [str(Path(__file__)), args.label, 'preflight', '--execute']
    runner.main()


if __name__ == '__main__':
    main()
