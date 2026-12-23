"""Read-only comparison of activity and forge sources, installed Excel output and used assets."""
import collections
import hashlib
import json
from pathlib import Path
import re
import runpy

import openpyxl

here = Path(__file__).resolve().parent
root = here.parents[1]
out = here / 'raw/a'
out.mkdir(exist_ok=True, parents=True)
excel = root / 'client/Assets/Data/Jsons/Excels'
source = root / 'research/config-study/tables'
digests = {}
rows = {}
assert __debug__


def digest(path):
    name = path.relative_to(root).as_posix()
    if name not in digests:
        digests[name] = hashlib.sha256(path.read_bytes()).hexdigest()


def read(path):
    digest(path)
    return json.loads(path.read_bytes())


def original(name):
    return read(source / f'tb{name}.json')


def installed(name):
    if name not in rows:
        data = read(excel / f'{name}Config.bytes')
        assert data['name'] == name[:1].lower() + name[1:] + 'Config'
        rows[name] = data['data']
    return rows[name]


def resources(row):
    for value in row.values():
        if isinstance(value, str) and value.startswith('Assets/'):
            digest(root / 'client' / value)
            digest(root / 'client' / (value + '.meta'))


def compare(book, only=None):
    for sheet in book:
        if only and sheet.title not in only:
            continue
        target = installed(sheet.title)
        values = list(sheet.values)
        selected = only.get(sheet.title) if only else None
        actual = set()
        for row in values[3:]:
            if selected is not None and row[0] not in selected:
                continue
            key = str(row[0])
            assert key not in actual
            actual.add(key)
            item = target[key]
            resources(item)
            for field, kind, val in zip(values[1], values[2], row):
                if not field:
                    continue
                current = item[field]
                if kind == 'enum':
                    val = enums['E' + field][val]
                elif kind == 'List<int>':
                    val = [int(v) for v in re.findall(r'-?\d+', val or '')]
                elif kind == 'List<int:Id,long:Num>':
                    val = [dict(Id=int(i), Num=int(n)) for i, n in re.findall(r'{(\d+),(\d+)}', val or '')]
                elif kind == 'string':
                    val = val or ''
                    if current != val:
                        current = installed('Language').get(current, current)
                assert current == val, (sheet.title, row[0], field, current, val)
        assert actual == (set(map(str, selected)) if selected is not None else set(target)), sheet.title


def workbook(name):
    path = root / 'config' / f'{name}.xlsx'
    digest(path)
    return openpyxl.load_workbook(path, read_only=True)


