"""Compare recovered tasks, capability CSV, production Excel, guide chains and installed configuration."""
import argparse
import csv
import datetime
import io
import json
from pathlib import Path
import sys

root = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(root/'tools/explore-system/configuration'))
from prepare_regions import read_sheet, read_source, apply_plan, encode

parser = argparse.ArgumentParser(description=__doc__)
mode = parser.add_mutually_exclusive_group()
mode.add_argument('--open', action='store_true', help='Write only the 28-11 to 33-5 chapter boundary via UnityCLI.')
mode.add_argument('--verify', action='store_true', help='Also require exported chapter and prerequisite rows.')
args = parser.parse_args()
assert __debug__


def config(name):
    return json.loads((root/f'client/Assets/Data/Jsons/Excels/{name}Config.bytes').read_bytes())['data']


def sheet(name):
    return {r['ID']: r for r in read_sheet('propTask.xlsx', name)}


chapters = {r['ID']: r['TaskId'] for r in read_source('tbchaptertask')}
opened = {n: chapters[n] for n in range(28, 33)}
opened[33] = chapters[33][:5]
assert opened == {
    28: list(range(62801, 62816)),
    29: [62901,62902,62903,62904,62905,62906,62909,62910,62911,62912],
    30: [63001,63002,63003,63004,63005,63006,63007,63008,63009,63010,63014,63015,63016,63017],
    31: list(range(63101, 63112)),
    32: list(range(63201, 63216)),
    33: [63301,63302,63011,63012,62908],
}
assert chapters[33][5] == 63303 and chapters[114][3] == 64224
tasks = {r['TaskID']: r for r in read_source('tbtask')}
guides = {r['ID']: r for r in read_source('tbguidetask')}
with (root/'tools/development-tasks/chapter-task-capabilities.csv').open(encoding='utf-8-sig') as f:
    matrix = {int(r['task_id']): r for r in csv.DictReader(f)}
installed = config('Task')
installed_guides = config('TaskGuide')
excel = sheet('Task')
excel_guides = sheet('TaskGuide')
consumers = {
    'HeroEquipmentLevel': 'BlacksmithEntity.CountEquippedHeroes',
    'PassedBattleId': 'BattleSystem.ReportPassed',
    'AreaExploreLevelTo': 'ExploreSystem.ReportProgress',
    'AssembleRandomBossTimes': 'BattleSystem.ReportProgress',
    'BuildingUpLevelTo': 'VillageTaskObservations.ReportProgress',
    'AssembleAreaQualityRandomBoss': 'BattleSystem.ReportSearchProgress',
    'GuildLevelTo': 'VillageTaskObservations.ReportProgress',
    'EquipHeroTimes': 'BattleSystem.ReportProgress',
    'CumulativeAdventureSelectArea': 'ExploreSystem.ReportProgress',
    'FinishTalk': 'RecruitSystem.ReportProgress',
    'UpBlessTotalTimes': 'HomeVillageEntity.ManorProgressFor',
    'ManorGatherResourceTimes': 'HomeVillageEntity.ManorProgressFor',
    'ClearDesignatedDungeonChapter': 'HomeVillageEntity.TowerProgressFor',
    'ManorPlunderResourceTimes': 'HomeVillageEntity.ManorProgressFor',
    'ManorCheerOthersWinTimes': 'HomeVillageEntity.ManorProgressFor',
}


