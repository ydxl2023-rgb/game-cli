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
mode.add_argument('--open', action='store_true', help='Write only the 33-5 to 40-4 chapter boundary via UnityCLI.')
mode.add_argument('--verify', action='store_true', help='Also require exported chapter and prerequisite rows.')
args = parser.parse_args()
assert __debug__


def config(name):
    return json.loads((root/f'client/Assets/Data/Jsons/Excels/{name}Config.bytes').read_bytes())['data']


def sheet(name):
    return {r['ID']: r for r in read_sheet('propTask.xlsx', name)}


chapters = {r['ID']: r['TaskId'] for r in read_source('tbchaptertask')}
opened = {n: chapters[n] for n in range(27, 41)}
import subprocess
ticket = json.loads(subprocess.check_output(['node',str(root/'tools/development-tasks/tasks-db.mjs'),'--get','MW-056']))
order = sum(opened.values(), [])
assert order == ticket['original_task_ids'] and len(order) == len(set(order)) == 145
assert order[77:79] == [62908,63303] and order[-1] == 63825
assert opened[33][-2] == 62907 and opened[34][3:6] == [63404,63499,63405]
items = {r['Id']:r for r in read_source('tbitem')}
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
    'CampaignCompleteStage': 'HomeVillageEntity.ManorProgressFor',
    'MysticRealmCompleteStage': 'HomeVillageEntity.ManorProgressFor',
    'ManorHasGatheredResource': 'HomeVillageEntity.ManorProgressFor',
    'TotalHeroRecruitmentCount': 'RecruitSystem.ReportProgress',
    'TaxTime': 'TaxSystem',
    'ManorCheerOthersWinTimes': 'HomeVillageEntity.ManorProgressFor',
}


def compare(chapter, pos, identity):
    t, m, e, c = tasks[identity], matrix[identity], excel[identity], installed[str(identity)]
    shape = t['FinishConditionValues']
    params = [shape.get(f'Param{i}', 0) for i in range(1, 4)]
    assert (int(m['chapter']), int(m['position'])) == (chapter, pos)
    assert m['description'] == t['TaskDescription']
    # Keep the original matrix intact and check the approved local area label separately.
    label = '提升环形山脉探索等级' if identity == 63501 else t['TaskDescription']
    assert e['Description'] == label
    if identity == 63501:
        assert c['Description'] == '776431108' and params == [4, 0, 0] and c['FinishValue'] == 5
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



rows = []
for n,ids in opened.items():
    for pos,tid in enumerate(ids,1):
        row = compare(n,pos,tid)
        orig = tasks[tid]
        reuse = ('manor-resource-system/DELIVERY.md' if tid in order[:2] else
                 'manor-mystic-realm/DELIVERY.md' if tid in order[:18] else
                 'manor-campaign/DELIVERY.md' if tid == 62811 else
                 'manor-plunder-cheer/PROGRESS.md' if tid in order[:78] else '')
        row += [orig['NPCTalkID'], ' '.join(str(x['Id']) for x in orig['Reward'] if items[x['Id']]['AutoUse']),
                reuse,'历史辅助' if reuse else '待核实领']
        rows.append(row)
assert not any(t['TaskId'] in order for t in read_source('tbtaskunlock'))
conditions = Path(__file__).with_name('conditions.csv')
with io.StringIO(newline='') as f:
    csv.writer(f,lineterminator='\n').writerows([['chapter','position','task','description','condition','shape',
         'p1','p2','p3','target','guideChain','rewards','consumer','talk','autoUse','reuse','basis'],*rows])
    expected = f.getvalue().encode('utf-8-sig')
if args.verify:
    assert conditions.read_bytes() == expected
else:
    conditions.write_bytes(expected)

before = sheet('TaskChapter')
terminal = dict(chapter=40, count=4)
release = root/'tools/task-config/chapter-release.json'
old = json.loads(release.read_bytes())
assert old in (dict(chapter=33,count=5), terminal)
updates = []
for n,ids in chapters.items():
    assert before[n]['TaskIDs'] == encode(ids[:5] if n == 33 and old != terminal else ids)
    assert before[n]['NextChapterID'] == (n+1 if 1 <= n < old['chapter'] else 0)
    if 33 <= n <= 40:
        updates.append(dict(ID=n,TaskIDs=ids,NextChapterID=n+1 if n < 40 else 0))
if args.open:
    out = root/'client/Library/GameCLI/MW056/chapter'/datetime.datetime.now().strftime('%Y%m%d-%H%M%S')
    out.mkdir(parents=True)
    apply_plan(dict(sheets=[dict(file='propTask.xlsx',sheet='TaskChapter',fields=[],rows=updates[::-1])]),out)
    actual = sheet('TaskChapter')
    for row in updates:
        assert all(actual[row['ID']][k] == encode(v) for k,v in row.items())
    release.write_text(json.dumps(terminal,indent=2)+'\n',encoding='utf8')
if args.verify:
    assert old == terminal
    runtime = config('TaskChapter')
    for n,ids in chapters.items():
        assert runtime[str(n)]['TaskIDs'] == ids
        assert runtime[str(n)]['NextChapterID'] == before[n]['NextChapterID']
print('145 task definitions compared', old)
