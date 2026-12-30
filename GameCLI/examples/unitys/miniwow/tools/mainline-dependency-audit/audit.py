"""Run from any directory with Python 3.10+, node and read-only database access."""
from pathlib import Path
from collections import Counter,defaultdict
import csv,json,hashlib,subprocess,tempfile,re,os
if not __debug__: raise RuntimeError('assertions required')
base=Path(__file__).resolve().parent
os.chdir(base.parents[1])
out=base/'current'
out.mkdir(exist_ok=True)
csv.field_size_limit(50000000)
inputs={}
def read(p):
    b=Path(p).read_bytes()
    inputs[str(p)]=hashlib.sha256(b).hexdigest()
    return b.decode('utf-8-sig')
def tb(k):return json.loads(read('research/config-study/tables/tb'+k+'.json'))
def cfg(k):return {int(i):v for i,v in json.loads(read('client/Assets/Data/Jsons/Excels/'+k+'Config.bytes'))['data'].items()}
def rows(f):return list(csv.DictReader(read('tools/'+f+'.csv').splitlines(True)))
def save(f,data):
    with (out/(f+'.csv')).open('w',encoding='utf-8-sig',newline='') as stream:
        w=csv.DictWriter(stream,fieldnames=list(data[0]))
        w.writeheader();w.writerows(data)
def cat(it):return '|'.join(map(str,it))
with tempfile.TemporaryDirectory() as folder:
    p=Path(folder)/'db.json'
    subprocess.run(['node',str(base/'snapshot.mjs'),str(p)],check=True)
    db={x['id']:x for x in json.loads(p.read_text(encoding='utf8'))}
seed=json.loads(read('tools/development-tasks/tasks.json'))['tasks']
assert len(seed)==len(db) and {x['id'] for x in seed}==set(db)
for definition in seed:
    assert db[definition['id']]['definition']==definition,definition['id']
memo={}
def closure(i,path=()):
    if i in memo:return memo[i]
    assert i not in path,path
    memo[i]={i}.union(*(closure(j,path+(i,)) for j in db[i]['depends_on']))
    return memo[i]
def pending(ids):return cat(sorted(j for j in ids if db[j]['status']!='done'))
gate=closure('MW-057')
save('tickets',[dict(id=i,title=x['title'],status=x['status'],in057=i in gate,direct=cat(x['depends_on']),openDirect=pending(x['depends_on']),openRecursive=pending(closure(i)-{i}),definition=x['definition_sha256'],acceptance=cat(x['definition']['acceptance']),progress=x['progress_notes'],evidence=json.dumps(x['completion_evidence'],ensure_ascii=False)) for i,x in db.items()])
a='full-game-gap-audit/'
pre='mainline-preflight-mw053/'
hist={int(x['task_id']):x for f in ('chapter-001-040','chapter-041-114') for x in rows(pre+f)}
hist.update({int(x['task_id']):x for x in rows('mainline-chapters-41-113/tasks-418')})
obs={int(x['id']):x for x in rows('mainline-final-prerequisites/consumers')}
conditions={x['condition']:x for x in rows(pre+'capability-matrix')}
def clean(items):return [dict(Id=x['Id'],Num=x['Num']) for x in items]
source={x['TaskID']:x for x in tb('task')}
local=cfg('Task')
ch=cfg('TaskChapter')
main={}
for x in tb('chaptertask'):
    n=x['ID']
    assert x['TaskId']==ch[n]['TaskIDs'] and ch[n]['NextChapterID']==(n+1 if n<113 else 0)
    for j,i in enumerate(x['TaskId'],1):
        assert i not in main and int(hist[i]['chapter'])==n and int(hist[i]['position'])==j
        main[i]=(n,j)
daily=defaultdict(list)
for x in tb('dailytask'):
    r=cfg('DailyPool')[x['ID']]
    assert (x['TaskId'],x['ProgressTaskID'],x['UnlockNeedCondition'][0]['Value'])==(r['TaskIDs'],r['StageIDs'],r['CreateDay'])
    for i in x['TaskId']:daily[i].append(x['ID'])
