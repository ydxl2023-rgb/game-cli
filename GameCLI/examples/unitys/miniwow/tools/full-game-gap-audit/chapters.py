"""Read-only position analysis. Run with Python -B and openpyxl."""
import collections,csv,json,re,openpyxl
from pathlib import Path
O=Path(__file__).resolve().parent
P=O.parents[1]
D=P/'tools/development-tasks'
S=P/'client/Assets/Scripts/Systems'
def load(p):return json.loads(p.read_bytes())
def tab(k):return load(P/'research/config-study/tables'/f'{k}.json')
def cfg(k):return {int(i):v for i,v in load(P/'client/Assets/Data/Jsons/Excels'/f'{k}Config.bytes')['data'].items()}
def read(p,k):return {int(i[k]):i for i in csv.DictReader(p.open(encoding='utf-8-sig'))}
def write(name,rows):
 with (O/(name+'.csv')).open('w',newline='',encoding='utf-8-sig') as f:
  w=csv.DictWriter(f,fieldnames=list(rows[0]));w.writeheader();w.writerows(rows)
def join(v):return '|'.join(str(i) for i in v)
w=openpyxl.load_workbook(P/'config/propTask.xlsx',read_only=True)
def sheet(k):
 a=list(w[k].values)
 return {x[0]:dict(zip(a[1],x),row=n) for n,x in enumerate(a[3:],4) if x[0]}
x,y,z=map(sheet,['Task','TaskChapter','TaskGuide'])
w.close()
T,C,G,A,L,B,E,F,M,U,H,J,R=map(cfg,['Task','TaskChapter','TaskGuide','ExploreArea','ExploreLevel','BattleEntry','ExploreRandomEvent','FightRule','FightModel','TowerFloor','HomeSettlement','HomeBuildingLevel','TaskRewardDisplay'])
t={i['TaskID']:i for i in tab('tbtask')}
g={i['ID']:i for i in tab('tbguidetask')}
b={i['ID']:i for i in tab('tbbattle')}
items={i['Id']:i for i in tab('tbitem')}
conv={i['GroupID'] for i in tab('tbconversation')}
feat=collections.defaultdict(list)
for i in tab('tbfeatureunlock'):
 for q in i['UnlockNeedCondition']:
  if q['Type']['name']=='ChapterTask':feat[q['Value']].append(i['ID']['value'])
jobs=load(D/'tasks.json')['tasks']
cap=read(D/'chapter-task-capabilities.csv','task_id')
hist=['continuous-01-14/results/delivery-96.csv','mainline-chapters-15-26/matrix/MW055-summary10.csv','mainline-chapters-27-40/evidence/delivery.csv']
a1,a2,a3=[read(P/'tools'/p,k) for p,k in zip(hist,['任务','任务','task'])]
a2b=read(P/'tools/mainline-chapters-15-26/matrix/tasks.csv','任务')
sources=collections.defaultdict(list)
for p in sorted(S.rglob('*.cs')):
 for n,line in enumerate(p.read_text(encoding='utf-8-sig').splitlines(),1):
  for key in re.findall(r'ETaskConditionType\.(\w+)',line):
   sources[key].append(f'{p.relative_to(S).as_posix()}:{n}')
