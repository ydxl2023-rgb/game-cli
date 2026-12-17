"""Join immutable per-condition/receipt data and restored runtime indexes. No Unity interaction."""
from pathlib import Path
from datetime import datetime
import csv, json, hashlib
here=Path(__file__).resolve().parent
root=here.parent
base=root.parents[1]/'client/Library/GameCLI'
review=root/'independent/restore'
def read(p):
    return json.loads(p.read_bytes())
def rows(p):
    with p.open(encoding='utf-8-sig',newline='') as f:
        return list(csv.DictReader(f))
def save(name,records):
    with (here/name).open('w',encoding='utf-8-sig',newline='') as f:
        w=csv.DictWriter(f,fieldnames=records[0].keys(),lineterminator='\n')
        w.writeheader()
        w.writerows(records)
def keyed(records,key='task'):
    data={row[key]:row for row in records}
    assert len(data)==len(records)
    return data

sessions=keyed(rows(here/'sessions.csv'),'case')
events=rows(here/'events.csv')
plan=keyed(rows(root/'route/execution.csv'))
definitions=rows(root/'conditions.csv')
chapters={row['task']:row['chapter'] for row in definitions}
claims=keyed(rows(review/'history.csv')+[row for f in sorted(review.glob('R?-claims.csv')) for row in rows(f)])
assert len(definitions)==len(chapters)==145 and len(plan)==67
rules={
'AreaExploreLevelTo':'指定地区等级，消耗对应经验，63501按地区4',
'AssembleAreaQualityRandomBoss':'地区和稀有度均匹配的随机副本',
'AssembleRandomBossTimes':'随机副本完成次数',
'BuildingUpLevelTo':'指定建筑实际等级，逐级扣金币',
'CampaignCompleteStage':'指定战役关卡，核战役记录',
'ClearDesignatedDungeonChapter':'指定层 victories，待战和扫荡无效',
'CumulativeAdventureSelectArea':'指定地区切换次数',
'EquipHeroTimes':'实际入驻人数',
'FinishTalk':'对话结束回调，取消不提交',
'GuildLevelTo':'村庄等级，前置关和金币',
'HeroEquipmentLevel':'按参数筛选已穿戴装备的人数',
'ManorGatherResourceTimes':'激活后真实 Delivery 独立计数',
'ManorHasGatheredResource':'已有真实资源采集记录',
'ManorPlunderResourceTimes':'激活后成功抢夺，排除助威',
'MysticRealmCompleteStage':'指定难度与层数的秘境记录',
'PassedBattleId':'指定固定关胜利及唯一战报',
'TaxTime':'副本税金累计，排除纯挂机',
'TotalHeroRecruitmentCount':'招募累计次数',
'UpBlessTotalTimes':'领地祝福累计升级'}
matrix=[]
for row in definitions:
    i=row['task']
    receipt=claims.get(i,{})
    old=i not in plan
    spec=plan.get(i,{})
    kind=row['condition']
    ref=row['reuse'] or ('battle/README.md' if kind=='PassedBattleId' else 'route/floors.csv' if kind=='ClearDesignatedDungeonChapter' else 'SOURCES.md')
    basis=row.pop('basis')
    matrix.append({**row,'initialBasis':basis,'source':'tbchaptertask.TaskId / tbtask.ID / TaskProxy.UpdateTask',
        'activation':'按章派发或恢复，保存已领与激活基线','observation':rules[kind].split('，63501')[0] if i!='63501' else rules[kind],
        'receive':'手领 / TaskReceiveRequest','itemAutoUse':'无','validation':'原表、Excel、正式导出一致',
        'evidence':ref,'costItem':spec.get('cost item',''),'costBudget':spec.get('cost',''),
        'income':('副本税12次累计，见route/README.md' if i=='63499' else
                  '接续库存及固定关首通，见battles.csv' if kind=='AreaExploreLevelTo' and not old else
                  spec.get('first-clear exploration income','')) or ('历史实际收支见复用证据' if old else '接续库存与实际奖励'),
        'impact':'复核迁移与历史收据' if old else '辅助链实跑，画面按独立报告',
        'receiptStatus':('历史实领已复算' if old else '新增实领已复算') if receipt else '未独立确认',
        **{k:receipt.get(k,'') for k in ('case','run','pending','claimed','progress','reward','before_sha256','after_sha256')}})
save('delivery.csv',matrix)
save('new.csv',[x for x in matrix if x['task'] in plan])
supplements=[]
for f in sorted([*(base/'MW056').rglob('delta.json'),*(base/'Continuous/MW056-R2').glob('*/sample-*/delta.json')]):
    a=read(f)
    out=a.get('output',a.get('sha256'))
    assert hashlib.sha256((f.parent/'preferences.json').read_bytes()).hexdigest()==out
    supplements.append(dict(source=str(f.relative_to(base)).replace(chr(92),'/'),parent=a.get('input',a.get('parent')),
        output=out,delta=a['delta'],use='加载未生效' if 'MW056-R2' in str(f) else '隔离辅助'))
(here/'supplements.json').write_text(json.dumps(supplements,ensure_ascii=False,indent=2)+'\n',encoding='utf8')
segments=[]
for case,session in sessions.items():
    folder=base/'Continuous'/case/session['run']
    acted=[json.loads(s) for s in (folder/'actions.jsonl').read_bytes().splitlines()]
    times=[a['unix'] for a in acted if a.get('result',{}).get('dispatched')]
    tx=[e for e in events if e['case']==case]
    clips=[read(p) for mask in ['sealed','recovered'] for p in sorted(folder.glob('recordings-*/clip-*/'+mask+'.json'))]
    if not tx:continue
    start=min([float(x['origin']) for x in clips]+times+[datetime.fromisoformat(tx[0]['utc']).timestamp()])
    stage=tx[0]['chapter']
    collected=[]
    for e in tx:
        if e['newIDs']:
            assert chapters[e['newIDs']]==stage
            collected.append(e['newIDs'])
        if e['chapter']==stage and e!=tx[-1] and not e['label'].startswith('tower-to-'):continue
        stop=datetime.fromisoformat(e['utc']).timestamp()
        segment=dict(case=case,chapter=stage,through=e['label'],seconds=round(stop-start,3),pointers=sum(start<=t<stop for t in times),
            claimed=len(collected),ids=' '.join(collected),checkpoint=e['index'],sha256=e['sha256'],
            clips=' '.join(Path(x['video']).parents[1].name for x in clips if float(x['origin'])<=stop and float(x.get('last',stop))>=start),
            scope='独立不并入' if 'Side' in case else '主线')
        segments.append(segment)
        start=stop
        stage=e['chapter']
        collected=[]
save('segments.csv',segments)
print('matrix',len(matrix),'verified receipts',len(claims),'inputs',len(supplements),'segments',len(segments))
