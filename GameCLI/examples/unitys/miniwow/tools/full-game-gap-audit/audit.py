from baseline import *
import csv, collections as C,openpyxl
def read(f):return list(csv.DictReader((out/(f+'.csv')).open(encoding='utf-8-sig')))
def write(f,rows):
 with (out/(f+'.csv')).open('w',newline='',encoding='utf-8-sig') as s:
  w=csv.DictWriter(s,fieldnames=rows[0]);w.writeheader();w.writerows(rows)
def join(v):return '|'.join(dict.fromkeys(str(i) for i in v if i))
def contents(p):return p.read_text(encoding='utf-8-sig',errors='replace')
H=P('research/code-study/managed/decompiled/HotUpdate');S=P('client/Assets/Scripts')
src={p.relative_to(H).as_posix():contents(p) for p in sorted(H.rglob('*.cs'))}
loc={p.relative_to(S).as_posix():contents(p) for p in sorted(S.rglob('*.cs'))}
orig={k:v for k,v in src.items() if not k.startswith(('Zombie.Table','zfoocs'))}
prod={k:v for k,v in loc.items() if not k.startswith('Config/')}
def index(files):
 ix=C.defaultdict(list)
 for p,s in files.items():
  for i,l in enumerate(s.splitlines(),1):
   for token in set(re.findall(r'\b[A-Za-z_]\w{2,}',l)):ix[token.lower()].append((p,i,l.strip()))
 return ix
a=index(orig);b=index(prod)
def pos(q):return q[0]+':'+str(q[1])
def hits(ix,key):return ix[key.lower().split('.')[-1]]
def spot(ix,key,dirs=None):
 rows=[q for q in hits(ix,key) if key in q[2] and not q[2].startswith('//')]
 rows.sort(key=lambda q:(not any('/'+d+'/' in q[0] for d in dirs or []),not re.search(r'(?:public|private|internal|protected).*?\b'+re.escape(key)+r'\s*\(',q[2]),'Gm' in q[0]))
 return join(pos(q) for q in rows[:4])
tabs={p.stem[2:]:json.loads(contents(p)) for p in sorted(P('research/config-study/tables').glob('*.json'))}
jobs={r['id']:r for r in read('legacy-issues')}
# 插入数据归类之前，各结论需命中明确分支
evidence_dirs='inn-system hospital-system explore-system building-system battle-system hero-system random-dungeon-system shop-market-system equipment-system idle-production tower-system statue-system arena-system manor-resource-system manor-mystic-realm manor-campaign manor-plunder-cheer daily-tasks seven-day-sign growth-trial first-recharge task-dialogue-guide-foundation opening building-system'.split()
# 按交付说明、事务与独立记录取交集，未覆盖项留待查
accepted={'01':'1234','02':'1234','03':'1234','04':'123','05':'12','06':'234','07':'456','08':'123','09':'23456','10':'12','11':'1234','12':'1234','14':'123458','15':'1234567','16':'3','23':'3','24':'12'}
def record(num,j):
 if int(num)>len(evidence_dirs) or str(j) not in accepted.get(num,''):return ''
 folder=P('tools')/evidence_dirs[int(num)-1]
 reports=[folder/(k+'.md') for k in ['DELIVERY','STATUS','ROUNDS','README','ACCEPTANCE','REVIEW','MECHANISMS']]
 return join(str(p.as_posix()) for p in reports if p.exists() and len(contents(p))>200)
def chain(num,j,local):
 if not local:return ''
 first=local.split('|')[0].split(':')[0]
 refs=[x for x in local.split('|') if x.startswith(first+':') or '/Home/HomeVillageEntity' in x]
 return join(refs)
def lifecycle(num,dirs):
 primary={'06':'Recruit','23':'Login','24':'Graveyard','07':'Tax','22':'Task'}.get(num,dirs.split(',')[0])
 return join(p+':'+str(i) for p,i,l in hits(b,'OnDetive') if p=='Systems/'+primary+'/'+primary+'System.cs')
