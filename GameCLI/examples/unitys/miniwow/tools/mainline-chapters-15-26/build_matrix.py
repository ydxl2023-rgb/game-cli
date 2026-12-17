"""Generate the static MW-055 ledger. The live run and round results are separate."""
import csv
import json
from pathlib import Path

import openpyxl

out = Path(__file__).resolve().parent / 'matrix'
root = out.parents[2]
original = root / 'research/config-study/tables'
exports = root / 'client/Assets/Data/Jsons/Excels'
out.mkdir(exist_ok=True)


def source(name, key='ID'):
    return {r[key]: r for r in json.loads((original / f'tb{name}.json').read_bytes())}


def data(name):
    return {int(k): v for k, v in json.loads((exports / f'{name}Config.bytes').read_bytes())['data'].items()}


def table(name):
    sheet = book[name]
    sheet.reset_dimensions()
    return {r[0]: (n, r) for n, r in enumerate(sheet.values, 1) if n > 3 and r and r[0]}


def save(name, rows):
    with (out / name).open('w', encoding='utf-8-sig', newline='') as stream:
        writer = csv.DictWriter(stream, fieldnames=list(rows[0]))
        writer.writeheader()
        writer.writerows(rows)


def short(obj):
    return json.dumps(obj, ensure_ascii=False, separators=(',', ':'))


book = openpyxl.load_workbook(root / 'config/propTask.xlsx', read_only=True)
excel, ec, eg = map(table, ['Task', 'TaskChapter', 'TaskGuide'])
book.close()
tasks, chapters = source('task', 'TaskID'), source('chaptertask')
items, guides = source('item', 'Id'), source('guidetask')
features = list(json.loads((original / 'tbfeatureunlock.json').read_bytes()))
language = source('language')
et, exported, guide, display = map(data, ['TaskChapter', 'Task', 'TaskGuide', 'TaskRewardDisplay'])
auto = data('TaskSetting')[1]['AutoUseItemIDs']
texts = json.loads((exports / 'LanguageConfig.bytes').read_bytes())['data']
positions = [(n, pos, tid) for n in range(15, 27) for pos, tid in enumerate(chapters[n]['TaskId'], 1)]
ids = [i for n, pos, i in positions]
assert len(set(ids)) == len(ids) == 88 and ids[-1] == 62610
with (root / 'tools/development-tasks/chapter-task-capabilities.csv').open(encoding='utf-8-sig') as file:
    caps = [r for r in csv.DictReader(file) if 15 <= int(r['chapter']) <= 26]
assert [(int(r['chapter']), int(r['position']), int(r['task_id'])) for r in caps] == positions
assert not any(r['TaskId'] in ids for r in source('taskunlock').values())
assert not any(str(i) in r['Param'] for r in source('guidetrigger').values() for i in ids)
talks = source('conversation')
assert talks[3049001]['GroupID'] == 3049 and data('RecruitStep')[61501]['DialogueGroupID'] == 3049