trial={}
activity=next(x for x in tb('taskorientedactivity') if x['ID']==5)
for day,x in activity['TaskField'].items():
    g=cfg('GrowthTrialTask')[int(day)]
    assert x['List']==g['TaskIDs']==sum([cfg('GrowthTrialGroup')[k]['TaskIDs'] for k in g['GroupIDs']],[])
    for i in x['List']:trial[i]=day
assert set(obs)==set(daily)|set(trial) and (len(main),len(daily),len(trial))==(754,11,85)
side={x['TaskId']:x for x in tb('taskunlock')}
for x in side.values():
    v=cfg('TaskUnlock')[x['ID']]
    assert v['TaskID']==x['TaskId'] and v['TriggerRewards']==clean(x['TriggerReward']) and v['Conditions']==[dict(Type=c['Type']['value'],Value=c['Value']) for c in x['UnlockCondition']]
def cond(i):return source[i]['FinishConditionType']['name']
owners={}
for s,line in enumerate([
'','', 'AdventureEventTimes AreaExploreLevelTo CumulativeAdventureSelectArea CumulativeExpeditionRefreshTimes',
'BuildingUpLevelTo GuildLevelTo','AssembleTargetFixBossTimes EquipHeroTimes PassedBattleId',
'AssembleHeroUpStar ReceiveFreeHero TotalHeroRecruitmentCount HeroRecruitmentCount HeroBreakthrougCount',
'AssembleAreaQualityRandomBoss AssembleRandomBossTimes TaxTime','CumulativeItemPurchaseCount ItemPurchaseCount ShopTypeBuyCumulativeTimes',
'CumulativeBuildEquipmentConditionTimes CumulativeTradeEquipmentConditionTimes ForgeAnyEquipment HeroEquipmentLevel TradeEquipmentTimes EquipmentEnhancementCount','',
'ClearDesignatedDungeonChapter SweepDungeon ChallengeDungeonTimes','CumulativeStatueUpGrade HaveStatueNumber AllStatueLevelTo','CumulativePVPTimes PVPTimes',
'ManorGatherResourceTimes ManorHasGatheredResource UpBlessTotalTimes ManorReachLevel AnyWorkerReachLevel','MysticRealmCompleteStage MysticRealmSweepTimes','CampaignCompleteStage','ManorCheerOthersWinTimes ManorPlunderResourceTimes','','ReceiveSevenDaySignReward','ReceiveTrialOfGrowthReward','','FinishTalk','Login','','','RelicDrawTimes HaveRelicLevelNumber HaveRelicQualityNumber','PetDraw','BookDraw'],1):
    for k in line.split():owners[k]=f'S{s:02}'
def owner(i):
    if i in (60103,60104,60212):return 'S02'
    if i in (60109,60110):return 'S01'
    if i==80006:return 'S01|S02|S09'
    if i in (61201,61431,150001):return {61201:'S21',61431:'S18',150001:'S40'}[i]
    return owners[cond(i)]
systems={x['system']:x for x in rows(a+'systems')}
# Cross-system mechanisms. These edges mean dependency of at least one branch, never AND for every task.
deps={'01':'04 06 08 25','02':'04 06 08 25','03':'04 06 25','04':'25','05':'03 06 09 24','06':'25','07':'03 05 25','08':'04 25','09':'04 06 07 08 25','10':'07 25','11':'05 06 25','12':'11 06 25','13':'05 06 25','14':'25','15':'14 25','16':'14 05','17':'14 05','18':'25','19':'25 06','20':'25','21':'22','22':'23 25 90','23':'90','24':'04 06 25','25':'90','26':'22 25','27':'25','28':'25','40':'14'}
edges=defaultdict(set)
for k,v in deps.items():edges['S'+k].update('S'+j for j in v.split())
for group,ids in [('S18',daily),('S20',trial)]:
    for i in ids:edges[group].update(owner(i).split('|'))
def walk(seeds):
    seen=set(); todo=list(seeds)
    while todo:
        i=todo.pop()
        if i not in seen:
            seen.add(i);todo.extend(edges[i])
    return seen