def proof(num,local):
 if not local or num=='23':return ''
 return 'Home/HomeVillageEntity.cs:441-515,1700-1717 共享恢复与落盘，非逐分支回执'
def viewinfo(pk):
 return join(p for p in pk.split(',') if p in ui_pk)
ui_pk={r['package'] for r in read('asset-components')}


sy=[];fs=[];mapping=C.defaultdict(list);oprefs=C.defaultdict(list);branches=[]
def tag(key,i):mapping[key.lower()].append(i)
def owners(key):return join(mapping[key.lower()])
for line in contents(out/'catalog.txt').splitlines():
 if not line.strip():continue
 num,name,kind,priority,tasks,tables,dirs,packages,gate,*ops=line.split()
 sid='S'+num;ids=['MW-'+k for k in tasks.split(',') if k!='-']
 for col,values in zip(('t','d','u'),(tables,dirs,packages)):
  for val in values.split(','):
   if val!='-':tag(col+val,sid)
 info=dict(system=sid,name=name,scope=kind,priority='P'+priority)
 ss=[]
 for j,op in enumerate(ops,1):
  m,title,dest=op.split('/')
  if ':' in m:cl,m=m.split(':')
  file='Zombie/'+cl+('Proxy' if 'Zombie/'+cl+'Proxy.cs' in orig else '')+'.cs'
  tag('c'+P(file).stem,sid)
  decl=[q for q in hits(a,m) if q[0]==file and re.search(r'(public|private|internal|protected).*\b'+m+r'\s*\(',q[2])]
  if not decl:print('NO REF',file,m);continue
  q=decl[0];used=[r for r in hits(a,m) if r[0]!=file and re.search(r'\b'+m+r'\s*\(',r[2])]
  used.sort(key=lambda r:(cl.lower() not in r[2].lower(),'UI' not in r[0]))
  body=orig[file].splitlines()[q[1]-1:]
  end=next((n for n,x in enumerate(body[1:],1) if x=='\t}'),min(50,len(body)))
  snippet='\n'.join(body[:end+1])
  flags=dest[0];sym=dest.lstrip('~=!')
  local=spot(b,sym,dirs.split(',')) if flags not in '?-' else ''
  if not local and flags not in '?-':print('NO PRODUCT',sym)
  status={'?':'待核','-':'未实现','~':'部分实现','=':'本地差异','!':'范围外'}.get(flags,'已实现')
  local=chain(num,j,local)
  recordref=record(num,j)
  test='未验' if not local else '历史系统级通过' if status=='已实现' and recordref and local and decl and (used or num=='23') else '待分支联验'
  if status=='已实现' and test=='历史系统级通过':status='完整实现'
  gap={'完整实现':'既有基础范围，版本回归另核','已实现':'缺分支验收','部分实现':'缺联验或覆盖不全','本地差异':'按本地口径复核','范围外':'保留离线边界','未实现':'基础机制缺失' if kind=='本地' else '需'+kind+'决定','待核':'核实际入口和条件'}[status]
  if sid=='S18':gap='7类目标未接，60/90档不可达'
  if sid=='S05' and flags=='~':gap='后段固定关卡与资源待补'
  if sid=='S06' and flags=='~':gap='角色资源和技能覆盖未齐'
  if sid=='S07' and flags=='~':gap='随机地图与掉落来源未齐'
  if sid=='S21' and flags=='=':gap='测试版领取，发行版未接支付'
  if sid=='S22' and local:gap='派发止40章，后续待配置联验'
  if sid=='S17' and m=='RequestHelpDetailData':gap='末章激活前后胜场待联验'
  if local and not recordref:recordref=join(jobs[k]['reference'] for k in ids if k in jobs)
  if sid=='S08':gap='GC-EXCEPTION限定签收'
  if sid=='S11':gap='R2基础通过，末层实机未证'
  if sid=='S27':gap='Hero/UI/UIHero.cs:442与Battle/UI/UIBattleDeployment.cs:198为占位反馈'
  if sid=='S34':gap='Home/HomeEntity.cs:52 仅枚举'
  if sid=='S32' and local:gap='仅秘境同类佣兵，图鉴和羁绊未闭环'
  fid=sid+'-'+str(j).zfill(2)
  refs=join(re.findall(r'\b(?:[A-Z]\w*(?:Request|Response|Notice)|Tb[A-Z]\w*)\b',snippet))
  for r in refs.split('|'):
   if r:tag('p'+r,sid)
  oprefs[file].append((q[1],end+q[1],fid))
  ss.append(dict(**info,feature=fid,action=title,entry=gate+' → '+title,reach='候选' if kind=='候选' or flags=='?' else '条件入口' if used else '回调或间接入口待核',status=status,blocker=gap,player=('可走本地流程，见限制' if local and flags!='!' else '不能承诺该分支可用'),method=P(file).stem+'.'+m,source=pos(q),caller_candidates=join(pos(q) for q in used[:4]),requests=refs,tables=tables,local=sym if local else '',target=local,cleanup=lifecycle(num,dirs),save=proof(num,local),report=recordref,fgui=viewinfo(packages),ui=packages,resource='按包查asset-components，按系统查assets' if local else '待导入与绑定核验',acceptance=test,evidence=join(ids) if local else '未见对应验收',confidence='原入口待核' if not used or kind=='候选' else '静态双端' if local else '原端调用，产品缺链'))
 fs+=ss
 ct=C.Counter(i['status'] for i in ss)
 state='待核' if kind=='候选' else '未见实现' if not any(i['target'] for i in ss) else '基础范围完整' if ct['完整实现']==len(ss) else '部分或待验'
 sy.append(dict(**info,entry=gate,status=state,features=len(ss),split=json.dumps(ct,ensure_ascii=False),original22='是' if int(num)<=22 else '否',tables=tables,dirs=dirs,packages=packages,jobs=join(ids),blockers=join(i['blocker'] for i in ss)))
