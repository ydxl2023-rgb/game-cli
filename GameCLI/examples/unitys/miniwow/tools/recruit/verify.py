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
raw_dialogues = json.loads((root / 'research/config-study/tables/tbconversation.json').read_bytes())
completion_groups = {3034, 3035, 3038, 3047, 3048}
completion_lines = [row for row in raw_dialogues if row['GroupID'] in completion_groups]
assert len(completion_lines) == 6
shop_order = next(row['TaskId'] for row in json.loads(
    (root / 'research/config-study/tables/tbchaptertask.json').read_bytes()) if row['ID'] == 8)
shop_steps = {61082: (60016, 3039), 61088: (60003, 3040)}
shop_lines = [row for row in raw_dialogues if row['GroupID'] in {3039, 3040}]
arena_lines = [row for row in raw_dialogues if row['GroupID'] == 3049]
assert [line['ID'] for line in arena_lines] == [3049001]
manor_lines = [row for row in raw_dialogues if row['GroupID'] in {3050, 3051, 3052}]
assert [line['ID'] for line in manor_lines] == [3050001, 3051001, 3052001]
assert [line['ID'] for line in shop_lines] == [3039001, 3040001]
representative_battles = {str(identity) for identity in range(101005, 101013)}
random_battles = {str(row['TypeEffect']['BattleId']) for row in json.loads(
    (root / 'research/config-study/tables/tbadventurerandomevent.json').read_bytes())}
later_battles = [stage for area in json.loads(
    (root / 'research/config-study/tables/tbbattlearea.json').read_bytes())
    if 3 <= area['ID'] <= 20 for stage in area['Boss']]
for sheet in source['sheets']:
    data = json.loads((args.output / 'json' / (sheet['name'] + 'Config.bytes')).read_text(encoding='utf8'))['data']
    tables[sheet['name']] = data
    historical_ids = {str(row[0]) for row in sheet['rows']}
    additions = {'BattleEntry': representative_battles | random_battles | {str(i) for i in range(102001, 102013)}
                 | set(map(str, later_battles)),
                 'RecruitStep': set(map(str, shop_steps)) | {'61501', '62701', '63301', '63601'},
                 'RecruitDialogue': {'304601'} | {str(row['ID']) for row in completion_lines + shop_lines + arena_lines + manor_lines}}.get(sheet['name'], set())
    if sheet['name'] == 'RecruitHero':
        growth = json.loads((args.output / 'json/HeroGrowthConfig.bytes').read_text(encoding='utf8'))['data']
        initial_gold = json.loads((root / 'research/config-study/tables/tbglobal.json').read_bytes())[0]['HeroInitialGold']
        assert len(growth) == 57 and all(row['InitialGold'] == initial_gold for row in data.values())
        additions = set(growth) - historical_ids
        readiness = json.loads((args.output / 'json/HeroResourceConfig.bytes').read_bytes())['data']
        assert set(readiness) == set(growth)
        for identity in additions:
            row = data[identity]
            assert row['TaskID'] == 0 and row['InitialHealthPercent'] == 100
            if row['ActorID']:
                assert readiness[identity]['WorldReady'] and row['ActorID'] > 0
                assert row['Model'] and row['SkeletonPath'], ('world binding', identity)
            else:
                assert not readiness[identity]['WorldReady'] or identity == '125'
        actors = [row['ActorID'] for row in data.values() if row['ActorID']]
        assert len(actors) == len(set(actors)), 'Recruit world actors must remain unique'
    assert set(data) == historical_ids | additions, sheet['name']
    for row in sheet['rows']:
        for column, value in zip(sheet['columns'],row):
            actual = data[str(row[0])][column[0]]
            if sheet['name']=='RecruitDialogue' and column[0]=='PortraitPath':
                original = next(line for line in raw_dialogues if line['ID']==row[0])
                assert Path(value).stem.lower()==Path(original['CharacterImg']).name.lower()
                value = 'Assets/Data/Widgets/Recruit/FullBody/' + Path(original['CharacterImg']).name.lower() + '.png'
            if column[1] == 'float':
                assert math.isfinite(actual) and math.isclose(actual, value, rel_tol=1e-6, abs_tol=1e-5), (sheet['name'],row[0],column[0])
            else:
                assert actual == value, (sheet['name'],row[0],column[0])