direct={owner(i) for i in main}
base=walk(direct|{'S22','S10'})
assert 'S26' in base and 'S53' not in base
extra={'S09':'034 051 077','S06':'035 059 069 070 071','S03':'032 041 066','S04':'033 058 067','S12':'044 045','S22':'017 076 057','S14':'048 049 050','S17':'050 053'}
extra.update(S26='079', S27='084', S28='085', S40='086', S25='004 082 087')
def jobs(s):
    return ['MW-'+x for x in extra[s].split()] if s in extra else systems[s]['jobs'].split('|') if systems[s]['jobs'] else []
def state(js):return cat(j+' '+db[j]['status'] for j in sorted(set(js)))
def role(s):
    if s in direct:return '直接条件'
    if s=='S26':return '每日与试炼缺口'
    if s in base:return '基础支撑'
    if s in ('S27','S28','S40'):return '支线'
    if s=='S53':return '导航冲突'
    return '未证为必需'
save('systems',[dict(system=s,name=x['name'],role=role(s),primary=cat(i for i in main if owner(i)==s),nested=cat(i for i in obs if s in owner(i)),side=cat(i for i in side if s in owner(i)),depends=cat(sorted(edges[s])),recursive=cat(sorted(walk([s])-{s})),tickets=state(jobs(s)),contract=x['contract'],verify=x['verify'],history=x['history']) for s,x in systems.items()])
print(len(gate),pending(gate),len(base),len(direct),len(conditions))
def gateText(xs):return cat(c['Type']['name']+'='+str(c['Value']) for c in xs)
hf=cfg('HomeFeature')
gates=[]
for x in tb('featureunlock'):
    k=x['ID']['value'];v=x['UnlockNeedCondition']
    q=[z['Value'] for z in v if z['Type']['name']=='ChapterTask']
    if k in hf:assert hf[k]['RequiredTaskID'] in q
    gates.append(dict(id=k,name=x['ID']['name'],conditions=gateText(v),positions=cat(main.get(j,'无主线位') for j in q),homeFeature=hf.get(k,{}).get('RequiredTaskID','独立判断或未接'),entry=x['UnlockGuideID']))
save('unlocks',gates)
rawguide={x['ID']:x for x in tb('guidetask')}
guides=cfg('TaskGuide')
def trace(g,table,fail,stack=()):
    if g<=0:return set()
    if g in stack:
        broken.add((i,g,'cycle'));return set()
    if g not in table:
        broken.add((i,g,fail));return set()
    x=table[g]
    return {g}|trace(x['NextID'],table,fail,stack+(g,))|trace(x[fail],table,fail,stack+(g,))
