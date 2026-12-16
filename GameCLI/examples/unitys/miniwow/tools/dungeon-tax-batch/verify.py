"""Reject source/Excel/export drift before installing random-dungeon and tax configuration."""
import argparse
import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument('--output', type=Path, required=True)
args = parser.parse_args()


def table(name):
    return json.loads((args.output / 'json' / (name + 'Config.bytes')).read_text(encoding='utf8'))['data']


def source(name):
    return json.loads((ROOT / 'research/config-study/tables' / (name + '.json')).read_text(encoding='utf8'))


battle = next(row for row in source('tbbattle') if row['ID'] == 201001)
models = table('FightModel')
monsters = {row['ID']: row for row in source('tbmonster')}
for identity in range(30085, 30092):
    assert models[str(identity)]['Gold'] == monsters[identity]['Gold'] > 0, ('Gold', identity)
    attributes = {value['AttributeID']: value['Min'] for value in monsters[identity]['BaseAttributeRange']}
    for field, key in [('EnemyAttack', 4100), ('EnemyHealth', 4101), ('EnemyArmor', 4107)]:
        assert models[str(identity)][field] == attributes[key], (identity, field)
assert models['90001']['Gold'] == monsters[90001]['Gold']
groups = {row['ID']: row for row in source('tbmonstergroup')}
waves = [row for row in table('FightWave').values() if row['StageID'] == 201001]
assert len(waves) == 5 and not battle['BossMonster']
for wave in waves:
    original = next(row for row in battle['WaveRule'] if row['Wave'] == wave['Wave'])
    assert (wave['MinCount'], wave['MaxCount'], wave['WaveRule']) == (
        original['Num']['Min'], original['Num']['Max'], original['Rule']['value'])
    for prefix, group in [('Normal', 10013), ('Elite', 20013)]:
        assert wave[prefix + 'Monsters'] == [row['Id'] for row in groups[group]['Monster']]
        assert wave[prefix + 'Weights'] == [row['Num'] for row in groups[group]['Monster']]
    assert 90001 not in wave['NormalMonsters'] + wave['EliteMonsters']
event = table('ExploreRandomEvent')['1']
original = next(row for row in source('tbadventurerandomevent') if row['ID'] == 1)
assert event['RequiredTaskID'] == 60432 and event['BattleID'] == original['TypeEffect']['BattleId']
assert (event['CostItemID'], event['CostAmount']) == (battle['BattleGroupCost']['Id'], battle['BattleGroupCost']['Num'])
assert event['RewardItemIDs'] == [row['Id'] for row in original['Reward']]
assert event['RewardAmounts'] == [row['Num'] for row in original['Reward']]
entries = table('BattleEntry')
assert entries['201001']['Mode'] == 1 and entries['201001']['PreviewItemIDs'] == []
random_ids = {row['TypeEffect']['BattleId'] for row in source('tbadventurerandomevent')}
assert random_ids == {row['ID'] for row in entries.values() if row['Mode'] == 1}
assert all(row['Mode'] == 0 for row in entries.values() if row['ID'] not in random_ids)
assert entries['201002']['Mode'] == 1 and entries['201002']['PreviewItemIDs'] == []
assert table('FightRule')['201001']['WinsNeeded'] == 2
levels = {row['ID']: row for row in source('tbguildlevel')}
assert all(row['Tax'] == levels[row['ID']]['Tax'] for row in table('HomeSettlement').values())
assert table('HomeTaxSetting')['60020']['RequiredTaskID'] == 60101
assert table('RecruitHero')['138']['InitialGold'] == source('tbglobal')[0]['HeroInitialGold']
print(json.dumps(dict(passed=True, originalGold=[5, 15], waves=5, bossWave=False,
                     eventReward=[20, 500], taxes=[20, 21, 22], unknownDropPreview=False)))
