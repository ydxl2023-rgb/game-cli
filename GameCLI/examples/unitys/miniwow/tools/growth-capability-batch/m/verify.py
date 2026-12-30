"""Check current batch inputs against original tables before formally installing e2cs output."""
import argparse
import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
parser = argparse.ArgumentParser()
parser.add_argument('--output', type=Path, required=True)
args = parser.parse_args()


def table(name):
    return json.loads((args.output / 'json' / (name + 'Config.bytes')).read_text(encoding='utf8'))['data']


def original(name, field='ID'):
    values = json.loads((ROOT / 'research/config-study/tables' / (name + '.json')).read_text(encoding='utf8'))
    return {row[field]: row for row in values}


levels = original('tbadventurerandomeventlevel')
features = json.loads((ROOT / 'research/config-study/tables/tbfeatureunlock.json').read_text(encoding='utf8'))
level_feature = next(row for row in features if row['ID']['name'] == 'EventLevel')
assert len(level_feature['UnlockNeedCondition']) == 1
assert level_feature['UnlockNeedCondition'][0]['Type']['name'] == 'ChapterTask'
for row in table('ExploreLevel').values():
    source = levels[row['ID']]
    assert (row['AreaID'], row['Level']) == (source['AreaId'], source['Level'])
    assert (row['CostItemID'], row['CostAmount']) == (source['UpgradeNeed']['Id'], source['UpgradeNeed']['Num'])
    assert row['QualityWeights'] == [value['Num'] for value in source['Weight']]
    assert row['RewardItemIDs'] == [value['Id'] for value in source['Reward']]
    assert row['RewardAmounts'] == [value['Num'] for value in source['Reward']]
    assert row['NextID'] == next((value['ID'] for value in levels.values()
        if value['AreaId'] == row['AreaID'] and value['Level'] == row['Level'] + 1), 0)
    assert row['AllowUpgrade'] == (row['NextID'] != 0)
    assert row['RequiredTaskID'] == level_feature['UnlockNeedCondition'][0]['Value']
assert set(table('ExploreLevel')) == {str(identity) for identity in levels}
horn = table('ExploreHornSetting')['1']
native = json.loads((ROOT / 'research/config-study/tables/tbglobal.json').read_text(encoding='utf8'))[0]
supply = native['AdventureRandomEventStamina']
for target, source in [('CostItemID', 'CostItemID'), ('CostAmount', 'CostItemNum'),
                       ('DayBuyLimit', 'DayBuyLimit'), ('OnceBuyNum', 'OnceBuyNum'), ('ItemID', 'ItemID'),
                       ('Capacity', 'Limit'), ('RefreshSeconds', 'RefreshTime'), ('RefreshAmount', 'RefreshNum')]:
    assert horn[target] == supply[source]
assert horn['ResetUtcOffsetHours'] == 8
for identity, item in [('2', 77001), ('3', 77011), ('4', 76001)]:
    row = table('ExploreDispatchEvent')[identity]
    assert (row['RewardItemID'], row['RewardAmount']) == (item, 1)
events = original('tbadventurerandomevent')
for row in table('ExploreRandomEvent').values():
    source = events[row['ID']]
    assert (row['Quality'], row['BattleID']) == (source['Quality'], source['TypeEffect']['BattleId'])
    assert row['RewardItemIDs'] == [value['Id'] for value in source['Reward']]
    assert row['RewardAmounts'] == [value['Num'] for value in source['Reward']]
