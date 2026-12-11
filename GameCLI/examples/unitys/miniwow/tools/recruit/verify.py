"""Check source-to-export fidelity and recruitment prerequisites before installing tables."""
import argparse
import json
import math
from pathlib import Path

parser = argparse.ArgumentParser()
parser.add_argument('--output', required=True, type=Path)
args = parser.parse_args()
root = Path(__file__).resolve().parents[2]
source = json.loads((Path(__file__).parent / 'configuration-source.json').read_text(encoding='utf8'))
tables = {}
for sheet in source['sheets']:
    data = json.loads((args.output / 'json' / (sheet['name'] + 'Config.bytes')).read_text(encoding='utf8'))['data']
    tables[sheet['name']] = data
    assert len(data) == len(sheet['rows'])
    for row in sheet['rows']:
        for column, value in zip(sheet['columns'],row):
            actual = data[str(row[0])][column[0]]
            if column[1] == 'float':
                assert math.isfinite(actual) and math.isclose(actual, value, rel_tol=1e-6, abs_tol=1e-5), (sheet['name'],row[0],column[0])
            else:
                assert actual == value, (sheet['name'],row[0],column[0])
tasks = json.loads((args.output / 'json/TaskConfig.bytes').read_text(encoding='utf8'))['data']
groups = {row['GroupID'] for row in tables['RecruitDialogue'].values()}
for row in tables['RecruitStep'].values():
    assert str(row['ID']) in tasks and str(row['RequiredTaskID']) in tasks
    assert row['DialogueGroupID'] in groups
    assert row['Kind'] in [1,2,3,4,5]
    if row['Kind'] == 3:
        assert str(row['HeroID']) in tables['RecruitHero']
        assert tasks[str(row['ID'])]['Param1'] == row['HeroID']
    if row['Kind'] == 5:
        native = json.loads((root / 'research/config-study/tables/tbglobal.json').read_text(encoding='utf8'))[0]
        candidates = [hero['ID'] for hero in tables['RecruitHero'].values() if hero['TaskID'] == row['ID']]
        assert candidates == native['HeroCallFirst']['Pool']
        assert row['HeroID'] == native['HeroCallFirst']['DrawHero']
        assert row['CostItemID'] == native['HeroCallBase']['NeedItem']
        assert row['CostCount'] == native['HeroCallBase']['NeedNum']
results = json.loads((args.output / 'json/RecruitResultConfig.bytes').read_text(encoding='utf8'))['data']
heroes = {row['ID']: row for row in json.loads((root / 'research/config-study/tables/tbhero.json').read_text())}
stars = {row['ID']: row for row in json.loads((root / 'research/config-study/tables/tbherostar.json').read_text())}
assert set(results) == {'143', '127', '139', '138'}
items = {row['Id']: row for row in json.loads((root / 'research/config-study/tables/tbitem.json').read_text())}
for row in results.values():
    hero = heroes[row['ID']]
    assert row['InitialStar'] == hero['InitStar'] == 1
    assert row['ChipID'] == hero['ChipID']
    assert row['StarCost'] == stars[hero['StarGroup'] * 1000 + hero['InitStar']]['CostValue'] > 0
    activation = items[row['AutoUseItemID']]
    assert activation['AutoUse'] and activation['UseAble']
    assert activation['UseEffect']['HeroId'] == row['ID']
print(json.dumps({'passed':True,'tables':{key:len(value) for key,value in tables.items()}}))
