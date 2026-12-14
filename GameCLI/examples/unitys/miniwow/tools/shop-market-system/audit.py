"""Read-only consistency checks. This does not exercise the client or issue receipts."""
import csv
import json
from collections import Counter, defaultdict
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]


def table(name):
    source = ROOT / 'research/config-study/tables' / f'tb{name}.json'
    return json.loads(source.read_text(encoding='utf-8-sig'))


def require(ok, location):
    if not ok:
        raise ValueError(location)


def catalog():
    path = ROOT / 'tools/development-tasks/shop-market-source-catalog.csv'
    with path.open(encoding='utf-8-sig', newline='') as source:
        rows = list(csv.DictReader(source))
    types = {'AuctionHouse': 6, 'Material': 4, 'GoldShop': 18}
    goods = [g for g in table('shop') if g['ShopType']['name'] in types]
    by_id = {g['Id']: g for g in goods}
    expected = set(range(6001, 6019)) | set(range(401, 408)) | set(range(409, 463))
    require(len(goods) == len(rows) == 79 and set(by_id) == expected
            and {int(r['ShopID']) for r in rows} == expected, 'catalog identity')
    items = {i['Id']: i for i in table('item')}
    tiers = Counter()
    for row in rows:
        g = by_id[int(row['ShopID'])]
        item = items[g['Goods']['Id']]
        condition = g['UnlockCondition'] or {}
        kind = g['ShopType']['name']
        require(g['ShopType']['value'] == types[kind], g['Id'])
        if kind == 'AuctionHouse':
            tiers[item['Tier']] += 1
            require(g['Limit'] == 999999 and g['RepeatType']['name'] == 'Never', g['Id'])
        for price in g['Price']:
            require(price['Id'] in items and price['Num'] > 0, g['Id'])
        fields = dict(ShopType=kind, Name=g['GoodName'], ItemID=item['Id'],
                      AmountPerPack=g['Goods']['Num'], Tier=item['Tier'],
                      PricesItemID_Amount='|'.join(f"{p['Id']}:{p['Num']}" for p in g['Price']),
                      LimitPacks=g['Limit'], RepeatType=g['RepeatType']['name'], Group=g['Group'],
                      UnlockType=condition.get('Type', {}).get('name', ''),
                      UnlockValue=condition.get('Value', ''), LockHide=g['LockHide'],
                      Sort=g['Sort'], Discount=g['Discount'])
        for field, value in fields.items():
            require(row[field] == str(value), (g['Id'], field, row[field], value))
    require(tiers == {k: 3 for k in range(1, 7)}, tiers)
    require({k for k, g in by_id.items() if not g['Price']} == {401, 402}, 'free offers')
    return by_id


def levels(goods):
    gold = {k: v for k, v in goods.items() if v['ShopType']['value'] == 18}
    groups = set()
    seen = set()
    levels = table('guildlevel')
    require(sorted(x['ID'] for x in levels) == list(range(1, 40)), 'levels')
    for level in levels:
        n = level['ID']
        candidates = defaultdict(list)
        require(len(set(level['Goods'])) == len(level['Goods']), n)
        for key in level['Goods']:
            g = gold[key]
            c = g['UnlockCondition']
            require(c['Type']['name'] == 'GuildLevel', key)
            candidates[g['Group']].append((c['Value'], key))
        for group, versions in candidates.items():
            require(len(set(v for v, _ in versions)) == len(versions), (n, group))
            eligible = [v for v in versions if v[0] <= n]
            threshold, key = max(eligible) if eligible else min(versions)
            groups.add(group)
            if eligible:
                seen.add(key)
            if n in (6, 7) and group == gold[413]['Group']:
                require((threshold, key) == (7, 413), n)
        if n in (6, 7):
            require(413 in level['Goods'], n)
    return len(groups), sorted(set(gold) - seen)


def consumers():
    show = table('shopshow')
    require([(s['ShopType']['value'], s['Feature']['value']) for s in show] == [(18, 0), (4, 1013)], 'show')
    lang = {x['ID'] for x in table('language') if x['SimpleChinese']}
    require(all(s[k] in lang for s in show for k in ('DescInfo', 'DescTitle')), 'help')
    feature = next(f for f in table('featureunlock') if f['ID']['value'] == 1013)
    require([(c['Type']['name'], c['Value']) for c in feature['UnlockNeedCondition']]
            == [('ChapterTask', 61431)], 'gate')
    require(next(x for x in table('chaptertask') if x['ID'] == 14)['TaskId'][:2]
            == [61431, 61418], 'chapter order')
    tasks = {x['TaskID']: x for x in table('task')}
    for key, condition, value in [(60102, 124, 77001), (60108, 124, 77011), (61418, 67, 83008)]:
        task = tasks[key]
        require(task['FinishConditionType']['value'] == condition
                and task['FinishConditionValues']['Param1'] == value, key)
    sources = Counter(t['FinishConditionValues']['Param1'] for t in tasks.values()
                      if t['FinishConditionType']['name'] == 'ShopTypeBuyCumulativeTimes')
    require(sources == {6: 14, 18: 1}, sources)
    settings = table('global')[0]
    require([(x['Hour'], x['Minute']) for x in settings['MaterialShopRefreshStage']]
            == [(0, 0), (8, 0), (16, 0)], 'schedule')
    quota = settings['MaterialShopFreeRefresh']
    require([quota[k] for k in ('ItemID', 'Limit', 'RefreshTime', 'RefreshNum')] == [70049, 1, 86400, 1]
            and settings['MaterialShopDiamondRefresh'] == [], 'quota')
    areas = {x['ID']: x['QuickBuyNum'] for x in table('battlearea')}
    for n in range(1, 7):
        require(areas[n] == ([1, 10] if n == 1 else [1, 10, 100]), n)


if __name__ == '__main__':
    offers = catalog()
    count, missing = levels(offers)
    consumers()
    print(f'Source only: 79 offers, 39 levels, {count} groups, 2 tabs, 6 tiers. Unselected gold IDs: {missing}')
    require(not missing, missing)