tasks = json.loads((args.output / 'json/TaskConfig.bytes').read_text(encoding='utf8'))['data']
raw_battles = {row['ID']: row for row in json.loads(
    (root / 'research/config-study/tables/tbbattle.json').read_text(encoding='utf8'))}
raw_tasks = json.loads((root / 'research/config-study/tables/tbtask.json').read_text(encoding='utf8'))
texts = json.loads((args.output / 'json/CommonTextConfig.bytes').read_text(encoding='utf8'))['data']
language = json.loads((args.output / 'json/LanguageConfig.bytes').read_text(encoding='utf8'))['data']
entry_sheet = next(sheet for sheet in source['sheets'] if sheet['name'] == 'BattleEntry')
base_entry = dict(zip((column[0] for column in entry_sheet['columns']),
                      next(row for row in entry_sheet['rows'] if row[0] == 101002)))
for identity in sorted(representative_battles, key=int):
    actual = tables['BattleEntry'][identity]
    original = raw_battles[int(identity)]
    gather = next((row for row in raw_tasks
                   if row['FinishConditionType']['name'] == 'AssembleTargetFixBossTimes'
                   and row['FinishConditionValues'].get('Param1') == int(identity)), None)
    expected = dict(base_entry)
    expected.update(ID=original['ID'], AreaID=original['AreaId'],
                    TutorialTaskID=gather['TaskID'] if gather else 0,
                    RecommendPower=original['RecommendPower'], DropTipItemID=original['DropTips'], Mode=0)
    context = str(texts[str(actual['NameTextID'])]['Context'])
    assert language.get(context, context) == original['BattleName'], (identity, 'NameTextID')
    expected['NameTextID'] = actual['NameTextID']
    for field, value in expected.items():
        assert actual[field] == value, ('representative battle source mismatch', identity, field, value, actual[field])
mine = tables['BattleEntry']['102001']
original = raw_battles[mine['ID']]
area = next(row for row in json.loads((root / 'research/config-study/tables/tbbattlearea.json').read_bytes())
            if row['ID'] == original['AreaId'])
assert area['Boss'][0] == mine['ID'] == tasks['61506']['Param1']
assert mine['TutorialTaskID'] == 61506 and mine['Mode'] == 0
assert mine['AreaID'] == area['ID'] and mine['RecommendPower'] == original['RecommendPower']
assert mine['RequiredTaskID'] == base_entry['RequiredTaskID']
assert mine['PreviewItemIDs'] == [row['Id'] for row in area['RewardPreview']]
assert mine['DescriptionSourceTextID'] == 0 and not area['AreaDescNPC']
for field, expected in [('DescriptionTextID',area['AreaDesc']),('AreaTitleTextID',area['Name']),
                        ('NameTextID',original['BattleName']),('TitleTextID',original['SceneName'])]:
    context = texts[str(mine[field])]['Context']
    assert language.get(context, context) == expected, (field, expected)
assert area['Boss'] == list(range(102001, 102013))
for stage in area['Boss']:
    entry = tables['BattleEntry'][str(stage)]
    original = raw_battles[stage]
    task = tasks[str(entry['TutorialTaskID'])]
    assert task['Param1'] == stage and entry['Mode'] == 0
    assert entry['AreaID'] == original['AreaId'] == area['ID']
    assert entry['RecommendPower'] == original['RecommendPower']
    assert entry['DropTipItemID'] == original['DropTips']
    for field, expected in [('NameTextID', original['BattleName']), ('TitleTextID', original['SceneName'])]:
        context = texts[str(entry[field])]['Context']
        assert language.get(context, context) == expected, (stage, field, expected)
active_chapters = {task for chapter in json.loads((root / 'research/config-study/tables/tbchaptertask.json').read_bytes())
                   if chapter['ID'] <= 40 for task in chapter['TaskId']}