write('systems',sy);write('features',fs)
print(len(sy),len(fs),C.Counter(r['status'] for r in fs))

# 原件索引。显式枚举优先于名称推断
for pair in """01 Hotel
02 Hospital
03 Exploration EventLevel EventRefresh BossEncounter
04 Guild
05 Rate2 Rate3 RandomRally
06 HeroCall
07 Tax
08 MaterialShop Market
09 WeaponStore AccessoriesStore Armor WeaponStorePaper ArmorPaper AccessoriesStorePaper Enhance
10 IdleProduction
11 RunesTower Dungeon
12 Estate Statue
13 Pvp Arena
14 Aura Manor ManorStore ManorMercenary
15 ManorSecretRealm
17 ManorMessage
18 DailyTask
19 SevenDaySign
20 TrialOfGrowth
21 FirstRecharge
22 Preview
24 Graveyard
25 BackPack
26 Relic
27 Pet
28 Book
31 Bless
32 ManorCostume
34 Mail
35 WorldChat
36 Family
38 Rank ManorRank
39 MineWar
40 Convoy
41 AuctionHouse EquipmentAuction
42 MagicNightPlaceholder FirstSprint Sprint1 Sprint2 Sprint3 Sprint4 Race01 Race02 Race03 Race04 TaskActivity TemplateTask
43 MagicNight
44 LuckyWheel
45 NewPlayerPackage PrivilegeCard SupplyCard FundRebate CyclicPackage DiamondsPackage Mall AcRecharge TimeLimitShop TimeLimitPack ConRecharge AcConsume ManorUpgradeFund ManorBundles RechargeConsume TimeLimitPackage ContinueRecharge RechargeConsume2 ManorFund ActivePass ManorMall ManorRefreshPackageActivity MysticRealPackageActivity ManorExpPackageActivity
46 NewserverRank NewServerManorRank MainLineRank DungeonRank CombatRank
49 WeChatGroup WXGameClub WeChatMessageSubscribe ShareGift
51 Box
53 ServerWar
55 CrossServerArena
90 Trial""".splitlines():
 i,*keys=pair.split()
 for k in keys:tag('e'+k,'S'+i)
