"""Run from any directory with python -B history.py. Read-only queries, no archive of raw saves."""
from pathlib import Path
import os,json,csv,hashlib,re,subprocess,collections,concurrent.futures
O=Path(__file__).resolve().parent
os.chdir(O.parent.parent)
def read(f):return Path(f).read_text('utf-8-sig')
def j(f):return json.loads(read(f))
def sha(f):return hashlib.sha256(Path(f).read_bytes()).hexdigest()
def save(f,rows):
 with (O/f).open('w',encoding='utf-8-sig',newline='') as out:
  w=csv.DictWriter(out,fieldnames=list(rows[0]));w.writeheader();w.writerows(rows)
def db(*a):return json.loads(subprocess.check_output(['node','tools/development-tasks/tasks-db.mjs',*a]))
def get(x):return db('--get',x)
check=db('--check')
assert not any(check[k] for k in ('missing','changed','dangling'))
base={r['id']:r for r in db('--list')}
ready={r['id'] for r in db('--ready')}
with concurrent.futures.ThreadPoolExecutor(3) as pool:
 rows=sorted(pool.map(get,base),key=lambda x:x['id'])
assert len(rows)==len(base)==check['count']
for r in rows:
 assert all(r[k]==v for k,v in base[r['id']].items())
def digest(x):return hashlib.sha256(json.dumps(x,ensure_ascii=False,sort_keys=True).encode()).hexdigest()
def display(x):return x if isinstance(x,str) else json.dumps(x,ensure_ascii=False)
save('ticket-index.csv',[dict(id=r['id'],status=r['status'],definition=r['definition_sha256'],progress=digest(r['progress_notes']),evidence=digest(r['completion_evidence']),criteria='|'.join(r['definition'].keys()),summary=display(r['completion_evidence'])[:145].split('\n')[0]) for r in rows])

notes={}
for line in """1|login/README|前置|启动已有历史证据，需按当前发行入口重核基线
2|opening/FIVE-TASKS|前置|已有多项局部规则，整表及首登旧档边界待定
3|mainline-chapters-27-40/DELIVERY|已被覆盖一部分|正式表已有40章，核原单完整交付物后再并单
4|task-dialogue-guide-foundation/SAVE|076 R5|旧记无发奖已过时，已有60432和后续实收，异常事务覆盖未闭
5|task-dialogue-guide-foundation/SAVE|076 R5|已重启和检查点，损坏及跨键写入中断未全证
6|task-dialogue-guide-foundation/DELIVERY|076 R5|HUD已接，056 R5补终点，未覆盖原单所有状态
7|quality-01-14/20261216-home-guide-gm|部分重叠|气泡已有，按挂点允许等待者重叠，其他交互逐项核
8|task-dialogue-guide-foundation/GUIDE|076 R5|已接导航和指引，首章全跳转与失败分支待核
10|opening/AUCTION-RESULT|场景专项|烧毁模型与商人已有，原粒子及各阶段表现待证
11|opening/AUCTION-RESULT|60001|扣水、重启与模型有证，原飞行和喷水动态待核
12|opening/SECOND-RESCUE|60002|旅店医院连续扣水及重启有证，原气泡对话动态待核
13|opening/THIRD-RESCUE|60003|横梁与救人分步已测，旧缺60004已由014覆盖，烟尘与原动态待核
14|opening/FIVE-TASKS|60004|英雄125取得和重启有证，复核后续招募表现及旧本地值
16|opening/FIVE-TASKS|60101|修复扣款模型有证，按067最新建筑口径复核
30|development-tasks/CHAPTER-CAPABILITY-PLAN|规划|已有能力表，须对照新批次更新依赖与旧结论
34|mainline-chapters-01-10/ROUNDS|R3+质量专项|交易和穿戴已测，质量R5 Q13/Q20限定通过，跨店负向分支仍缺
36|first-recharge/ROUNDS|R2+质量专项|确认仅查看，价格提示和中断已测，全部动态未签，不要求支付
37|daily-tasks/ROUNDS|R3+质量专项|首箱实收，7类观察未接，60和90不可达
39|seven-day-sign/ROUNDS|R2+质量专项|首日已有，跨激活提前领取及全周期未闭
40|growth-trial/ROUNDS|R2+质量专项|锁定与公告恢复有证，阶段、奖励和安全区未全
42|arena-system/ROUNDS|R3+Focused+Insets|遮罩已修，运行切长屏榜单下方留白及专项静态检查遗留
46|mainline-chapters-15-26/DUNGEON|联合 R10|蓝紫及付费搜索有证，资源不足、取消、重复及媒体不全
51|equipment-system/DELIVERY|未启动|核63828激活后制造及同类材料，不预判重写
52|development-tasks/CHAPTER-CAPABILITY-PLAN|未启动|41至113章未正式配置
53|manor-plunder-cheer/DELIVERY|领地 R6|本地助威胜负已测，64224至64226独立计数及派发未验
54|mainline-chapters-11-14/ROUNDS|原R3+联合R3+质量R5|旧12项进度已推进至自然47/96，60980出发未受理，辅助96不替代
55|mainline-chapters-15-26/REPAIRS|R12|88项有收据，62202等已修，16个领取缺片隔离补核，078、自然经济及历史战斗动态仍阻断
56|mainline-chapters-27-40/R5|R5|145辅助及接续，首开和终点已修，63501文案、055依赖保留
57|task-dialogue-guide-foundation/DEFERRED|未启动|末章、完整主线自然可达和跨系统回归未验
71|development-tasks/HERO-RESOURCE-ROLLOUT-PLAN|未启动|已有候选与代表样本，逐英雄动画技能及绑定覆盖待核
73|development-tasks/RANDOM-DUNGEON-RESOURCE-ROLLOUT-PLAN|未启动|已有实战实例，地图怪物及同类型技能铺量另核
78|quality-01-14/R5-REPORT|联合R3+质量R5|保留054依赖及自然链阻断，Q06等待重叠规则已变，Q10、22、26待复核
76|task-dialogue-guide-foundation/DELIVERY|R5|用户拆分基础结案，非全部外部接入
77|equipment-system/STATUS|按用户确认|保留历史裁定，Q10实机图纸报价未证
49|manor-campaign/DELIVERY|分批|秘境另见manor-mystic-realm；战役按批准单人，非联机
50|manor-plunder-cheer/DELIVERY|R6|本地对手与助威，末章另验""".splitlines():
 i,p,a,b=line.split('|');notes[f'MW-{int(i):03}']=(f'tools/{p}.md',a,b)