# Preserve the previous lake export including its late quest link. New stages only link active chapters.
chapter_goals = {r['FinishConditionValues']['Param1']: r['TaskID'] for r in raw_tasks
              if r['FinishConditionType']['name'] == 'PassedBattleId' and (r['FinishConditionValues']['Param1'] < 104001 or r['TaskID'] in active_chapters)}
for stage in later_battles:
    entry = tables['BattleEntry'][str(stage)]
    original = raw_battles[stage]
    assert entry['AreaID'] == original['AreaId'] == stage // 1000 - 100 and entry['Mode'] == 0
    assert entry['TutorialTaskID'] == chapter_goals.get(stage, 0)
    assert entry['RecommendPower'] == original['RecommendPower']
    assert entry['DropTipItemID'] == original['DropTips']
    for field, expected in [('NameTextID', original['BattleName']), ('TitleTextID', original['SceneName'])]:
        context = texts[str(entry[field])]['Context']
        assert language.get(context, context) == expected, (stage, field, expected)
# Original GuideManager.StartGuide reads TbGuideTask; its defeat entry opens conversation 3046.
raw_global = json.loads((root / 'research/config-study/tables/tbglobal.json').read_text(encoding='utf8'))[0]
raw_guides = {row['ID']: row for row in json.loads(
    (root / 'research/config-study/tables/tbguidetask.json').read_text(encoding='utf8'))}
defeat_guide = raw_guides[raw_global['DefeatGuideConversation']]
assert defeat_guide['ID'] == 8000006 and defeat_guide['Action'] == 'Conversation'
assert defeat_guide['ActionParam'] == ['3046'] and defeat_guide['NextID'] == -1
chapter_ids = {task_id for chapter in json.loads(
    (root / 'research/config-study/tables/tbchaptertask.json').read_bytes()) for task_id in chapter['TaskId']}
triggered = set()
for task in raw_tasks:
    if task['TaskID'] in chapter_ids and task['GuideConversationID']:
        guide = raw_guides[task['GuideConversationID']]
        assert guide['Action'] == 'Conversation'
        triggered.add(int(guide['ActionParam'][0]))
        for key in ('GuideConversationID', 'GuideConversationDelayTime'):
            assert tasks[str(task['TaskID'])][key] == task[key], (task['TaskID'], key)
assert triggered == completion_groups
for group in triggered:
    assert [r['ID'] for r in tables['RecruitDialogue'].values() if r['GroupID'] == group] == [
        r['ID'] for r in completion_lines if r['GroupID'] == group], ('conversation order', group)
for identity, (building, group) in shop_steps.items():
    task = next(row for row in raw_tasks if row['TaskID'] == identity)
    assert task['NPCTalkID'] == group and task['FinishConditionType']['name'] == 'FinishTalk'
    assert tasks[str(identity)]['NPCTalkID'] == group
    assert tables['RecruitStep'][str(identity)] == dict(
        ID=identity, Kind=1, BuildingID=building, RequiredTaskID=shop_order[shop_order.index(identity) - 1],
        DialogueGroupID=group, HeroID=0, CostItemID=0, CostCount=0, AutoClaim=0, RequiredBuildingLevel=1)
assert tasks['61501']['NPCTalkID'] == 3049 and tasks['61501']['GuideID'] == 1000040
assert tables['RecruitStep']['61501'] == dict(
    ID=61501, Kind=1, BuildingID=60021, RequiredTaskID=60321, DialogueGroupID=3049,
    HeroID=0, CostItemID=0, CostCount=0, AutoClaim=0, RequiredBuildingLevel=0)
assert tasks['62701']['NPCTalkID'] == 3050 and tasks['62701']['GuideID'] == 1000040
assert tables['RecruitStep']['62701'] == dict(
    ID=62701, Kind=1, BuildingID=60021, RequiredTaskID=61501, DialogueGroupID=3050,
    HeroID=0, CostItemID=0, CostCount=0, AutoClaim=0, RequiredBuildingLevel=0)