assert set(table('ExploreRandomEvent')) == {str(identity) for identity in events}
green = original('tbbattle')[201002]
groups = original('tbmonstergroup')
monsters = original('tbmonster')
waves = [row for row in table('FightWave').values() if row['StageID'] == 201002]
assert len(waves) == len(green['WaveRule']) == 5 and green['BossMonster'] == []
for wave in waves:
    source = next(row for row in green['WaveRule'] if row['Wave'] == wave['Wave'])
    assert (wave['MinCount'], wave['MaxCount'], wave['WaveRule']) == (
        source['Num']['Min'], source['Num']['Max'], source['Rule']['value'])
    for prefix in ['Normal', 'Elite']:
        pool = groups[green[prefix + 'MonsterGroup'][0]]['Monster']
        assert wave[prefix + 'Monsters'] == [row['Id'] for row in pool]
        assert wave[prefix + 'Weights'] == [row['Num'] for row in pool]
        for value in pool:
            monster = monsters[value['Id']]
            model = table('FightModel')[str(value['Id'])]
            attributes = {row['AttributeID']: row['Min'] for row in monster['BaseAttributeRange']}
            for field, key in [('EnemyAttack', 4100), ('EnemyHealth', 4101), ('EnemyArmor', 4107)]:
                assert model[field] == attributes[key]
            assert model['Gold'] == monster['Gold']
            assert model['AttackPlayID'] == monster['AttackPlayId']
            assert model['IsElite'] == (monster['MonsterQuality']['name'] == 'Elite')
            assert model['IsBoss'] == (monster['MonsterQuality']['name'] == 'Boss')
            assert model['Column'] == monster['Column'] and model['Level'] == monster['MonsterLevel']
            assert value['Id'] != green['MonsterShow']
entry = table('BattleEntry')['201002']
assert entry['Mode'] == 1 and entry['RecommendPower'] == green['RecommendPower']
assert entry['PreviewItemIDs'] == []
claw = table('HomeBuildingItem')['76005']
claw_source = original('tbitem', 'Id')[76005]
assert claw['IconSource'] == claw_source['Icon']
assert claw['IconPath'] == table('BlacksmithMaterial')['76005']['IconPath']
common = table('CommonText')
language = table('Language')
for identity in [70008, 83003, 83008]:
    item = table('HomeBuildingItem')[str(identity)]
    assert original('tbitem', 'Id')[identity]['Quality']['value'] == 3
    assert item['QualityFramePath'] == 'Assets/Data/Widgets/Common/Icons/common_bg_24.png'
assert table('HomeBuildingItem')['70008']['SmallIconPath'] == (
    'Assets/Data/Widgets/Common/Icons/CommonIcon_small_zuanshi.png')
for key, text in [(claw['NameTextID'], claw_source['Name']), (claw['DescriptionTextID'], claw_source['Desc'])]:
    context = common[str(key)]['Context']
    assert (language[context] if context.isdecimal() else context) == text
setting = table('TaskSetting')['1']
assert setting['CapabilityRequiredTaskID'] == 60756
assert setting['CapabilityTaskIDs'] == [60757, 60860, 60861, 60862, 60758]
chapters = table('TaskChapter')
assert chapters['6']['TaskIDs'][-1] == setting['CapabilityRequiredTaskID']
assert chapters['7']['TaskIDs'] == [60972, *setting['CapabilityTaskIDs']]
release = json.loads((ROOT/'tools/task-config/chapter-release.json').read_bytes())
terminal = release['chapter']
assert (terminal, release['count']) in ((27, 2), (28, 10), (28, 11), (33, 5), (40, 4), (113, 5), (114, 7))
assert [chapters[str(i)]['NextChapterID'] for i in range(6, terminal+1)] == [*range(7, terminal+1), 0]
source = original('tbchaptertask')
assert source[27]['TaskId'] == list(range(62701,62709))
assert source[28]['TaskId'] == list(range(62801,62816))
assert source[33]['TaskId'][:6] == [63301,63302,63011,63012,62908,63303]
assert source[40]['TaskId'] == [63822,63823,63824,63825]
for n in range(27,41):
    expected = source[n]['TaskId']
    assert chapters[str(n)]['TaskIDs'] == (expected[:release['count']] if n == terminal else expected)
assert chapters['15']['TaskIDs'] == [61501, 61502, 61506, 61507, 61505]
building = original('tbbuildinglevel')
for identity in [60002002, 60018002]:
    row = table('HomeBuildingLevel')[str(identity)]
    assert row['BuildSeconds'] == 0
    costs = [value for value in table('HomeBuildingCost').values() if value['LevelID'] == identity]
    assert [(value['ItemID'], value['Amount']) for value in costs] == [
        (value['Id'], value['Num']) for value in building[identity]['BuildingUpCost']]
print(json.dumps(dict(passed=True, levels=len(levels), supportedTransition='all original area-local next rows', originalGreenWaves=5,
                     gatheringOutput='three user-approved quantities of one',
                     horn='original cost/capacity/recovery; approved UTC+8 daily boundary',
                     representativeTasks=5, chapterSevenEnabled=True)))