broken=set();paths=[];tasks=[];rewards=defaultdict(list)
for i in [*main,*daily,*trial,*side]:
    x=source[i];l=local[i];v=x['FinishConditionValues'];s=owner(i)
    assert x['FinishValue']==l['FinishValue'] and x['FinishConditionType']['value']==l['SourceConditionType']
    assert all(v.get(k,0)==l[k] for k in ('Param1','Param2','Param3')) and clean(v.get('List',[]))==l['ConditionItems'],i
    assert clean(x['Reward'])==l['Rewards'] and all(x[k]==l[k] for k in ('NPCTalkID','GuideConversationID','QuestValue')),i
    assert (x['JumpType']==l['GuideID'] or (i,x['JumpType'],l['GuideID'])==(62202,1026001,1031001)),i
    if i in main:assert int(conditions[cond(i)]['local_type'])==l['TaskConditionType']
    for y in l['Rewards']:rewards[y['Id']].append((str(i),y['Num']))
    if i in side:
        for y in side[i]['TriggerReward']:rewards[y['Id']].append(('触发'+str(i),y['Num']))
    origin=trace(x['JumpType'],rawguide,'FNextID')|trace(x['GuideConversationID'],rawguide,'FNextID')
    actual=trace(l['GuideID'],guides,'FailureNextID')|trace(l['GuideConversationID'],guides,'FailureNextID')
    for g in sorted(origin|actual):
        z=rawguide[g];e=guides.get(g,{})
        if g in actual:assert (z['NextID'],z['FNextID'],z['NeedSave'])==(e['NextID'],e['FailureNextID'],e['NeedSave']),g
        paths.append(dict(task=i,node=g,original=g in origin,exported=g in actual,action=z['Action'],params=cat(z['ActionParam']),local=e.get('ActionExpression',''),success=z['NextID'],fail=z['FNextID']))
    h=hist.get(i,{})
    group='主线' if i in main else '每日' if i in daily else '试炼' if i in trial else '支线'
    entry=main.get(i,cat(daily.get(i,[])) or trial.get(i,'') or gateText(side.get(i,{}).get('UnlockCondition',[])))
    js=sum([jobs(k) for k in s.split('|')],[])
    if i in (64224,64225,64226): js.append('MW-053')
    elif 'MW-053' in js: js.remove('MW-053')
    n=main.get(i,[0])[0]
    batch=next((b for lim,b in [(10,54),(14,78),(26,55),(40,56),(113,52),(114,57)] if n<=lim),None)
    if i in side:js=['MW-081']+{150001:['MW-086'],150002:['MW-079'],150003:['MW-084'],150004:['MW-085'],150005:['MW-077'],150006:['MW-075']}.get(i,[])
    if i in obs and (9004003 in actual or i in (90050,90065,90081)):js.append('MW-080')
    if i in main:js.append(f'MW-{batch:03}')
    if i in obs:
        assert obs[i]['condition']==cond(i) and int(obs[i]['guide'])==l['GuideID'] and int(obs[i]['target'])==l['FinishValue']
    if i in obs:js.append('MW-037' if i in daily else 'MW-040')
    tasks.append(dict(group=group,entry=entry,id=i,description=x['TaskDescription'],condition=cond(i),params=json.dumps(v,ensure_ascii=False),target=x['FinishValue'],system=s,tickets=state(js),recursive=cat(sorted(walk(s.split('|')))),consumer=h.get('consumer') or obs.get(i,{}).get('source','仅配置'),basis=h.get('basis') or conditions.get(cond(i),{}).get('basis',''),restore=h.get('restore') or h.get('receipt',''),guide=l['GuideID'],nodes=cat(sorted(actual)),talk=l['NPCTalkID'],completion=l['GuideConversationID'],reward=cat(str(y['Id'])+'×'+str(y['Num']) for y in l['Rewards']),evidence=h.get('evidence') or ('mainline-final-prerequisites/consumers.csv' if i in obs else 'tbtaskunlock'),risk='未派发' if n==114 else '缺藏品' if s=='S26' else '导航冲突' if 9004003 in actual else '支线另核' if i in side else '批准改绑' if i==62202 else h.get('risks','')))
save('tasks',tasks);save('guides',paths)
assert len(set(x['id'] for x in tasks))==856
save('task-boundary',[dict(id=i,condition=cond(i),task=x['TaskDescription'],category='主线' if i in main else '每日' if i in daily else '试炼5' if i in trial else '支线' if i in side else '其他活动或未见上述入口',activities=cat(y['ID'] for y in tbActivities if any(i in d['List'] for d in y['TaskField'].values()))) for tbActivities in [tb('taskorientedactivity')] for i,x in source.items()])
deferred=rows('task-dialogue-guide-foundation/matrix/deferred-targets')
for x in deferred:
    i=int(x['task'])
    x['current']='批准改绑1031001' if i==62202 else '原调用直接转场' if 'ExploreDifficultPage' in x['path'] else '末章未派发' if main[i][0]==114 else '按业务证据核动态'
    x['system']=owner(i);x['evidence']=hist[i]['evidence']
save('deferred',deferred)
for x in json.loads(read('tools/mainline-chapters-01-10/illustrations/assets.json')):
    assert hashlib.sha256(Path('client',x['destination']).read_bytes()).hexdigest()==x['sha256']
print(len(paths),len(set(x['node'] for x in paths)),len(deferred),len(set(x['path'] for x in deferred)),len(set(x['node'] for x in deferred)))
print(len(broken),sorted(broken)[:10])