out=[]; refs=[]
for r in rows:
 k=r['id'];d=r['definition'];ev=r['completion_evidence'] or []; paths=[]
 for entry in ev:
  v=entry if isinstance(entry,str) else entry.get('path','')
  v=v.replace('\\','/').split('examples/unitys/miniwow/')[-1]
  if not v.startswith(('research/','tools/','client/','config/','server/')) or '..' in Path(v).parts or len(v)>240:continue
  f=Path(v)
  if f.is_file():
   if f.suffix.lower() in ('.md','.csv','.txt'):paths.append(v)
   valid='存在'
   if isinstance(entry,dict) and entry.get('sha256') and f.suffix=='.md':valid='摘要一致' if sha(f)==entry['sha256'] else '与历史摘要不同，需按历史候选阅读'
  else:valid='目录' if f.is_dir() else '当前路径不可定位'
  refs.append(dict(id=k,path=v,result=valid))
 assert k in notes or r['status']=='done'
 p,a,b=notes.get(k,(next((v for v in paths if v.endswith('.md')),paths[0] if paths else 'tools/development-tasks/README.md'),'原记录','按原单验收范围结案，新增场景不外推'))
 assert Path(p).exists(),p
 out.append(dict(id=k,title=r['title'],status=r['status'],ready=k in ready,depends_on=' '.join(r['depends_on']),pending=' '.join(x for x in r['depends_on'] if base[x]['status']!='done'),rounds=a,finding=b,reference=p,acceptance=display(d['acceptance']),evidenceCount=len(ev)))
save('legacy-issues.csv',out);save('historical-links.csv',refs)
print(collections.Counter(r['status'] for r in out),collections.Counter(r['result'] for r in refs))
m=Path('tools/mainline-chapters-27-40')
lib=Path('client/Library/GameCLI')
c=j(m/'candidates/R5.json')['files']
def checkfile(f,h):return Path(f).is_file() and sha(f)==h
def csvlist(f):return list(csv.DictReader(read(f).splitlines()))
summary={'candidate_files':len(c),'candidate_drift':[v for v,h in c.items() if not checkfile(v,h)],'cli':dict(collections.Counter(str(checkfile(lib/r['relativePath'],r['sha256'])) for r in csvlist(m/'evidence/cli.csv'))),'new_claims':len({r['task'] for r in csvlist(m/'evidence/new.csv')}),'side':[]}
for r in csvlist(m/'evidence/R5.csv'):
 run=lib/'Continuous'/r['case']/r['run']
 if not run.exists():summary['side'].append({'id':r['task'],'error':'本机原件缺失'});continue
 v=run/'recordings-000001/clip-000001/window-video'
 rv=run/'restoration.json';s=j(rv)
 clicks=[a['result']['name'] for a in map(json.loads,read(run/'actions.jsonl').splitlines()) if a.get('result',{}).get('dispatched')]
 tr=list(map(json.loads,read(run/'transactions.jsonl').splitlines()))
 item=dict(id=r['task'],mp4=checkfile(v/'capture.mp4',r['mp4']),pts=checkfile(v/'video-timestamps.tsv',r['pts']),restore=checkfile(rv,r['restore']) and s['exactNamespace'] and s['exactTyped'] and not s['backupActive'] and not s['recordingPids'] and not s['errors'] and not any(s['editor'][x] for x in ('isPlaying','isPaused')),actions=clicks,receipts=[len(t['receipts']) for t in tr],same=tr[0]['receipts']==tr[-1]['receipts'])
 if r['task']=='63825':
  for f in ['005-initial-first','006-initial-again']:
   a=j(run/(f+'.json'));item[f]=[row['id'] for row in a['rows'] if row['claimed'] and not row['claim'] and not row['jump']]
 summary['side'].append(item)
(O/'history-check.json').write_text(json.dumps(summary,ensure_ascii=False,indent=2),'utf8')
print(summary)