for i,v in {'01':'Consumable','02':'Consumable','03':'Level','05':'Battle','07':'Level','10':'Level','22':'GuideManager','23':'OpenStory','35':'ManorChat','41':'TradeMarket','49':'WX','90':'PlayMode'}.items():tag('u'+v,'S'+i)
for k,v in {'ordertaskcontent':'22','soldier':'05','drawlib':'25','heropool':'06','manorchat':'35','global':'90'}.items():tag('t'+k,'S'+v)
cov=[]
def row(group,key,owner,proof,detail='',issue=''):
 cov.append(dict(type=group,key=key,system=owner or '待归属',evidence=proof,detail=detail,limit=issue or ('' if owner else '未锁定独立入口，需追上游开关或动态反射，暂不计入')))
def js(x):return json.dumps(x,ensure_ascii=False,separators=(',',':'))
for k,rows in tabs.items():
 ref=hits(a,'tb'+k); keys=list(dict.fromkeys(j for r in rows for j in r))
 use=join(pos(x) for x in ref)
 row('原表','tb'+k,owners('t'+k),use or 'tables/tb'+k+'.json',str(len(rows))+'行 '+','.join(keys)+' → '+join(x['name'] for x in sy if x['system'] in owners('t'+k).split('|')),'无直接读表，需追配置生成或服务端' if not ref else '')
 if k in ['featureunlock','mainfunctions','activity','mainactivity','playmode','building','taskunlock','shop']:
  for j,r in enumerate(rows):
   enum={'building':'BuildingType','mainactivity':'Type','playmode':'Type','shop':'ShopType','taskunlock':'TaskType'}.get(k,'ID')
   code=r[enum]['name']
   who=owners('e'+code)
   if k=='building':who=who or 'S04'
   if k=='taskunlock':who='S22'
   if k=='shop':who={'PvP':'S13','ManorResource1':'S14','ManorDiamond':'S14','LuckWheel':'S44','MagicNight':'S43','TimeLimitShop':'S45','Material':'S08','AuctionHouse':'S41','ConvoyShop':'S40','MineWar':'S39','Book':'S28','GoldShop':'S08'}.get(code,who)
   calls=[pos(x) for x in hits(a,code) if '.'+code in x[2]]
   row(k,str(j+1)+' '+code,who,join(calls[:20]) or use or 'tb'+k,js(r),'敬请期待占位，不计系统' if code=='More' else '无枚举分支，核共用分发' if not calls else '')
vd=orig['Zombie/ViewDefines.cs']
views=dict(re.findall(r'"([\w/]+)",\s*\(\) => new (\w+)\(',vd))
override={'Mail':'34','Rune':'29','ComposeRune':'29','BackPack':'25','CDKey':'47','HeroArchive':'30','HeroItem':'25','HeroDraw':'06','ItemUse':'25','ItemDecompose':'25','SelectableItem':'25','RandomItem':'25','PlayerHead':'33','GameSetting':'33','DeleteRole':'47','ShareGift':'49','PreviewTask':'22','OrderTask':'22','SignSeven':'19','FirstCharge':'21','TradeMarket':'41','ManorWorker':'32','ManorChat':'35','ManorShop':'14','ManorDungeon':'15','ManorWar':'16','ManorLoot':'17','ManorCollect':'17','ManorRefreshGift':'45','ManorHolderGift':'45','OpenStory':'23','Question':'47','Service':'47','DailyTask':'18','BossList':'03','Explore':'03','BattleSearch':'07','Supply':'25','Aura':'14','FundTask':'18','FundManor':'45','SelectServer':'47','PlayerMain':'33','Privacy':'47'}
for path in sorted(set(views)|set(re.findall('const string .*? = "(.*?)"',vd))):
 cl=views.get(path,'');pkg,n=path.split('/',1) if '/' in path else (path,path)
 ids=next(('S'+i for s,i in override.items() if n.startswith(s)),owners('u'+pkg))
 if cl:
  for who in ids.split('|'):
   if who:tag('c'+cl,who)
 calls=[pos(x) for x in hits(a,n) if x[0]!='Zombie/ViewDefines.cs' and path in x[2]]
 row('页面',path,ids,cl+' '+join(calls[:20]) or 'ViewDefines.cs',pkg,'内部工具排除' if 'Gm' in path else '无创建器，核模板' if not cl else '未检出字面打开，核动态路由' if not calls else '')
