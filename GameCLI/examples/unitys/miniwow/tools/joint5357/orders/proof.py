"""Read installed tables, source tables and real captured preferences without editing any of them."""
import base64
import gzip
import json
from functools import cache
from pathlib import Path
import sys

if not __debug__:
    raise RuntimeError('Assertions must be enabled')

root = Path(__file__).resolve().parents[3]


@cache
def table(name):
    return json.loads((root / 'client/Assets/Data/Jsons/Excels' / (name + 'Config.bytes')).read_bytes())['data']


def source(name):
    return json.loads((root / 'research/config-study/tables' / (name + '.json')).read_bytes())


chapter = source('tbchaptertask')[-1]
installed = table('TaskChapter')[str(chapter['ID'])]
assert chapter['ID'] == 114 and installed['TaskIDs'] == chapter['TaskId'] and not installed['NextChapterID']
keys = chapter['TaskId'][-3:]
names = ('call', 'arena', 'forge')
rules = dict(zip(names, keys, strict=True))
source_rows = {r['TaskID']: r for r in source('tbtask') if r['TaskID'] in keys}
for key, condition in zip(keys, ('HeroRecruitmentCount', 'PVPTimes', 'ForgeAnyEquipment'), strict=True):
    orig, row = source_rows[key], table('Task')[str(key)]
    assert orig['FinishConditionType'] == dict(name=condition, value=row['SourceConditionType'])
    assert orig['FinishConditionValues']['$type'].endswith('.EmptyCondition')
    assert not any(row[k] for k in ('Param1', 'Param2', 'Param3', 'ConditionItems'))
    assert row['TaskConditionShape'] == 1 and orig['FinishValue'] == row['FinishValue'] == 3
    assert row['GuideID'] == orig['JumpType']
    assert row['Rewards'] == [{k: p[k] for k in ('Id', 'Num')} for p in orig['Reward']] == [dict(Id=70001, Num=10000)]


def read(path):
    data = json.loads(Path(path).read_bytes())
    return json.loads(data['task.taskcollectionentity.chapterid']), json.loads(data['home.homeentity.village'])


def balance(v, key):
    return v['items'].get(str(key), 0)


def total(v):
    return sum(v['blacksmith']['forged'].values())


def get(snapshot, name):
    t, v = snapshot
    assert t['chapterId'] == chapter['ID']
    key = rules[name]
    task, = [s for s in t['tasks'] if s['id'] == key]
    target = table('Task')[str(key)]['FinishValue']
    if name == 'forge':
        progress = total(v) - task['forgeBaseline'] + task.get('forgeCarry', 0)
        assert progress >= 0
        progress = min(progress, target)
    else:
        counter = v.get('taskCalls', {}) if name == 'call' else v['arena']['activeCounts']
        progress = counter.get(str(key), 0)
    assert 0 <= progress <= target and task['progress'] == progress, (task, progress)
    paid = v['receipts'].count(key)
    assert paid <= 1 and (not paid or progress == target)
    assert task['status'] == int(progress == target) + paid
    return task


