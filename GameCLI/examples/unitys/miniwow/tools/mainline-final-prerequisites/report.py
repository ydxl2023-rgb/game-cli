from freeze import here,root,raw,read,sha
from pathlib import Path
import csv,json,html
runs=read(here/'runs.json')
cases={}
def save(path,rows):
    with (here/(path+'.csv')).open('w',encoding='utf-8-sig',newline='') as f:
        w=csv.DictWriter(f,fieldnames=rows[0].keys())
        w.writeheader()
        w.writerows(rows)
    cases[path]=rows
def snap(path):
    return json.loads(read(path)['home.homeentity.village'])
events=[]
for run in runs:
    before=snap(root/run['source'])
    for j,x in enumerate(run['checkpoints'],1):
        p=root/run['run']/'checkpoints'/f'{j:05}.json'
        v=snap(p)
        assert sha(p)==x['sha256']
        assert before['receipts']==v['receipts']
        changes={k:v['items'].get(k,0)-before['items'].get(k,0) for k in sorted(set(v['items'])|set(before['items'])) if v['items'].get(k,0)!=before['items'].get(k,0)}
        events.append(dict(case=run['case'],checkpoint=j,label=x['label'],sha256=x['sha256'],items=json.dumps(changes),daily=json.dumps(v['daily']),trial=json.dumps(v['growthTrial']['counts']),chapter=x['chapter']))
        before=v
save('transactions',events)
print([(x['case'],x['label'],x['items'][:120]) for x in events if x['label'] in ['high-box','sign','paid','trial-box','arena-result-8','swept','high-tasks','tasks']])
last=next(x for x in reversed(events) if x['case']=='Joint057-R3end')
daily=json.loads(last['daily'])
trial=json.loads(last['trial'])
high=3 in daily['stages']
summary='实领 30/60/90 分箱，助威、抢夺、集结、塔、参战、招募、采集和扫荡有真实收据' if high else '实领 '+str(daily['stages'])+' 阶段，详见 transactions.csv'
rows=[
(34,'A/F','复核三店、三槽和交易防重','077/051、Closure03、Q13/Q20、screen-ring','196 配方、616 成本、54 等级核表，复算历史交易','无，沿用批准气泡差异','装备前置可用'),
(36,'A/F','区分自动呈现、手动确认和测试福利','61201、first-history、quality-01-14','7 日展示核表，R1sign 手动打开、长屏关闭，无领取','无，未测试支付或点击测试领取','查看契约可用'),
(37,'C/D/G','接入六种事件，修复招募行 ID 和前往限制，补秘境引导','61431、Q18、每日旧档及拒绝证据',summary,'藏品抽取和原 TurfWar 引导未完成'+('' if high else '，90 分箱未证'),'61431 可用，整单仍为直接依赖'),
(39,'A/B','核实跨日累计与补领、英雄首次和重复两条分支','61421、首日领取与旧收据','7 项核表、周期 30 例；实领 145 和重复转片 10，重启保留','无，未逐日等待七天','签到前置可用'),
(40,'C/D/G','接入三种计数与五类状态，补工人、圣印和英雄引导','61423、历史开放、领奖和封存','85 行、15 组、5 阶段，周期 23 例；90002、90006、301 实领','藏品等级和品质 9 行、原 TurfWar 导航待接','61423 可用，整单仍为直接依赖'),
(42,'B/D/F/H','结算增加每日与试炼观察，核独立参战接口','D-PRE、JointArena-R2-guide、三进程恢复','实跨日、第 8 场扣票 1、两个活动各计一次，隔离周界防重','真实跨周缺证，64226 待 053 实发','接口就绪，阻断 053 及 057'),
(46,'A/B','复核区域品质过滤、付费搜索和失败防重','072、62102/62107/62302、R6/R9、历史取消','重放重复及零券拒绝，区域 6 实战 206001 回城','无，R6 冻片不作动态通过依据','搜索与结算可用'),
(71,'A/F','核 57 人、44 房间、4620 播放绑定与批准的 158 动画','070、HeroBatch2Arena/3、158 采样','主城 129 点击语音，隔离死亡、逃跑及 Close 停音','资源无缺件，未产生真实逃跑事件或逐人听验','既有资源可用，新增逃跑机制归 070'),
(73,'A/B','重算 223 事件、23 场景、446 组及 1561 怪物身份','073 R3、206003、固定副本共享表现','资源哈希、材质和引用，206001 扣费、战果及返还','无，206005 未自然抽中，仅按共享机制覆盖','随机副本资源可用')]
items=[]
for n,cls,work,reuse,test,gap,effect in rows:
    old=read(raw/f'{n}.json')
    items.append(dict(number=n,id=old['id'],title=old['title'],before=old['status'],status='blocked' if n in [37,40,42] else 'done',category=cls,work=work,reuse=reuse,test=test,gap=gap,effect=effect))
save('tickets',items)
def subset(fields):
    return [{k:x[k] for k in fields.split()} for x in items]
issues=subset('id category reuse work test gap effect')
for row,x in zip(issues,items):
    old=read(raw/(str(x['number'])+'.json'))
    row.update(requirement=old['definition']['scope'],previous=old['progress_notes'][-420:])