consumer=dict(AreaExploreLevelTo='ExploreEntity.UpgradeLevel→ExploreSystem.ReportProgress',PassedBattleId='BattleEntryEntity.Check→HomeVillageEntity.SettleFight→BattleSystem.ReportPassed',GuildLevelTo='HomeSettlement.RequiredBossID→VillageTaskObservations.ReportProgress',BuildingUpLevelTo='HomeBuildingLevel→VillageTaskObservations.ReportProgress',CumulativeAdventureSelectArea='ExploreEntity.RefreshAreaUnlocks→ExploreSystem.ReportProgress',ForgeAnyEquipment='BlacksmithEntity.Forge→ActivateForgeTasks(签发基线) / ReportEquipment→TaskEntity',ClearDesignatedDungeonChapter='HomeVillageEntity.TowerProgressFor',AssembleAreaQualityRandomBoss='ExploreEntity.ReadRandomEventConsumer→BattleSystem.ReportSearchProgress(地区历史胜次)',ManorCheerOthersWinTimes='HomeVillageEntity.ManorPlunder→RecordManorTask(帮助别人且胜)',ManorPlunderResourceTimes='HomeVillageEntity.ManorPlunder→RecordManorTask(抢夺获奖)',ManorGatherResourceTimes='RecordManorGather→RecordManorTask(结算点数)',HeroRecruitmentCount='RecruitEntity.RecordCallTaskProgress→taskCalls(按单)',PVPTimes='ArenaSave.activeCounts(胜负均计)→ArenaProgressFor')
def nodes(i,seen):
 if i<=0 or i in seen:return
 seen.append(i)
 for k,j in [('NextID','NextID'),('FNextID','FailureNextID')]:
  assert g[i][k]==z[i][j]==G[i][j]
  nodes(g[i][k],seen)
 assert z[i]['ActionExpression']==G[i]['ActionExpression']
 assert g[i]['NeedSave']==G[i]['NeedSave']==z[i]['NeedSave']