for k,v in {'Charge':'45','LuckyWheel':'44','Magic':'43','Pay':'48','Miya':'47','Arena':'13','BigMap':'03','Camera':'90','PushGift':'45','Conversation':'22','Day3':'54','Equipment':'09','Gather':'05','Statue':'12','RedDot':'90','Market':'08','Boss':'05','Skill':'06','MineShop':'39','Tombstone':'24','Server':'47','WorldServer':'47','Archive':'30','Gift':'45','Village':'04','Item':'25','WeChat':'49','Report':'90','Audio':'33'}.items():tag('u'+k,'S'+v)
def classify(p):
 base=P(p).stem;name=base.removeprefix('UI')
 return owners('c'+base) or next(('S'+v for k,v in override.items() if name.startswith(k)),'') or next((owners('u'+t) for t in sorted({k[1:] for k in mapping if k.startswith('u')},key=lambda t:(-len(t),t)) if name.lower().startswith(t)),'')
for f,v in orig.items():
 ids=classify(f)
 if not ids and f.startswith(('Dungeon/','Battle/')):ids='S05'
 if f=='GuideManager.cs':ids='S22'
 if not ids and f.endswith('Manager.cs'):ids='S90'
 methods=re.findall(r'\b(?:public|private|protected|internal)\s+(?:async |static |override |virtual )*[\w<>.,]+ (\w+)\(',v)
 row('原代码',f,ids,join(methods) or '类型声明',join(re.findall(r'\bTb\w+\b',v)),'GM排除' if 'Gm' in f else '')
 for i,l in enumerate(v.splitlines(),1):
  if re.search(r'\.(?:ShowView|OpenView|RegisterNotice|RegisterMessage|GetReq<|EnterSingleScene|ShowRewardedVideoAd|RequestPay|BindRedDot)\b|\.GetReq<',l):
   row('调用',f+':'+str(i),ids,l.strip()[:220])
for p,v in src.items():
 if p.startswith('zfoocs/'):
  n=P(p).stem
  if n.endswith('Registration') and 'zfoocs/'+n[:-12]+'.cs' in src:continue
  use=hits(a,n); ids=owners('p'+n) or join(classify(x[0]) for x in use)
  row('协议',n,ids,join(pos(q) for q in use) or p,join(re.findall(r'public [\w<>,.]+ (\w+);',v)),'仅元数据或无直接请求，按字段追溯' if not use else '')
for p,v in loc.items():
 key=p.split('/')[1] if p.startswith('Systems/') else ''
 ids=owners('d'+key)
 sub=P(p).stem.split('.')[-1]
 if sub.startswith(('Campaign','Mystic','Manor','Daily','Tower','Arena','Statue','GrowthTrial','SevenDay','FirstRecharge')):
  ids=next(('S'+i for k,i in [('Campaign','16'),('Mystic','15'),('ManorPlunder','17'),('Manor','14'),('Daily','18'),('Tower','11'),('Arena','13'),('Statue','12'),('GrowthTrial','20'),('SevenDay','19'),('FirstRecharge','21')] if sub.startswith(k)),ids)
 refs=join(re.findall(r'(?:Subscribe|OpenWidget|CloseWidget|FireEvent|QueryEntity|GetSingleton|TryGetWidget)<(\w+)>',v))
 row('产品源码',p,ids or 'S90',refs or P(p).stem,join(re.findall(r'^\s*#if\s+(.+)',v,re.M)),'辅助或调试，核预编译分支' if '.Gm.' in p or '#if' in v else '生成配置，另查源表' if p.startswith('Config/') else '')
 for i,l in enumerate(v.splitlines(),1):
  if re.search(r'OpenWidget<|Subscribe<|CloseWidget\(|UnsubscribeAll|\.Save\(|\.Commit\(|\.TryCommit\(|FireEvent\(|\.Restore\(',l):
   row('产品调用',p+':'+str(i),ids or 'S90',l.strip()[:195])