save('historical-issues',issues)
save('acceptance',subset('id test status gap effect'))
save('evidence-reuse',subset('id reuse work category'))
save('mechanisms',subset('id work test effect'))
cfg=lambda name:read(root/f'client/Assets/Data/Jsons/Excels/{name}Config.bytes')['data']
dailySources=['PrepareDaily','RecordRandomAssembly','FinishTower','SettleArena','RecruitEntity','Inn/Hospital/Blacksmith','RecordManorGather','DeliverManor','StartMystic','未接藏品','DeliverManor']
consumers=[]
original={x['TaskID']:x for x in read(root/'research/config-study/tables/tbtask.json')}
for t in cfg('Task').values():
    k=t['ID']
    if not 80001<=k<=80011 and not 90001<=k<=90086:continue
    src=original[k]
    kind=src['FinishConditionType']['name']
    service=dailySources[k-80001] if k<90000 else ('未接藏品' if 'Relic' in kind else 'CaptureTrial / '+kind)
    consumers.append(dict(id=k,condition=kind,parameters=[t['Param1'],t['Param2'],t['Param3']],target=t['FinishValue'],guide=t['GuideID'],source=service,rewards=json.dumps(t['Rewards']),navigation='TurfWar 待接' if t['GuideID']==9004001 else '藏品待接' if 'Relic' in kind else '按原表'))
assert len(consumers)==96
save('consumers',consumers)
save('resources',[dict(id=x['id'],scope=x['work'],check=x['test'],detail=x['gap']) for x in items])
proof={p.name:sha(p) for p in sorted(raw.glob('R?.json'))}
checks={'export':143,'chapters':113,'positions':747,'code':'passed','architecture':'incomplete','conditionalFiles':9,'profiles':3,'console':sum(x['errors'] for x in runs),'clips':sum(len(x['clips']) for x in runs),'checkpoints':len(events),'sessions':len(runs),'daily':daily,'trial':trial}
(here/'validation.json').write_text(json.dumps(dict(tickets=items,checks=checks,candidates=proof,systems=read(raw/'a/check.json'),resources=read(raw/'b/summary.json'),dungeons=read(raw/'b/dungeons/validation.json')['totals']),ensure_ascii=False,indent=2),encoding='utf8')
page="""<!doctype html><html lang="zh-CN"><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>Miniwow · 最终章前置核查</title>
<style>body{font:15px/1.65 system-ui;background:#edf2f6;color:#163345;margin:3vw}h1{font-size:26px}header{display:flex;gap:12px;flex-wrap:wrap;margin:18px 0}input,select,a{padding:9px 12px;border-radius:6px;border:1px solid #b8cbd5;color:inherit;background:white}section{overflow:auto;max-height:70vh}table{border-collapse:collapse;background:white;width:100%}td,th{text-align:left;padding:12px;vertical-align:top;border-bottom:1px solid #dfe7ee;min-width:115px;max-width:390px;overflow-wrap:anywhere}th{position:sticky;top:0;background:#194967;color:white}.done{color:#08775e;font-weight:700}.blocked{color:#9c461b;font-weight:700}</style>
<h1>Miniwow · 最终章前置核查</h1><p>2026-12-18　六单完成 · 三单受阻　|　主线停在第 113 章　|　联合轮次 3/3</p>
<header><select id="tab"></select><input id="q" placeholder="筛选工单、机制、证据"><span id="total"></span><a href="REVIEW.md">独立验收</a><a href="runs.json">原片与恢复索引</a><a href="HANDOFF.md">交接</a></header><section><table id="grid"></table></section>
<script>const data=DATASET;
const names={tickets:'九单总览',acceptance:'验收',mechanisms:'机制',consumers:'每日与试炼',resources:'资源','historical-issues':'历史问题','evidence-reuse':'复用',transactions:'业务收据'};
const fields={id:'编号',title:'工单',before:'原状态',status:'最终状态',category:'分类',work:'本次工作',reuse:'复用证据',test:'新增检查',gap:'限制',effect:'末章影响',requirement:'原要求',previous:'历史记录节选',source:'消费者',guide:'引导',navigation:'导航'};
for(let k in names)tab.add(new Option(names[k],k));
function draw(){grid.replaceChildren();let rows=data[tab.value],keys=Object.keys(rows[0]).filter(k=>k!='number'),count=0;let h=grid.insertRow();for(let k of keys){let t=document.createElement('th');t.textContent=fields[k]||k;h.append(t)}
for(let row of rows){if(['done','blocked'].includes(q.value.toLowerCase()) && row.status ? row.status!==q.value.toLowerCase() : !JSON.stringify(row).toLowerCase().includes(q.value.toLowerCase()))continue;let tr=grid.insertRow();for(let k of keys){let cell=tr.insertCell();cell.textContent=row[k];if(k=='status')cell.className=row[k]}count++}total.textContent=count+' / '+rows.length}
tab.onchange=draw;q.oninput=draw;draw()</script></html>"""
(here/'index.html').write_text(page.replace('DATASET',json.dumps(cases,ensure_ascii=False).replace('<','\\u003c')),encoding='utf8')
print(checks)