def compare(chapter, pos, identity):
    t, m, e, c = tasks[identity], matrix[identity], excel[identity], installed[str(identity)]
    shape = t['FinishConditionValues']
    params = [shape.get(f'Param{i}', 0) for i in range(1, 4)]
    assert (int(m['chapter']), int(m['position'])) == (chapter, pos)
    assert m['description'] == t['TaskDescription'] == e['Description']
    assert json.loads(m['parameters']) == shape
    assert m['condition'] == t['FinishConditionType']['name'] == e['TaskConditionType']
    assert c['SourceConditionType'] == e['SourceConditionType'] == t['FinishConditionType']['value']
    assert e['TaskConditionShape'] == shape['$type'].split('.')[-1]
    for row in (e, c):
        assert params == [row['Param1'], row['Param2'], row['Param3']]
        assert int(m['target_value']) == t['FinishValue'] == row['FinishValue']
        assert int(m['guide_entry']) == t['JumpType'] == row['GuideID']
        assert row['NPCTalkID'] == t['NPCTalkID']
    assert json.loads(m['reward']) == t['Reward']
    rewards = [(r['Id'], r['Num']) for r in t['Reward']]
    assert [(r['Id'], r['Num']) for r in c['Rewards']] == rewards
    assert e['Rewards'] == ','.join(encode(list(pair)) for pair in rewards)
    node, chain = c['GuideID'], []
    while node > 0:
        assert node not in chain
        chain.append(node)
        original, actual, workbook = guides[node], installed_guides[str(node)], excel_guides[node]
        for field in ('NextID', 'GroupID', 'NeedSave'):
            assert original[field] == actual[field] == workbook[field]
        assert original['FNextID'] == actual['FailureNextID'] == workbook['FailureNextID']
        assert original['GuideType']['name'] == workbook['TaskGuideType']
        assert actual['ActionExpression'] == workbook['ActionExpression']
        node = original['NextID']
    return [chapter,pos,identity,m['description'],m['condition'],e['TaskConditionShape'],*params,c['FinishValue'],
            ' '.join(map(str, chain)), ' '.join(f'{key}x{amount}' for key,amount in rewards),consumers[m['condition']]]


rows = [compare(n,pos,tid) for n,ids in opened.items() for pos,tid in enumerate(ids,1) if n != 28 or pos > 11]
assert len(rows) == len({r[2] for r in rows}) == 59
assert rows[-1][10:12] == ['9014001 9014002 9014003 9014004 9014005 9014006', '70001x10']
assert compare(114,4,64224)[9:11] == [3, '1073001 1073002 1073003 1073004']
assert not any(t['TaskId'] in {r[2] for r in rows} for t in read_source('tbtaskunlock'))
assert all(str(i) in installed and i in excel for i in chapters[33][5:])
conditions = Path(__file__).with_name('conditions.csv')
with io.StringIO(newline='') as f:
    csv.writer(f,lineterminator='\n').writerows([['chapter','position','task','description','condition','shape',
                                                 'p1','p2','p3','target','guideChain','rewards','consumer'],*rows])
    expected = f.getvalue().encode('utf-8-sig')
if args.verify:
    assert conditions.read_bytes() == expected, 'conditions.csv differs from the 59 recovered task rows'
else:
    conditions.write_bytes(expected)

before = sheet('TaskChapter')
terminal = dict(chapter=33, count=5)
release = root/'tools/task-config/chapter-release.json'
assert before[27]['NextChapterID'] == 28 and before[27]['TaskIDs'] == encode(chapters[27])
assert json.loads(release.read_bytes()) in (dict(chapter=28,count=11),terminal)
updates = []
for n in reversed(opened):
    next_id = n + 1 if n < 33 else 0
    previous = chapters[n][:11] if n == 28 else chapters[n]
    assert before[n]['TaskIDs'] in (encode(previous), encode(opened[n]))
    assert before[n]['NextChapterID'] in (0, next_id)
    updates.append(dict(ID=n, TaskIDs=opened[n], NextChapterID=next_id))
if args.open:
    out = root/'client/Library/GameCLI/ManorPlunderCheer/chapter'/datetime.datetime.now().strftime('%Y%m%d-%H%M%S')
    out.mkdir(parents=True)
    apply_plan(dict(sheets=[dict(file='propTask.xlsx',sheet='TaskChapter',fields=[],rows=updates)]),out)
    print(out)
if args.open or args.verify:
    actual = sheet('TaskChapter')
    for row in updates:
        assert all(actual[row['ID']][k] == encode(v) for k,v in row.items())
        if args.verify:
            assert all(config('TaskChapter')[str(row['ID'])][k] == v for k,v in row.items())
    if args.open:
        release.write_text(json.dumps(terminal, indent=2)+'\n', encoding='utf8')
    assert json.loads(release.read_bytes()) == terminal
if args.verify:
    assert all(config('TaskChapter')[str(n)]['NextChapterID'] == 0 for n in chapters if n >= 33)
    entries = config('BattleEntry')
    assert all(entries[str(i)]['AreaID'] == 3 and entries[str(i)]['Mode'] == 0 for i in range(103001,103031))
    orange = config('ExploreRandomEvent')['12']
    assert (orange['AreaID'],orange['Quality'],orange['BattleID']) == (3,4,203005)
    assert orange['ConsumerAvailable'] and '203005' in entries
print('Compared 59 tasks. Terminal 33-5. Deferred',chapters[33][5:])