write('source-coverage',cov)
print(C.Counter(x['type'] for x in cov),[(x['type'],x['key']) for x in cov if x['system']=='待归属' and x['type'] in ('原表','featureunlock','activity','页面')][:30])


# 产品 Excel、原经济和任务反向对照
sheets=[]; localrefs=C.defaultdict(set); gids={}; byid={r['Id']:r for r in tabs['item']}
xlmap='Home:04 Idle:10 Actor:05 Arena:13 Blacksmith:09 Daily:18 Explore:03 Fight:05 Function:90 Growth:20 Hero:06 Manor:14 Mystic:15 Opening:23 Recruit:06 Scene:05 Seven:19 Shop:08 Statue:12 Task:22 Tower:11 Village:04 Battle:05 First:21 HomeHospital:02 HomeInn:01 HomeGrave:24 HomeTax:07 ManorCampaign:16 Totem:12'
prefix=dict(i.split(':') for i in xlmap.split())
for p in sorted(P('config').glob('*.xlsx')):
 wb=openpyxl.load_workbook(p,read_only=True,data_only=True)
 for ws in wb:
  ws.reset_dimensions()
  rows=ws.iter_rows(values_only=True);head=next(rows,());next(rows,None);next(rows,None)
  count=0
  for i,r in enumerate(rows,4):
   if not r or r[0]==None:continue
   count+=1
   if ws.title=='Task':gids[str(r[0])]=i
   for x,k in zip(r,head):
    if x is not None and re.search('Item|Reward|Cost|Goods|Price|Drop|Chip|Material|AutoUse|Currency',str(k),re.I):
     for n in re.findall(r'\b\d{5,9}\b',str(x)):
      if int(n) in byid:localrefs[int(n)].add(ws.title+'.'+str(k))
  owner=next(('S'+prefix[q] for q in sorted(prefix,key=len,reverse=True) if ws.title.startswith(q)),'S90')
  exported=P('client/Assets/Data/Jsons/Excels')/(ws.title+'Config.bytes')
  db=json.loads(contents(exported)).get('data',{}) if exported.exists() else {}
  sheets.append(dict(export=exported.name if exported.exists() else '',export_count=len(db),workbook=p.name,sheet=ws.title,system=owner,rows_after_header=count,fields=join(head),generated=join(k for k in loc if P(k).stem.lower()==ws.title.lower()+'config'),consumer=join(pos(q) for q in hits(b,ws.title+'Config')[:15])))
 wb.close()
write('excel',sheets)
lang={i['ID']:i['SimpleChinese'] for i in tabs['language']}
sources=C.defaultdict(set);costs=C.defaultdict(set);other=C.defaultdict(set)
def visit(v,field,root):
 if type(v)==dict:
  key=v.get('Id')
  if type(key)==int and key in byid and ('Num' in v or 'Count' in v):
   dest=costs if re.search('price|cost|need|consume|require|expend',field,re.I) else sources if re.search('reward|drop|good|result|output|give|yield|gain',field,re.I) else other
   dest[key].add(root+'.'+field)
  for k,x in v.items():
   if isinstance(x,(list,dict)):visit(x,field+'.'+k,root)
 elif type(v)==list:
  for x in v:visit(x,field,root)
for k,rows in tabs.items():
 for i,r in enumerate(rows):visit(r,'','tb'+k+'#'+str(i+1))