def audit(before, after, name, delta=1):
    a, b = before[1], after[1]
    old, new = get(before, name), get(after, name)
    assert old['status'] == new['status'] or old['status'] == 0 and new['status'] == 1
    assert new['progress'] == min(old['progress'] + delta, table('Task')[str(rules[name])]['FinishValue'])
    assert set(a['receipts']) == set(b['receipts'])
    for other in names:
        if other != name:
            assert get(before, other) == get(after, other)
    detail = dict(task=old['id'], before=old, after=new)
    if not delta:
        assert old == new
        if name == 'call':
            for field in ('callResults', 'regularCount', 'callReceipts'):
                assert a['recruit'][field] == b['recruit'][field]
        elif name == 'arena':
            assert a['arena'] == b['arena']
            for item in (70041, 70042, 190003, 70008):
                assert balance(a, item) == balance(b, item)
        else:
            assert a['blacksmith'] == b['blacksmith']
        return detail
    if name == 'call':
        left, right = a['recruit'], b['recruit']
        assert not left['pendingCall']
        token, = set(right['callResults']) - set(left['callResults'])
        assert all(right['callResults'][k] == v for k, v in left['callResults'].items())
        assert set(right['callReceipts']) == set(left['callReceipts']) | {token}
        assert token not in left['callReceipts'] and right['regularCount'] == left['regularCount'] + 1
        order = right['callResults'][token]
        hero = next(x for x in source('tbhero') if x['ID'] == order['heroId'])
        owned = hero['ID'] in left['heroes'] or a['heroId'] == hero['ID']
        assert order['newHero'] == (not owned)
        assert order['candidates'] == [x for x in left['callCandidates'] if x not in left['callDrawn']]
        assert order['heroId'] in order['candidates'] and order['poolSequence'] == left['callPoolSequence']
        assert set(right['heroes']) == set(left['heroes']) | (set() if owned else {hero['ID']})
        settings = table('RecruitCallSetting')['1']
        n = order['multiplier']
        assert n == left['callMultiplier'] and n in (1, settings['Multiple'])
        fragments = (n - int(not owned)) * hero['TranslateChip']
        assert fragments == order['fragments'] == balance(b, hero['ChipID']) - balance(a, hero['ChipID'])
        item, amount = settings['CostItemID'], settings['CostCount'] * n
        if left['callDrawn']:
            item = settings['DiamondID']
            discount = settings['SecondDiscount' if len(left['callDrawn']) == 1 else 'ThirdDiscount']
            amount = n * settings['WhistleDiamondPrice'] * discount // 100
        assert item == order['costItemId'] and amount == order['costCount'] == balance(a, item) - balance(b, item)
        detail.update(token=token, order=order)
    elif name == 'arena':
        settings = table('ArenaSetting')['1']
        left, right = a['arena'], b['arena']
        record = right['records'][0]
        report = json.loads(gzip.decompress(base64.b64decode(record['archive'], validate=True)))
        assert left['participation'] + 1 == right['participation'] == record['id']
        assert not left['pending'] and all(x['id'] != record['id'] for x in left['records'])
        assert report['attemptId'] == 'arena:' + str(record['id']) and report['mode'] == 3
        assert record['uid'] == (1 << 32) + report['defId'] and record['uid'] in left['opponents']
        rounds = report['formation'][0]['encounters'][0]['rounds']
        actions = sum(len(r['actions']) for r in rounds)
        assert actions > 0
        prefix = 'Victory' if report['won'] else 'Defeat'
        rewards = dict(zip(map(str, settings[prefix + 'ItemIDs']), settings[prefix + 'Amounts'], strict=True))
        assert record['rewards'] == rewards
        ticket = settings['TicketItemID']
        assert balance(a, ticket) - balance(b, ticket) == 1
        for k in rewards.keys() | record['history'].keys():
            assert balance(b, k) - balance(a, k) == rewards.get(k, 0) + record['history'].get(k, 0)
        detail.update(report=report['attemptId'], won=report['won'], actions=actions, rewards=rewards)
    else:
        left, right = a['blacksmith'], b['blacksmith']
        ids = list(range(left['nextId'], right['nextId']))
        assert len(ids) == delta == total(b) - total(a)
        pieces = right['shelf'][-delta:]
        assert [x['id'] for x in pieces] == ids and right['shelf'][:-delta] == left['shelf']
        recipe, = {x['recipeId'] for x in pieces}
        assert right['forged'][str(recipe)] - left['forged'].get(str(recipe), 0) == delta
        costs = {r['ItemID']: r['Amount'] * delta for r in table('BlacksmithCost').values() if r['RecipeID'] == recipe}
        assert costs
        for key, cost in costs.items():
            assert balance(a, key) - balance(b, key) == cost, (key, cost, balance(a, key), balance(b, key))
        detail.update(ids=ids, recipe=recipe, costs=costs)
    return detail


def sale(before, after):
    """Verify that the single newly forged item went to its actual buyer without another forge."""
    a, b = before[1], after[1]
    left, right = a['blacksmith'], b['blacksmith']
    piece = left['shelf'][-1]
    key = str(piece['recipeId'])
    recipe = table('BlacksmithRecipe')[key]
    assert recipe['BuildingID'] == 60002 and recipe['Slot'] == 1
    hero, = [k for k, item in right['equipped'].items() if item['id'] == piece['id']]
    assert right['equipped'][hero] == piece and piece not in right['shelf']
    assert right['sold'].get(key, 0) - left['sold'].get(key, 0) == 1
    assert sum(right['sold'].values()) - sum(left['sold'].values()) == 1
    assert right['revenue'] - left['revenue'] == recipe['Price']
    assert right['forged'] == left['forged'] and get(before, 'forge') == get(after, 'forge')
    def wallet(v):
        return v['heroGold'] if str(v['heroId']) == hero else v['heroGoldById'].get(hero, 0)
    return dict(hero=hero, instance=piece['id'], recipe=key, price=recipe['Price'],
                walletBefore=wallet(a), walletAfter=wallet(b), task=get(after, 'forge'))


def resume(before, after):
    for name in names:
        assert get(before, name) == get(after, name)
    a, b = before[1], after[1]
    assert a.get('taskCalls', {}) == b.get('taskCalls', {})
    assert a['blacksmith'] == b['blacksmith']
    for key in ('records', 'participation', 'activeCounts'):
        assert a['arena'][key] == b['arena'][key]
    for key in ('callReceipts', 'callResults', 'regularCount'):
        assert a['recruit'][key] == b['recruit'][key]
    return {name: get(after, name) for name in names}


if __name__ == '__main__':
    args = sys.argv[1:]
    if not args:
        print('source / installed', rules)
    elif args[0] == 'resume':
        print(resume(read(args[1]), read(args[2])))
    elif args[0] == 'sale':
        print(sale(read(args[1]), read(args[2])))
    elif args[0] == 'show':
        current = read(args[1])
        print({name: get(current, name) for name in names})
    else:
        print(audit(read(args[1]), read(args[2]), args[0], int(args[3]) if len(args) > 3 else 1))