assert broken=={(150005,1028008,k) for k in ('FNextID','FailureNextID')}
progress={x['ID']:x for x in tb('progresstask')}
stages=[]
assert activity['ProgressBarField']==cfg('GrowthTrialSetting')[5]['ProgressIDs']
for k,v in {**cfg('DailyStage'),**cfg('GrowthTrialProgress')}.items():
    p=progress[k]
    assert clean(p['Reward'])==v['Rewards'] and p['ProgressValue']==v.get('Threshold',v.get('ProgressValue'))
    assert p['ProgressItemID']==v.get('ItemID',v.get('ProgressItemID'))
    if k>=301:assert clean(p['HightReward'])==v['HightRewards'] and p['HightCondition']['Value']==v['HightConditionValue']
    for j in v['Rewards']:rewards[j['Id']].append(('阶段'+str(k),j['Num']))
    stages.append(dict(id=k,score=p['ProgressItemID'],threshold=p['ProgressValue'],reward=str(v['Rewards']),premium=v.get('HightConditionValue',''),extra=v.get('HightRewards','')))
save('stages',stages)
for ids,score,expected in [(daily,20005,100),(trial,83001,140)]:
    assert sum(y['Num'] for i in ids if owner(i)!='S26' for y in local[i]['Rewards'] if y['Id']==score)==expected
for k,x in cfg('SevenDaySignDay').items():rewards[x['ItemID']].append(('签到'+str(k),x['ItemNum']))
items={int(x['id']):x for x in rows(a+'items')}
originals={x['Id']:x for x in tb('item')}
auto=cfg('TaskSetting')[1]['AutoUseItemIDs']
display=cfg('TaskRewardDisplay')
sources=defaultdict(set);uses=defaultdict(set);links=defaultdict(set)
# Output and input fields per business record. A reference alone does not prove payout.
fields={
'ArenaSetting':('VictoryItemIDs DefeatItemIDs','TicketItemID RefreshItemID CostItemID'),
'ArenaHistoryReward':('ItemIDs',''),'ArenaRankReward':('ItemIDs',''),'ArenaShop':('ItemID','PriceItemID'),
'BlacksmithCost':('','ItemID'),'BlacksmithEnhance':('ReturnItems','NeedItems'),'BlacksmithRecipe':('ReturnItems',''),'BlacksmithSetting':('','RepairCurrencyID'),
'DailyStage':('','ItemID'),'ExploreArea':('RewardItemIDs',''),'ExploreDispatchEvent':('RewardItemID',''),
'ExploreHornSetting':('ItemID','CostItemID'),'ExploreLevel':('RewardItemIDs','CostItemID'),
'ExploreRandomEvent':('RewardItemIDs MaterialItemIDs','CostItemID'),'ExploreSearch':('','TicketID'),
'FightRule':('RewardItemID ExtraRewardItemID RewardItemIDs',''),'GrowthTrialProgress':('','ProgressItemID'),
'HeroLevel':('','CostID'),'HomeBuildingCost':('','ItemID'),'HomeBuildingGoods':('ProductID','MaterialID'),
'HomeOpening':('WaterItemID',''),'HomeSettlement':('','CostItemID'),'IdleProduction':('ItemID',''),
'ManorAura':('','NeedItemIDs'),'ManorCampaign':('RewardItemIDs',''),
'ManorGlobal':('','RefreshItem WokerExpItem BuyItemIDs FatigueItemID'),'ManorLevel':('','NeedItemIDs NeedItem2ID'),
'ManorResource':('DropItemIDs',''),'ManorWorker':('RewardItemID',''),'ManorWorkerQuality':('','BreakItemID'),
'MysticRealmGlobal':('','ApItemId TicketId'),'MysticRealmResource':('ItemIds EmptyItemId',''),
'RecruitCallSetting':('','CostItemID'),'RecruitStep':('','CostItemID'),'ShopGoods':('ItemID','CurrencyID CurrencyIDs'),
'ShopSetting':('','RefreshItemID'),'StatuePart':('','CostItemID'),'Totem':('DisassemblyItemID','PromotionItemID'),
'TowerFloor':('FirstItemIDs DropItemIDs',''),'TowerSetting':('','KeyItemID CostItemID'),'VillageSetting':('','MaterialID')}
refs=[];assets=defaultdict(set)
for file in sorted(Path('client/Assets/Data/Jsons/Excels').glob('*Config.bytes')):
    name=file.name[:-12]
    for key,v in cfg(name).items():
        if not isinstance(v,dict):
            assert name=="Language";continue
        for f,value in v.items():
            if f.endswith('TaskID') and isinstance(value,int) and value>0:
                refs.append(dict(table=name,id=key,field=f,task=value,position=main.get(value,'非主线')))
            for val in value if isinstance(value,list) else [value]:
                if isinstance(val,str) and val.startswith('Assets/') and '.' in val.split('/')[-1]:
                    assets[val].add(name+'#'+str(key))
        if name not in fields:continue
        sets=[]
        for group,index in zip(fields[name],(sources,uses)):
            vals=set()
            for field in group.split():
                value=v[field]
                for item in value if isinstance(value,list) else [value]:
                    if isinstance(item,int) and item>0:
                        index[item].add(name+'.'+field);vals.add(item)
            sets.append(vals)
        for item in sets[0]:links[item].update(sets[1])