items=[];itemmap=dict(Totem='12',TotemPreview='12',Rune='29',Pet='27',Equip='09',Hero='06',HeroFragment='06',Book='28',BookFragment='28',ExploreLevelUpgrade='03',Paper='09',MagicDice='43',WheelTicket='44')
for n,i in byid.items():
 k=i['ItemType']['name'];eff=(i.get('UseEffect') or {}).get('$type','').split('.')[-1]
 issue='核普通持有与专属消耗'
 if i['AutoUse']:issue={'GiveTotemEffect':'塔与任务白名单','HeroActiveEffect':'招募激活白名单'}.get(eff,'未证任务自动消费，禁直接发放')
 elif i['UseAble']:issue='背包主动使用未闭环'
 if costs[n] and not sources[n]:issue+='，反查掉落或标量来源'
 items.append(dict(id=n,name=lang.get(i['Name'],i['Name']),system='S'+itemmap.get(k,{'GiveRelic':'26','FragmentEffect':'26','ManorWorkerEffect':'14'}.get(eff,'25')),type=k,effect=eff,auto=i['AutoUse'],usable=i['UseAble'],jump=join(z['Id'] for z in i['Jump']),source=join(sorted(sources[n])),cost=join(sorted(costs[n])),other=join(sorted(other[n])),excel_candidate=join(sorted(localrefs[n])),risk=issue))
write('items',items)
chapter={int(r['task_id']):r['chapter'] for r in read('chapters')}
tasks=[]
for r in tabs['task']:
 n=r['TaskID'];kind=r['FinishConditionType']['name']
 tasks.append(dict(id=n,chapter=chapter.get(n,''),excel=gids.get(str(n),''),condition=kind,params=js(r['FinishConditionValues']),value=r['FinishValue'],guide=r['JumpType'],description=r['TaskDescription'],rewards=join(str(x['Id'])+'×'+str(x['Num']) for x in r['Reward']),target=join(pos(q) for q in hits(b,kind)[:6])))
write('all-tasks',tasks)
print(len(sheets),len(items),len(tasks),sum(r['auto'] for r in items),sum(r['usable'] for r in items),sum(bool(r['excel']) for r in tasks))


# 反向补充。协议前缀只作追踪线索，不认定接通。
protoprefix='Adventure:03 Building:04 Chapter:22 GroupBattle:05 Family:36 Hero:06 Mail:34 ManorWar:16 Manor:14 MineWar:39 Player:33 PushGift:45 Shop:08 Task:22 Totem:29 TurfWar:53 Diamond:25 WX:49 Pet:27 Book:28 Relic:26 Convoy:40 Arena:13 Equip:09'.split()
for r in cov:
 if r['type']=='页面' and re.search('gm|testmain|editorpage',r['key'],re.I):r.update(system='S90',limit='GM或编辑器入口排除')
 if r['type']=='协议' and r['system']=='待归属':
  for e in protoprefix:
   prefix,num=e.split(':')
   if r['key'].startswith(prefix):
    r.update(system='S'+num,limit='协议族候选，追请求与注册，未证玩家入口');break
 if r['type']=='原代码' and r['system']=='待归属':
  name=P(r['key']).stem
  for prefix,num in [('BuyEquipment','09'),('UIBuyEquipment','09'),('IMagic','43'),('Wheel','44'),('UIArrows','22'),('BaseBuilding','04'),('GetRelic','26'),('UICatalogueRelic','26'),('UIArchive','30'),('UICallHero','06'),('JoinHero','06'),('PassLevel','05'),('PushCommon','45'),('UIJoystick','04'),('Turf','53'),('UIMoreActivities','42'),('QRCode','49'),('MyServer','47')]:
   if name.startswith(prefix):
    r.update(system='S'+num,limit='关联事件或组件，按上游追踪');break
  if r['system']=='待归属' and re.search('Timer|Pool|Utils|Utility|Extension|Module|Defines|Effect|BaseState|Machine|StateCell|NetworkClient|Packet|HttpInfo|Assembly|Generated|PrivateImplementation|Proxy|Model|Loader|Animator',name):
   r.update(system='S90',limit='基础设施或生成辅助，排除独立计数')
 if r['type']=='activity' and 'Regist' in r['key']:r['limit']='注册事件无主城投放证据，核服务触发'
 if r['type']=='featureunlock' and 'Fame' in r['key']:r['limit']='60101开放枚举，核训练和兑换旧页是否有发布入口'