receipts = {
    'FinishTalk': '对话完成｜Recruit 60021，60321已领，3049001结束',
    'CumulativePVPTimes': '历史累计｜arena.participation，实战扣票并生成战报，回放不计',
    'PassedBattleId': '历史胜利｜passedStages 含指定ID，胜场结算后核奖励',
    'ClearDesignatedDungeonChapter': '历史胜利｜tower.victories 含指定层ID，首奖和随机实例分账',
    'HaveStatueNumber': '当前装配｜totems.inStatue，Tier≥P1 且 Quality整除2≥P2',
    'BuildingUpLevelTo': '当前等级｜buildings[P1]，核升级收据和村金实扣',
    'AreaExploreLevelTo': '当前等级｜explore.areaLevels[P1]，扣83004后核对应等级',
    'AssembleRandomBossTimes': '历史累计｜randomVictories，已胜可预填，集结不计',
    'TaxTime': '历史累计｜tax.collections，实际领税，挂机单独到账不计',
    'GuildLevelTo': '当前等级｜settlementLevel，核村庄升级实扣与槽位',
    'TotalHeroRecruitmentCount': '历史累计｜recruit.regularCount，按正式招募提交计次',
    'EquipHeroTimes': '当前人数｜deployment.slots，校验有效归属与唯一英雄',
    'HeroEquipmentLevel': '当前人数｜Worn 按英雄去重，Tier≥P1、Quality≥P2、Slot=P3',
    'CumulativeStatueUpGrade': '历史累计｜statueUpgrades，按已支付部位强化增量，晋升不计',
    'AssembleAreaQualityRandomBoss': '历史累计｜randomEvents.victories，实例区=P1且定义品质=P2',
    'CumulativeExpeditionRefreshTimes': '历史累计｜explore.search.purchases，成功手动付费请求去重',
    'SweepDungeon': '激活后累计｜tower.activeCounts[任务]，成功扣钥匙并入库，按数量',
    'CumulativeAdventureSelectArea': '历史累计｜explore.areaSelections[P1]，实际切图成功',
}
history = {
    61501: 'arena-system/independent/media-R3.md chapter 18.468–43.096s',
    61502: 'arena-system/independent/media-R3.md chapter 44.959–109.007s，65.30–76.91缺帧',
    61506: 'tower-system/independent/R1.md A 01–08，记录索引，未复核PTS',
    61507: 'statue-system/independent/R2-chapter.md 7.10–15.90s',
    61505: 'statue-system/independent/R2-chapter.md 19.10–31.10s',
}
rows, reward_rows, guide_rows = [], {}, {}
for index, (n, pos, i) in enumerate(positions):
    chapter = chapters[n]['TaskId']
    edge = n+1
    if n == 26:
        if et[27]['NextChapterID'] == 28:
            assert et[27]['TaskIDs'] == chapters[27]['TaskId']
            assert et[28]['TaskIDs'] == chapters[28]['TaskId'][:10] and not et[28]['NextChapterID']
        else:
            assert et[27]['TaskIDs'] == chapters[27]['TaskId'][:2] and not et[27]['NextChapterID']
    assert ec[n][1][2] == '{' + ','.join(map(str, chapter)) + '}' and ec[n][1][3] == edge
    t, c, e = tasks[i], caps[index], exported[i]
    line, x = excel[i]
    condition = t['FinishConditionType']
    params = t['FinishConditionValues']
    jump = 1031001 if i == 62202 else t['JumpType']
    args = [params.get(f'Param{k}', 0) for k in (1, 2, 3)]
    assert json.loads(c['parameters']) == params and json.loads(c['reward']) == t['Reward']
    assert c['condition'] == condition['name'] and int(c['target_value']) == t['FinishValue']
    assert int(c['guide_entry']) == t['JumpType'] and c['description'] == t['TaskDescription']
    serialized = ','.join('{%d,%d}' % (r['Id'], r['Num']) for r in t['Reward'])
    expected = [i, i, t['TaskName'], t['TaskDescription'], t['Icon'], condition['name'], condition['value'],
                params['$type'].split('.')[-1], *args, None, t['FinishValue'], t['ShowTips'], jump, serialized,
                t['QuestValue'], t['BuildingType']['name'], t['BuildingType']['value'], t['NPCTalkID'],
                t['Priority'], t['TipsDelayTime'], t['GuideConversationDelayTime'], t['GuideConversationID']]
    assert list(x[:24]) == expected, (i, x, expected)
    checks = [key for key in ('Icon', 'FinishValue', 'ShowTips', 'QuestValue', 'NPCTalkID', 'Priority',
                               'TipsDelayTime', 'GuideConversationDelayTime', 'GuideConversationID') if t[key] != e[key]]
    assert not checks and e['SourceConditionType'] == condition['value'] and e['SourceBuildingType'] == x[18]
    assert [e[f'Param{k}'] for k in (1, 2, 3)] == args and not e['ConditionItems']
    assert e['Rewards'] == [dict(Id=r['Id'], Num=r['Num']) for r in t['Reward']]
    assert texts.get(e['Description'], e['Description']) == t['TaskDescription']
    assert texts.get(e['Name'], e['Name']) == t['TaskName']
    effects = []
    for r in t['Reward']:
        k = r['Id']
        item, ui = items[k], display[k]
        assert item['AutoUse'] == (k in auto)
        for key in ('IconPath', 'QualityFramePath'):
            assert (root / 'client' / ui[key]).is_file(), (k, ui[key])
        name = language.get(item['Name'], {}).get('SimpleChinese', item['Name'])
        if item['AutoUse']:
            assert item['UseEffect']['Num'] == r['Num'] == 1
            effects.append(f"{k}→{item['UseEffect']['DefId']}×1 唯一实例")
        reward_rows[k] = dict(ID=k, 名称=name, 原图=item['Icon'], 原效果=short(item['UseEffect']),
                              AutoUse=item['AutoUse'], 图标=ui['IconPath'], 品质框=ui['QualityFramePath'])
    routes = []
    for entry in dict.fromkeys((t['JumpType'], jump)):
        stack, seen = [entry], []
        while stack:
            g = stack.pop()
            if g <= 0 or g in seen:
                continue
            raw, local = guides[g], guide[g]
            assert raw['NextID'] == local['NextID'] and raw['FNextID'] == local['FailureNextID']
            assert eg[g][1][7] == local['ActionExpression'] and eg[g][1][6] == local['ConditionExpression']
            seen.append(g)
            stack.extend((raw['FNextID'], raw['NextID']))
            guide_rows[g] = dict(ID=g, 原动作=raw['Action'], 原参数=short(raw['ActionParam']),
                                 类型=raw['GuideType']['name'], 保存=raw['NeedSave'], 条件=local['ConditionExpression'],
                                 动作=local['ActionExpression'], Next=raw['NextID'], Failure=raw['FNextID'])
        routes.append('/'.join(map(str, seen)))
    opened = [f"{r['ID']['value']} {r['ID']['name']}" for r in features
              if any(q['Type']['name']=='ChapterTask' and q['Value']==i for q in r['UnlockNeedCondition'])]
    issues = []
    if et[n]['TaskIDs'] != chapter or et[n]['NextChapterID'] != edge:
        issues.append('章链')
    if e['GuideID'] != jump:
        issues.append('引导')
    rows.append(dict(章=n, 位置=pos, 任务=i, 名称=t['TaskName'], 说明=t['TaskDescription'],
                     原表=f'tbchaptertask[{n}].TaskId[{pos-1}] → tbtask[{i}]',
                     Excel=f'Task!{line} / TaskChapter!{ec[n][0]}', 条件=condition['name'], 原号=condition['value'],
                     参数=short(params), 目标=t['FinishValue'], 口径与业务收据要求=receipts[condition['name']],
                     派发=f'第{n-1}章全领后整章派发', 下个位置=ids[index+1] if index+1<len(ids) else 0,
                     后继章=edge, 原功能开放条件引用=' / '.join(opened), 原建筑=t['BuildingType']['name'],
                     NPC=t['NPCTalkID'], 完成引导=t['GuideConversationID'], 原跳转=t['JumpType'], 实际源表跳转=jump,
                     引导节点原至本地=' → '.join(routes), 奖励=serialized, AutoUse=' / '.join(effects) or '无',
                     领取='手领', 预期前后='进行→达标待领→经济收据与已领各一次',
                     原始字段=short(t), 导出核对='待刷新 ' + '/'.join(issues) if issues else '匹配',
                     历史原片索引=history.get(i, '无本批前置原片'), 本批实测='另见实跑台账，静态表不签运行'))
save('tasks.csv', rows)
save('guides.csv', list(guide_rows.values()))
save('rewards.csv', list(reward_rows.values()))
print(len(rows), 'positions,', len(guide_rows), 'guide nodes,', len(reward_rows), 'items')
assert all(r['导出核对']=='匹配' for r in rows), 'Installed chapter edges or guide differ. Rerun after official export.'