def check():
    digest(root / 'client/Assets/Scripts/Config/client/ExcelEnumDefine.cs')
    trial = runpy.run_path(str(root / 'tools/growth-trial/config/configure.py'))
    trial['verify'](*trial['project'](), excel)
    forge = runpy.run_path(str(root / 'tools/equipment-system/configure.py'))
    generated, _, _, formula, _ = forge['generate']()
    compare(generated)
    for key, value in formula.items():
        assert installed('HomeBuildingLevel')[str(key)]['NormalFormula'] == value
    for name in ('propBlacksmith', 'propGrowthTrial', 'propSevenDaySign'):
        compare(workbook(name))

    rewards = set()
    items = {i['Id']: i for i in original('item')}
    settings = original('global')[0]
    days = settings['SevenDaySign']['Items']
    assert len(days) == len(installed('SevenDaySignDay')) == 7
    for day, reward in enumerate(days, 1):
        item = items[reward['Id']]
        hero = item['UseEffect'].get('HeroId', 0)
        assert installed('SevenDaySignDay')[str(day)] == dict(ID=day, NeedDay=day, ItemID=item['Id'],
            ItemNum=reward['Num'], AutoUse=bool(hero), HeroID=hero)
        assert item['AutoUse'] == bool(hero)
        rewards.add(item['Id'])

    first = installed('FirstRechargeSetting')['1']
    product, = [p for p in original('pay') if p['ID'] == first['GoodsID']]
    assert product['PayType']['name'] == 'FirstRecharge' and product['Name'] == '6元礼包'
    assert first['PriceInCents'] == 600 and first['OpenSystem'] == 4
    assert first['ShineItems'] == settings['FirstChargeHighLevelRewards']
    offers = original('firstrecharge')
    assert len(offers) == len(installed('FirstRecharge')) == 7
    for offer in offers:
        expected = trial['pairs'](offer['Reward'])
        assert installed('FirstRecharge')[str(offer['ID'])]['Rewards'] == expected
        rewards.update(i['Id'] for i in expected)
    features = {r['ID']['name']: r for r in original('featureunlock')}
    for key, table, gate in [('FirstRecharge', 'FirstRechargeSetting', 61194),
                             ('SevenDaySign', 'SevenDaySignSetting', 61420),
                             ('TrialOfGrowth', 'GrowthTrialSetting', 61422)]:
        feature = features[key]
        condition, = feature['UnlockNeedCondition']
        setting, = installed(table).values()
        assert setting['FeatureID'] == feature['ID']['value']
        row = installed('HomeFeature')[str(setting['FeatureID'])]
        assert condition['Type']['name'] == 'ChapterTask' and condition['Value'] == row['RequiredTaskID'] == gate
        resources(row)
    tasks = {t['TaskID']: t for t in original('task')}
    ids = {i for day in installed('GrowthTrialTask').values() for i in day['TaskIDs']}
    assert len(ids) == 85 and len(installed('GrowthTrialGroup')) == 15 and len(installed('GrowthTrialProgress')) == 5
    rewards.update(map(int, installed('GrowthTrialItem')))
    guides = set()
    guide_source = {g['ID']: g for g in original('guidetask')}
    score = collections.Counter()
    conditions = collections.Counter()
    covered = ids | {61082, 60859, 61088, 60869, 61201, 61421, 61423}
    for task_id in sorted(covered):
        raw, row = tasks[task_id], installed('Task')[str(task_id)]
        kind = raw['FinishConditionType']['name']
        assert row['TaskConditionType'] == enums['ETaskConditionType'][kind]
        assert row['SourceConditionType'] == raw['FinishConditionType']['value']
        assert row['FinishValue'] == raw['FinishValue']
        assert row['Rewards'] == trial['pairs'](raw['Reward'])
        for param in ('Param1','Param2','Param3'):
            assert row[param] == raw['FinishConditionValues'].get(param, 0)
        assert row['GuideID'] == raw['JumpType']
        current = row['GuideID']
        while current > 0 and current not in guides:
            guides.add(current)
            step = installed('TaskGuide')[str(current)]
            assert step['NextID'] == guide_source[current]['NextID']
            current = step['NextID']
        if task_id not in ids:
            continue
        conditions[kind] += 1
        score[kind] += next(x['Num'] for x in row['Rewards'] if x['Id'] == 83001)
        if kind == 'ClearDesignatedDungeonChapter':
            assert str(row['Param1']) in installed('TowerFloor')
        if kind == 'ManorGatherResourceTimes':
            assert (row['Param1'], row['Param2']) == (-1, 0)
        if kind == 'AllStatueLevelTo':
            assert {x['Part'] for x in installed('StatuePart').values() if x['Lv'] == row['Param1']} == set(range(1,6))
        if kind == 'AnyWorkerReachLevel':
            assert row['FinishValue'] <= max(x['WorkerMaxLv'] for x in installed('ManorLevel').values())
    compare(workbook('propTask'), {'Task': covered, 'TaskGuide': guides, 'FirstRecharge': None,
        'FirstRechargeSetting': None, 'TaskRewardDisplay': rewards})
    report = dict(shops=len(installed('BlacksmithShop')), buildingLevels=len(formula),
        recipes=len(installed('BlacksmithRecipe')), costs=len(installed('BlacksmithCost')),
        firstRechargeDays=len(offers), signDays=len(days), rewardDisplays=len(rewards),
        trialTasks=len(ids), groups=len(installed('GrowthTrialGroup')), stages=len(installed('GrowthTrialProgress')),
        guides=len(guides), trialConditions=conditions, configuredScore=score,
        scoreWithoutRelics=sum(v for k, v in score.items() if not k.startswith('HaveRelic')),
        hashes=len(digests))
    (out / 'hashes.json').write_text(json.dumps(digests, indent=2), encoding='utf8')
    (out / 'check.json').write_text(json.dumps(report, indent=2), encoding='utf8')
    print(json.dumps(report))


if __name__ == '__main__':
    enum_text = (root / 'client/Assets/Scripts/Config/client/ExcelEnumDefine.cs').read_text(encoding='utf-8-sig')
    enums = {name: {k: int(v) for k, v in re.findall(r'(\w+) = (\d+)', fields)}
        for name, fields in re.findall(r'enum (\w+)\s+\{([^}]+)\}', enum_text)}
    check()