for file,s in src.items():
 if file.startswith('Zombie.Table'):
  k=P(file).stem.lower().removeprefix('cfg').removeprefix('tb')
  row('表类型',file,owners('t'+k) or 'S90',join(re.findall(r'public readonly \S+ (\w+)',s)) or P(file).stem,'','生成类型，按表字段追溯，不单独计数')
boot=orig['Zombie/BootModule.cs']
for cl,name in re.findall(r'Register<(\w+Proxy)>\("(\w+)"\)',boot):
 row('注册',name,owners('c'+cl) or 'S90','Zombie/BootModule.cs → '+cl,join(pos(q) for q in hits(a,cl) if 'GetProxy' in q[2]))
for v in json.loads(contents(P('client/Assets/Data/Jsons/Excels/FunctionSystemConfig.bytes')))['data'].values():
 cl=v['ClassType']
 row('产品注册',cl,owners('d'+cl.removesuffix('System')) or 'S90',spot(b,cl),js(v))
write('source-coverage',cov)
print('coverage',len(cov))

# 共用组件按直接引用或注册归组
components={'BombRewardCom':'43','UIFactoryBubble':'04','UIMountCom':'04','JoystickData':'04','UIFuncButton':'04','DealData':'09','RewardSliderCom':'43','ScoreProgressBar':'42','StartGame':'23','DetailAttr':'06','UIHitText':'05','UIScreenBubble':'04','UIMoneyFloatCom':'04'}
for r in cov:
 if r['system']=='待归属' and r['type'] in ('原代码','调用'):
  name=P(r['key'].split(':')[0]).stem
  used=[pos(q) for q in hits(a,name) if not q[0].endswith('/'+name+'.cs')]
  r['system']='S'+components.get(name,'90')
  r['limit']='共享组件或事件，非独立投放，追 '+(join(used[:8]) or '装配与平台脚本')
 if r['type']=='原代码' and len(orig[r['key']])<95:r['limit']='短声明或模板，需查基类和调用，不单算功能'
 if r['type']=='协议' and r['system']=='待归属' and r['key']=='TestBattleRequest':r.update(system='S90',limit='测试请求排除')
write('source-coverage',cov)
ops=[]
for p,s in orig.items():
 if not p.endswith('Proxy.cs') and p not in ['Zombie/BootModule.cs','GuideManager.cs','Zombie/WXFeatureManager.cs','Zombie/UIPopupQueueManager.cs']:continue
 lines=s.splitlines()
 for i,l in enumerate(lines):
  match=re.search(r'^\t(?:public|protected|private|internal) (?:async |static |override |virtual )*[\w<>.,]+ (\w+)\(',l)
  if not match:continue
  key=match[1]
  body='\n'.join(lines[i:next((j+1 for j in range(i+1,len(lines)) if lines[j]=='\t}'),i+1)])
  linked=[f['feature'] for f in fs if f['method']==P(p).stem+'.'+key]
  use=[pos(q) for q in hits(a,key) if p!=q[0] and key+'(' in q[2]]
  ops.append(dict(file=p,line=i+1,method=key,system=classify(p) or ('S22' if p=='GuideManager.cs' else 'S90'),direct_feature=join(linked),calls=join(use[:20]),request=join(re.findall(r'\b\w+(?:Request|Response|Notice)\b',body)),tables=join(re.findall(r'\bTb\w+\b',body)),notify=join(re.findall(r'MessageDefines\.(\w+)',body)),feedback=join(re.findall(r'ShowView\("([^"]+)',body)),disposition='主矩阵' if linked else '生命周期与分发' if key.startswith(('On','Register','Handle','Network')) else '归所属系统下的辅助操作，需查动态链' if not use else '子操作或共享调用，按所属系统核对'))
write('operations',ops)