save('gates',refs)
files=[dict(path=k,exists=Path('client',k).is_file(),count=len(v),examples=cat(sorted(v)[:4])) for k,v in assets.items()]
save('assets',files)
print('files',len(files),sum(not x['exists'] for x in files),'refs',len(refs),sum(x['position']=='非主线' for x in refs))
def upstream(i):
    seen=set();todo=[i]
    while todo:
        k=todo.pop()
        if k not in seen:seen.add(k);todo.extend(links[k])
    return cat(sorted(seen-{i}))
inventory=[]
for k in sorted(set(uses)|set(sources)|set(rewards)):
    v=items.get(k,{})
    ids=rewards.get(k,[])
    mainSum=sum(n for i,n in ids if i.isdigit() and int(i) in main)
    if mainSum:
        assert originals[k]['AutoUse']==(k in auto) and k in display,k
    inventory.append(dict(id=k,name=v.get('name',''),mainSum=mainSum,grants=cat(i+'×'+str(n) for i,n in ids),auto=k in auto,effect=v.get('effect',''),display=k in display,outputs=cat(sorted(sources[k])),inputs=cat(sorted(uses[k])),indirectInputs=upstream(k),sourceTables=cat(sorted({s.split('#')[0] for s in v.get('source','').split('|')})),jump=v.get('jump','')))
save('items',inventory)
print('items',len(inventory),'unmatched',[(x['id'],x['name']) for x in inventory if x['mainSum'] and not x['inputs']])
print('cost-only',[(x['id'],x['name']) for x in inventory if not x['grants'] and not x['outputs']][:30])

packs=tb('explorationpack');relics={x['ID']:x for x in tb('relic')}
levels={x['ID']:x for x in tb('reliclevelup')}
pool=[]
for p in packs:
    for q in p['RelicProb']:
        for drop in q['Relics']:
            k=drop['DropID'];v=relics[k]
            assert v['Quality']==q['Quality']
            lv=[levels[k*1000+j] for j in range(1,6)]
            assert all(y['Id']==190003 for x in lv for y in x['LevelUpConsumption'])
            pool.append(dict(pool=p['Id'],gate=gateText([p['UnlockCondition']]) if p['UnlockCondition'] else '',cost=p['CostID'],amount=p['CostNum'],id=k,name=v['RelicName'],quality=q['Quality']['value'],full=q['FullRate'],fragment=q['FragRate'],weight=drop['Num'],synthesis=clean([v['FragNum']]),levelGates=gateText(x['RelicLevelUpCondition'] for x in lv),levelCosts=cat(sum(y['Num'] for y in x['LevelUpConsumption']) for x in lv)))
