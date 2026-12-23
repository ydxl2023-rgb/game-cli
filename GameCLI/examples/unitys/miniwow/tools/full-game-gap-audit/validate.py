from baseline import *
import csv,collections as C
csv.field_size_limit(16000000)
def data(f):return list(csv.DictReader((out/(f+'.csv')).open(encoding='utf-8-sig')))
def counts(rows,key):return dict(C.Counter(r[key] for r in rows))
def unique(rows,*keys):assert len(rows)==len(set(tuple(r[k] for k in keys) for r in rows)),keys
def load(n):return json.loads((out/n).read_text(encoding='utf8'))
S,F,T,A,J,D=map(data,['systems','features','chapters','assets','legacy-issues','proposed-tasks'])
for x,k in zip((S,F,A,J,D),('system','feature','','id','id')):
 if k:unique(x,k)
Y=data('future-425');assert T[329:]==Y and len(T)==754 and len(Y)==425
unique(T,'chapter','position')
source=data('source-coverage');unique(source,'type','key')
ids={x['system'] for x in S}
for x in F+D+A+S+source:
 assert set(x['system'].split('|'))<=ids|{'待归属'},x['system']
for x in S:assert int(x['features'])==sum(q['system']==x['system'] for q in F)
for x in F:
 assert x['source'] and (x['target'] or x['status'] in ['未实现','待核'])
 for path in filter(None,x['report'].split('|')):assert P(path).exists(),path
 for fields,root in [(('caller_candidates','source'),'research/code-study/managed/decompiled/HotUpdate'),(('target','cleanup'),'client/Assets/Scripts')]:
  for field in fields:
   for ref in filter(None,x[field].split('|')):
    p,i=ref.rsplit(':',1);assert int(i)<=len((P(root)/p).read_bytes().splitlines()),ref
for f,k,n in [('items','id',5100),('all-tasks','id',1397),('asset-unity','guid',7611),('asset-bundles','bundle',1427),('asset-components','url',1445),('chapter-guides','node',704),('chapter-battles','id',880)]:
 rows=data(f);unique(rows,k);assert len(rows)==n,(f,len(rows))
assert all(r['verified']=='1' for r in data('asset-bundles'))
graph={r['id']:r['depends_on'].split() for r in J}
for r in D:
 if r['id'] in graph:assert graph[r['id']]==r['depends'].split()
 graph[r['id']]=r['depends'].split()
seen=set()
def visit(id,path):
 assert id not in path and id in graph,(id,path)
 if id in seen:return
 for n in graph[id]:visit(n,path+[id])
 seen.add(id)
for n in graph:visit(n,[])
for k,h in load('review-check.json')['input_hashes'].items():assert sha(out/(k+'.csv'))==h
core=[x for x in S if x['scope'] not in ('候选','基建')]
feat=[x for x in F if x['scope'] not in ('候选','基建')]
assert counts(core,'status')=={'基础范围完整':8,'部分或待验':20,'未见实现':21}
assert counts(J,'status')=={'done':46,'blocked':11,'in_progress':6,'review':4,'planned':11}
result=dict(head=sh('git','rev-parse','HEAD'),systems=counts(core,'status'),scope=counts(S,'scope'),features=counts(feat,'status'),future=counts(Y,'primary'),tickets=counts(J,'status'),coverage=counts(source,'type'),unassigned=counts([r for r in source if r['system']=='待归属'],'type'),proposals=len(D),graph=len(seen),checks='unique / references / report paths / position subset / graph / independent hashes / asset counts / source line bounds')
assert result['head']==load('baseline.json')['head']
pr={r['system']:r['priority'] for r in S}
cond={}
for i,ks in enumerate(['AdventureEventTimes AreaExploreLevelTo CumulativeAdventureSelectArea UseCostItem','AssembleAreaQualityRandomBoss AssembleRandomBossTimes CumulativeExpeditionRefreshTimes','AssembleTargetFixBossTimes PassedBattleId','BuildingUpLevelTo GuildLevelTo','AssembleHeroUpStar HeroRecruitmentCount ReceiveFreeHero TotalHeroRecruitmentCount','CampaignCompleteStage','ClearDesignatedDungeonChapter SweepDungeon','CumulativeBuildEquipmentConditionTimes CumulativeTradeEquipmentConditionTimes EquipHeroTimes ForgeAnyEquipment HeroEquipmentLevel TradeEquipmentTimes','CumulativeItemPurchaseCount ItemPurchaseCount','CumulativePVPTimes PVPTimes','CumulativeStatueUpGrade HaveStatueNumber','ManorCheerOthersWinTimes ManorPlunderResourceTimes','ManorGatherResourceTimes ManorHasGatheredResource UpBlessTotalTimes','MysticRealmCompleteStage','ReceiveSevenDaySignReward','ReceiveTrialOfGrowthReward','TaxTime','FinishTalk']):
 for k in ks.split():cond[k]='S%02d'%[3,7,5,4,6,16,11,9,8,13,12,17,14,15,19,20,7,22][i]
def htmlrow(tab,r):
 sid=r.get('system','');t=r.get('status','');c=r.get('chapter','')
 if tab==0:v=[sid,r['name'],r['scope'],t,r['verify']]
 if tab==1:v=[r['feature'],r['name'],r['action'],t,r['blocker']]
 if tab==2:
  k=r['condition'];t=r['primary'];sid=cond.get(k,'S01|S02|S09')
  if k in ('UseCostItem','CumulativeBuildItemTimes','ReceiveBuildingGold'):sid='S01' if '炸鱼' in r['description'] else 'S02'
  if k=='OpenSystem':sid='S18' if '每日' in r['description'] else 'S21'
  v=[c+'-'+r['position'],r['task_id'],r['description'],t,r['prerequisite']]
 if tab==3:
  t=r['unit'];v=[sid,r['type'],t,'原需 '+r['demand']+' · 导入 '+r['imported']+' · 引用 '+r['bound'],r['example']]
 if tab==4:
  sid='|'.join(x['system'] for x in S if r['id'] in x['jobs']);v=[r['id'],r['title'],r['rounds'],t,r['finding']]
 if tab==5:t=r['decision'];v=[r['id'],r['priority'],r['first'],r['deliver'],r['accept']]
 return dict(s=sid,t=t,c=c,p=r.get('priority',pr.get(sid.split('|')[0],'')),v=v,d=r)
arr=[[htmlrow(i,r) for r in group] for i,group in enumerate([S,F,T,A,J,D])]
html=(out/'overview.tpl').read_text(encoding='utf8').replace('__DATA__',json.dumps(arr,ensure_ascii=False).replace('</','<\\/'))
(out/'index.html').write_text(html,encoding='utf8')
result['html']=list(map(len,arr))
for p in out.glob('*.md'):
 for link in re.findall(r'\]\(([^)]+)\)',p.read_text(encoding='utf8')):
  if not link.startswith(('http','#')):assert (out/link.split('#')[0]).exists(),(p,link)
for p in out.glob('*.csv'):
 with p.open(encoding='utf-8-sig') as o:
  rows=csv.reader(o);width=len(next(rows));assert all(len(r)==width for r in rows),p
result['hashes']={p.name:sha(p) for p in sorted(out.glob('*')) if p.is_file() and p.name!='validation.json'}
(out/'validation.json').write_text(json.dumps(result,ensure_ascii=False,indent=1),encoding='utf8')
print(result['html'],result['features'])