assert tasks['63301']['NPCTalkID'] == 3051 and tasks['63301']['GuideID'] == 1000040
assert tables['RecruitStep']['63301'] == dict(
    ID=63301, Kind=1, BuildingID=60021, RequiredTaskID=62701, DialogueGroupID=3051,
    HeroID=0, CostItemID=0, CostCount=0, AutoClaim=0, RequiredBuildingLevel=0)
assert tasks['63601']['NPCTalkID'] == 3052 and tasks['63601']['GuideID'] == 1000040
assert tables['RecruitStep']['63601'] == dict(
    ID=63601, Kind=1, BuildingID=60021, RequiredTaskID=63301, DialogueGroupID=3052,
    HeroID=0, CostItemID=0, CostCount=0, AutoClaim=0, RequiredBuildingLevel=0)
for line in completion_lines + shop_lines + arena_lines + manor_lines:
    actual = tables['RecruitDialogue'][str(line['ID'])]
    portrait = line['CharacterImg'].split('/')[-1] + '.png'
    assert actual['GroupID'] == line['GroupID']
    folder = 'Recruit/Portraits' if line in shop_lines else 'Recruit/FullBody'
    assert actual['PortraitPath'] == 'Assets/Data/Widgets/' + folder + '/' + portrait.lower()
    if line in shop_lines:
        assert (root / 'client' / actual['PortraitPath']).read_bytes() == (
            root / 'extracted-resources/assets/data/ui/fullbody' / portrait.lower()).read_bytes()
    assert actual['Direction'] == line['Direction']
    for key, raw_key in [('SpeakerTextID', 'CharacterName'), ('ContentTextID', 'Content')]:
        context = str(texts[str(actual[key])]['Context'])
        assert language.get(context, context) == line[raw_key], (line['ID'], key)
defeat_dialogues = [row for row in raw_dialogues if row['GroupID'] == int(defeat_guide['ActionParam'][0])]
assert [row['ID'] for row in defeat_dialogues] == [304601]
original = defeat_dialogues[0]
actual = tables['RecruitDialogue'][str(original['ID'])]
expected = {'ID': original['ID'], 'GroupID': original['GroupID'],
            'SpeakerTextID': actual['SpeakerTextID'], 'ContentTextID': actual['ContentTextID'],
            'PortraitPath': 'Battle/Settlement/' + original['CharacterImg'].rsplit('/', 1)[1],
            'Direction': original['Direction']}
assert actual == expected, ('defeat conversation source mismatch', original['ID'])
for field, source_field in [('SpeakerTextID', 'CharacterName'), ('ContentTextID', 'Content')]:
    context = str(texts[str(actual[field])]['Context'])
    assert language.get(context, context) == original[source_field], (original['ID'], field)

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
heroes = {row['ID']: row for row in json.loads((root / 'research/config-study/tables/tbhero.json').read_bytes())}
stars = {row['ID']: row for row in json.loads((root / 'research/config-study/tables/tbherostar.json').read_bytes())}
assert set(results) == {'143', '127', '139', '138'}
items = {row['Id']: row for row in json.loads((root / 'research/config-study/tables/tbitem.json').read_bytes())}
for row in results.values():
    hero = heroes[row['ID']]
    assert row['InitialStar'] == hero['InitStar'] == 1
    assert row['ChipID'] == hero['ChipID']
    assert row['StarCost'] == stars[hero['StarGroup'] * 1000 + hero['InitStar']]['CostValue'] > 0
    activation = items[row['AutoUseItemID']]
    assert activation['AutoUse'] and activation['UseAble']
    assert activation['UseEffect']['HeroId'] == row['ID']
print(json.dumps({'passed':True,'tables':{key:len(value) for key,value in tables.items()},
                  'originalRepresentativeBattleEntries': sorted(int(identity) for identity in representative_battles),
                  'originalDefeatDialogueIDs': [row['ID'] for row in defeat_dialogues],
                  'battleExtensionValidator': 'tools/battle-system/config/verify_formal_export.py'}))