assert {x['id'] for x in pool}==set(relics)
save('relic',pool)
areas=cfg('ExploreArea');battle=cfg('BattleEntry');rules=cfg('FightRule');events=cfg('ExploreRandomEvent')
tower=cfg('TowerFloor');bl=cfg('HomeBuildingLevel');el=cfg('ExploreLevel')
areaRows=[]
for k,x in areas.items():
    bosses=x['BossIDs']
    assert all(i in rules and battle[i]['AreaID']==k for i in bosses)
    assert all(i in battle and battle[i]['AreaID']<k for i in x['RequiredBossIDs'])
    unit=[v for v in events.values() if v['AreaID']==k and v['ConsumerAvailable']]
    areaRows.append(dict(area=k,previous=cat(x['RequiredBossIDs']),day=x['RequiredServerDay'],need=x['NeedServerOpenDay'],fixed=cat(bosses),events=cat(y['BattleID'] for y in unit),qualities=cat(sorted({y['Quality'] for y in unit})),levels=cat(y['ID'] for y in el.values() if y['AreaID']==k)))
save('areas',areaRows)

bc=cfg('HomeBuildingCondition')
save('building',list(bc.values()))
facts=[]
for i in [*main,*obs,10010,90513]:
    c=cond(i);x=local[i];p=x['Param1'];q=x['Param2'];t=x['FinishValue'];ids=[]
    if c in ('PassedBattleId','AssembleTargetFixBossTimes'):
        k=battle[p]['AreaID'];ids=areas[k]['BossIDs'][:areas[k]['BossIDs'].index(p)+1]
    elif c=='AssembleAreaQualityRandomBoss':
        ids=[y['BattleID'] for y in events.values() if y['AreaID']==p and (not q or y['Quality']==q) and y['ConsumerAvailable']]
    elif c=='AreaExploreLevelTo':ids=[y['ID'] for y in el.values() if y['AreaID']==p and y['Level']==t]
    elif c=='BuildingUpLevelTo':ids=[y['ID'] for y in bl.values() if y['BuildingID']==p and y['Level']==t]
    elif c=='ClearDesignatedDungeonChapter':
        while p:
            assert p not in ids
            ids.append(p);p=tower[p]['PreviousID']
    elif c=='CampaignCompleteStage':ids=[cfg('ManorCampaign')[p]['ID']]
    elif c=='MysticRealmCompleteStage':ids=[cfg('MysticRealmMain')[p]['ID']]
    elif c=='CumulativeAdventureSelectArea':ids=[areas[p]['ID']]
    else:continue
    facts.append(dict(id=i,condition=c,first=x['Param1'],second=q,target=t,resolved=cat(ids)))
save('mechanisms',facts)
print('missing facts',[x['id'] for x in facts if not x['resolved']][:30])
hero=cfg('HeroResource')
assert len(hero)==57 and all(x['WorldReady'] and x['BattleReady'] for x in hero.values())
assert all(x['RecipeID'] in cfgRecipes for cfgRecipes in [cfg('BlacksmithRecipe')] for x in cfg('BlacksmithCost').values())
print('main guides',len({x['node'] for x in paths if x['task'] in main and x['original']}))
print('side guides',len({x['node'] for x in paths if x['task'] in side}))
print('pools',Counter((x['pool'],x['levelCosts']) for x in pool))
print('tasks',len(source),'levels',len(facts),'fixed',sum(len(x['BossIDs']) for x in areas.values()))
print('boundaries',[(j,x['status']) for j,x in db.items() if j not in gate])
assert not any(not x['resolved'] for x in facts)
assert {int(x['node']) for x in rows(pre+'consumers')}=={x['node'] for x in paths if x['task'] in main and main[x['task']][0]>=41 and x['exported']}
for i in (90513,10010):
    assert local[i]['Param1']==source[i]['FinishConditionValues']['Param1']