def clean(arr):return [dict(Id=i['Id'],Num=i['Num']) for i in arr]
def encode(arr):return ','.join('{%d,%d}'%(i['Id'],i['Num']) for i in arr)
rows=[];seen=set();bridge=1;using=set();battle=[];unique=set()
for ch in tab('tbchaptertask'):
 c=ch['ID'];ids=ch['TaskId']
 assert ids==C[c]['TaskIDs']==list(map(int,re.findall(r'\d+',y[c]['TaskIDs'])))
 assert C[c]['NextChapterID']==y[c]['NextChapterID']
 live=c==bridge
 if live:bridge=C[c]['NextChapterID']
 for pos,i in enumerate(ids,1):
  assert i not in seen;seen.add(i)
  r=t[i];e=x[i];u=T[i];v=cap[i];q=r['FinishConditionValues'];p=q.get('Param1',0);goal=r['FinishValue'];k=r['FinishConditionType']['name']
  assert (c,pos,k,goal,q,r['Reward'],r['JumpType'],r['TaskDescription'])==(int(v['chapter']),int(v['position']),v['condition'],int(v['target_value']),json.loads(v['parameters']),json.loads(v['reward']),int(v['guide_entry']),v['description'])
  diff=[]
  def check(key,res):
   if not res:diff.append(key)
  for j in ['NPCTalkID','FinishValue','GuideConversationID','GuideConversationDelayTime','TipsDelayTime']:check(j,r[j]==e[j]==u[j])
  check('描述',r['TaskDescription']==e['Description'])
  check('引导',r['JumpType']==e['GuideID']==u['GuideID'])
  check('条件',k==e['TaskConditionType'] and e['SourceConditionType']==u['SourceConditionType']==r['FinishConditionType']['value'] and e['TaskConditionShape']==q['$type'].split('.')[-1])
  for j in ['Param1','Param2','Param3']:check(j,q.get(j,0)==e[j]==u[j])
  for l,arr in [('ConditionItems',q.get('List',[])),('Rewards',r['Reward'])]:check(l,clean(arr)==u[l] and encode(arr)==(e[l] or ''))
  check('对话组',not r['NPCTalkID'] or r['NPCTalkID'] in conv)
  nd=[]
  for start in [r['JumpType'],e['GuideID'],r['GuideConversationID']]:nodes(start,nd)
  if c>40:using.update(nd)
  ops=[G[j]['ActionExpression'] for j in nd]
  auto=[a['Id'] for a in r['Reward'] if items[a['Id']]['AutoUse']]
  src=sources[k];prior='';need=[];extra=[];dep='';assets='';why='';tickets=[m['id'] for m in jobs if i in m.get('originalTaskIds',[])]
  if c<15:
   h=a1[i];prior='自然'+h['自然状态']+' / '+(h['自然奖励回执'] if h['自然状态']=='已领' else '辅助实领 '+h['辅助流程新增']);link=hist[0];who=h['消费者']
  elif c<27:
   h=a2[i];prior=h['实领来源']+' / '+h['第十轮末档'];link=hist[1];who=a2b[i]['口径与业务收据要求']
  elif c<41:
   h=a3[i];prior=h['receiptStatus']+' / '+h['case'];link=hist[2];who=h['consumer']
  else:
   who=consumer[k];prior='未派发，未验'; link='MW-052' if c<=113 else 'MW-057'
  state='已接章链' if live else '可沿用机制'
  if not live:
   if k=='PassedBattleId':
    ar=A[b[p]['AreaId']];seq=ar['BossIDs'];idx=seq.index(p)
    need=[j for j in seq[:idx+1] if j not in B or j not in F]
    dep=f"地区{ar['ID']} 前关{seq[idx-1] if idx else ar['RequiredBossIDs']}；需胜{b[p]['PassedNeedWinTeamNum']}路"
    assets=b[p]['Scene']+' / Boss '+join(b[p]['BossMonster'])
    check('索引',f'GuideFinger("Level/BossListPage/List/{idx}")' in ops)
    if need:state='固定战配置与资源'
   elif k=='GuildLevelTo':
    z0=H[goal];gate=z0['RequiredBossID'];dep=f"{gate} + {z0['CostItemID']}×{z0['Cost']}"
    if gate not in B:need=[gate];state='前置固定战'
   elif k=='AreaExploreLevelTo':
    ll={a['Level']:a for a in L.values() if a['AreaID']==p}
    check('探索目标',goal in ll and ll[goal-1]['AllowUpgrade'])
    cost=ll[goal-1]['CostItemID']
    drops=[j for j in A[p]['BossIDs'] if any(d['Id']==cost for d in b[j]['Reward'])]
    dep=f"{cost}×{ll[goal-1]['CostAmount']}；本图首通来源 "+join(drops)
    extra=[v0['BattleID'] for v0 in E.values() if v0['AreaID']==p and ll[goal]['QualityWeights'][v0['Quality']]>0 and not v0['ConsumerAvailable']]
    assert len(drops)==len(ll)-1 and all(v0['CostItemID']==cost and v0['CostAmount']==1 for v0 in ll.values())
    need=[j for j in drops[:goal-1] if j not in B]
    dep+=f'；升至本级需累计{goal-1}份，下一份对应{drops[goal-2]}'
    if need:state='探索材料前置'
    else:state='探索升级待核供给'
    assets='升级后可抽中尚不可打的随机事件（非升级硬门槛）'
   elif k=='CumulativeAdventureSelectArea':
    ar=A[p];need=[j for j in ar['RequiredBossIDs'] if j not in B]
    dep=f"地区{p}，第{ar['RequiredServerDay']}日，前置{ar['RequiredBossIDs']}"
    assets=ar['MapPath']+' / '+ar['DetailScene']
    check('地图路径',all((P/'client'/ar[j]).exists() for j in ('MapPath','DetailScene','IconPath')))
    if need:state='前置固定战'
   elif k=='BuildingUpLevelTo':
    check('建筑等级',any(j['BuildingID']==p and j['Level']==goal for j in J.values()))
    gates=[f"{j['Type']}={j['Value']}" for j in cfg('HomeBuildingCondition').values() if j['OwnerKind']==2 and j['OwnerID']//1000==p and j['OwnerID']%1000<=goal]
    dep=f'{p} 等级{goal}；累计前置类型与值 '+join(gates)+'；成本与等时需实跑'
   elif k=='ClearDesignatedDungeonChapter':
    check('塔层',p in U);dep=f'塔层{U[p]["Layer"]}；战力与钥匙'
   elif k=='ForgeAnyEquipment':
    dep='MW-051；按件扣料产出，排除开章前历史、出售和失败';state='打造基线待联验'
   elif k=='AssembleAreaQualityRandomBoss':
    extra=[j['BattleID'] for j in E.values() if j['AreaID']==p and not j['ConsumerAvailable']]
    dep='地区20；参数2=0；当前按历史胜利，原描述集结；核本地批准规则'
    state='随机战消费者';assets='搜索事件需启用并有实际战斗、场景与结算'
   elif k in ('PVPTimes','HeroRecruitmentCount','ManorCheerOthersWinTimes'):
    state='末章独立计数待联验';dep='MW-053；仅活跃期间入账，重启回报'
   else:dep='按任务ID记录活跃期间真实结算'
   if diff:state='字段差异待判'
  flags=[] if live else ['章界关闭','需联验']
  if extra:flags.append('随机战缺口')
  if i==64227:flags.append('结尾规则待定')
  if diff:flags.append('原表差异')
  if i==62202:flags.append('见MW055专项批准动态引导')
  if i==64221:flags.append('地区历史胜次与集结文案口径待核')
  if k=='BuildingUpLevelTo' and c>40:flags.append('依赖地图解锁')
  if k=='ReceiveFreeHero':src=['Task/VillageTaskObservations.cs:196' if i==60004 else 'Recruit/RecruitSystem.cs:922']
  if k=='CumulativeAdventureSelectArea':flags.append('直接选区与引导确认末键差异')
  if i==63501:flags.append('描述与地区参数冲突')
  rows.append(dict(chapter=c,position=pos,task_id=i,description=r['TaskDescription'],condition=k,parameters=v['parameters'],target_value=goal,guide_entry=r['JumpType'],local_guide=e['GuideID'],primary=state,flags=join(flags),consumer=who,prerequisite=dep,missing_battles_or_sources=join(need),random_unavailable=join(extra),assets=assets,source_lines=join(src),original='tbchaptertask.TaskId / tbtask.TaskID / TaskProxy.UpdateTask+TaskReceiveRequest',excel='propTask.xlsx Task!%d TaskChapter!%d'%(e['row'],y[c]['row']),field_diff=join(diff),dispatched='章链开放，个人领取另核' if live else '仅定义',next_chapter=C[c]['NextChapterID'],acceptance=prior,evidence=link,jobs=join(tickets),unlocks=join(feat[i]),talk=r['NPCTalkID'],completion_guide=r['GuideConversationID'],guide_nodes=join(nd),actions=join(ops),reward=encode(r['Reward']),auto_use=join(auto)))
future=rows[329:]
assert sum(i['自然状态']=='已领' for i in a1.values())==47 and sum(bool(i['辅助流程新增']) for i in a1.values())==49
assert len(rows)==754 and len(future)==425 and len(seen)==754 and all(i['chapter']>=41 for i in future)
for id0,sub in [('MW-052',future[:-7]),('MW-057',future[-7:])]:
 assert [i['task_id'] for i in sub]==next(i['originalTaskIds'] for i in jobs if i['id']==id0)
for k in set(i['condition'] for i in rows):
 for group in (rows,future):
  hits=[i for i in group if i['condition']==k]
  for i in hits:
   key='first_all' if group is rows else 'first_future'
   i[key]=f"{hits[0]['chapter']}-{hits[0]['position']}"
   i[key+'_count']=len(hits)
for i in rows:
 for f in ['first_all','first_all_count','first_future','first_future_count']:i.setdefault(f,'')
for d0 in rows:
 d0['condition_positions']=join(j['task_id'] for j in future if j['condition']==d0['condition'])
write('chapters',rows);write('future-425',future)
print(collections.Counter(i['primary'] for i in future),len(using))
print(collections.Counter(i['field_diff'] for i in rows),[i['task_id'] for i in future if i['field_diff']][:12])
print(collections.Counter(i['condition'] for i in rows if not i['source_lines']))
monsters={i['ID']:i for i in tab('tbmonster')}
groups={i['ID']:[j['Id'] for j in i['Monster']] for i in tab('tbmonstergroup')}
fg=cfg('FightSkill');play=cfg('FightPlay')
originalModels=set();missingUnits=set();missingSkills=set();missingPlays=set()
for area in range(6,21):
 fixed=[j for j in A[area]['BossIDs'] if j not in B]
 randoms=[j['BattleID'] for j in E.values() if j['AreaID']==area and not j['ConsumerAvailable']]
 for j in fixed+randoms:
  v=b[j]; units=sorted(set(v['BossMonster']+[m for group in v['NormalMonsterGroup']+v['EliteMonsterGroup'] for m in groups[group]]))
  ms=sorted({p for u0 in units for p in monsters[u0]['Model']});originalModels.update(ms)
  nov=[u0 for u0 in units if u0 not in M];missingUnits.update(nov)
  sk=sorted({p for u0 in units for p in monsters[u0]['Skill'] if p and p not in fg});missingSkills.update(sk)
  pl=sorted({monsters[u0]['AttackPlayId'] for u0 in units if monsters[u0]['AttackPlayId'] not in play});missingPlays.update(pl)
  room=F[j]['RoomPath'] if j in F else 'Assets/Data/Scenes/Battle/'+v['Scene']+'.prefab'
  zero=[u0 for u0 in units if u0 in M and M[u0]['DisplayHeight']<=0]
  battle.append(dict(area=area,id=j,room_path=room,room_exists=(P/'client'/room).is_file(),height_unmeasured=join(zero),kind='固定' if j in fixed else '随机',name=v['BattleName'],scene=v['Scene'],models=join(ms),fight_model_absent=join(nov),skill_absent=join(sk),attack_play_absent=join(pl),boss=join(v['BossMonster']),entry=j in B,rule=j in F,required_wins=v['PassedNeedWinTeamNum'],rewards=encode(v['Reward'])))
write('chapter-battles',battle)
print('战斗',len(battle),len(originalModels),len(missingUnits),len(missingSkills),len(missingPlays),len(set(j['scene'] for j in battle)))
keys=collections.defaultdict(list)
for path in sorted((P/'client/Assets/Data/Widgets').rglob('*.prefab')):
 for k in re.findall(rb'\btargetKey: ([!-~]+)',path.read_bytes()):
  keys[k.decode()].append(path.relative_to(P).as_posix())
dynam={'Level/BossListPage/List/':'Battle/UI/UIBattleStage.cs:43','Level/ExploreMapPage/BossLayer/':'Battle/UI/UIBattleEntry.cs:216','Forge/EquipmentDealPage/dealList/':'Blacksmith/UI/UIDealItem.cs:24','Forge/EquipmentShopPage/heroCom/heroList/':'Blacksmith/UI/UIBlacksmithHero.cs:26','PvPArena/PvPArenaPreparePage/heroList/':'Arena/UI/UIArena.cs:124','Manor/ManorLootPage/scrollCom/neighborCom/playerList/':'Manor/UI/UIManorRival.cs:93'}
guide=[]
for n in sorted(using):
 v=G[n];a=v['ActionExpression'];f=re.match(r'GuideFinger\("(.+)"\)',a)
 target=f.group(1) if f else ''
 proof=join(keys[target]) or next((v0 for pre,v0 in dynam.items() if target.startswith(pre)), '')
 if 'ExploreDifficultPage/BaseCom/ConfirmBtn' in target:proof='无同名目标；原UIExploreBigMapAreaCom.cs:139直接请求；末键差异'
 guide.append(dict(node=n,action=a,condition=v['ConditionExpression'],next=v['NextID'],fail=v['FailureNextID'],original_action=g[n]['Action'],original_params=join(g[n]['ActionParam']),key_source=proof if f else 'Task/TaskGuideRunner.cs',tasks=join(r['task_id'] for r in future if str(n) in r['guide_nodes'].split('|'))))
write('chapter-guides',guide)
print('定位待核',set(i['action'] for i in guide if not i['key_source']))