assert local[10010]['Param1']==60002 and local[90513]['Param1']==103030
old=rows(a+'features')
notes={
'S09-07':'推荐制造已见 BlacksmithEntity.Operations.Recommend 与 equipment-system/DELIVERY.md，64227 实点待验',
'S13-06':'arena-system/ROUNDS.md 有回放证据，回放不得增加参战',
'S22-07':'六条配置，未见本地通用派发和触发奖事务','S22-08':'订单未证为章节条件','S22-09':'预告非派发条件',
'S18-02':'80010 无生产者，80007 导航冲突','S20-01':'九个目标缺状态，四个领地等级导航冲突',
'S26-01':'每日必需，两个池，先核免费与扣卷、结果幂等','S26-02':'碎片转实体，品质与等级必须由持有状态投影',
'S26-04':'试炼必需，核地图门槛和共鸣石实扣','S21-02':'查看无需付费领取',
'S14-06':'药水补给另核，区分自然恢复','S12-03':'升品70044与强化70043分开，未见前者稳定来源',
'S22-03':'见 guides.csv、deferred.csv，动态按版本复用，末章未实点'}
for x in old:
    s=x['system'];f=x['feature']
    x['role']=role(s);x['currentJobs']=state(jobs(s))
    x['audit']=notes.get(f,'独立扩展，未证为目标必需' if s not in base or f in ['S26-03','S26-05','S26-06','S16-04','S16-06','S23-02','S25-02','S25-03','S25-04','S25-05'] else '旧盘点待核，未找到独立主线条件' if not x['local'] else '回查系统工单验收边界，旧结论不作新签收')
    x['historicalStatus']=x.pop('status')
save('features',[{k:x[k] for k in 'feature name action role audit currentJobs historicalStatus method source local target report acceptance'.split()} for x in old])
external='OpenSystem ReceiveSevenDaySignReward ReceiveTrialOfGrowthReward CumulativePVPTimes PVPTimes ClearDesignatedDungeonChapter SweepDungeon HaveStatueNumber CumulativeStatueUpGrade ManorHasGatheredResource ManorGatherResourceTimes MysticRealmCompleteStage CampaignCompleteStage UpBlessTotalTimes ManorPlunderResourceTimes ManorCheerOthersWinTimes'.split()
ext=[x for x in tasks if x['id'] in main and x['condition'] in external]
assert len(ext)==64
save('external',ext)
save('conditions',[dict(x,positions=cat(i for i in main if cond(i)==k),systems=cat(sorted({owner(i) for i in main if cond(i)==k})),deferred=k in external) for k,x in conditions.items()])
late={x['id'] for x in tasks if x['id'] in main and main[x['id']][0]==114}
assert late==set(range(64221,64228))
print('features',len(old),sum(x['system'] in base for x in old))
print('status',Counter(x['status'] for x in db.values()))
for name in ['mainline-final-prerequisites/DELIVERY','mainline-history-closure/DELIVERY','mainline-chapters-41-113/DELIVERY','chapter-one-closeout/DELIVERY','task-dialogue-guide-foundation/DEFERRED','mainline-preflight-mw053/REVIEW']:
    read('tools/'+name+'.md')
for f in ['Zombie/RelicProxy','Zombie/UIRelicDrawCom','Zombie/UIMainTabsCom','Zombie/ManorGameMode','Zombie/BuildingGameMode']:
    read('research/code-study/managed/decompiled/HotUpdate/'+f+'.cs')
for f in ['Battle/BattleSystem.Search','Battle/BattleSystem','Blacksmith/BlacksmithEntity','DailyTask/DailyTaskSystem','DailyTask/UI/UIDailyTask','Explore/ExploreEntity.Area','Hero/HeroProgress','Shop/ShopEntity','Home/HomeVillageEntity.Manor']:
    read('client/Assets/Scripts/Systems/'+f+'.cs')
(out/'validation.json').write_text(json.dumps(dict(head=subprocess.check_output(['git','rev-parse','HEAD'],text=True).strip(),files=inputs,results={x.name:hashlib.sha256(x.read_bytes()).hexdigest() for x in sorted(out.glob('*.csv'))},missingAssets=[x['path'] for x in files if not x['exists']],broken=sorted(broken),openTickets=pending(gate),main=len(main),nested=len(obs),side=len(side),features=len(old),systems=len(base)),ensure_ascii=False,indent=2),encoding='utf8')
