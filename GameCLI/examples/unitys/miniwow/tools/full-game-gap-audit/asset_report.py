from asset_unity import *
roster={}
grp=defaultdict(set)
for line in (O/'catalog.txt').read_text(encoding='utf-8-sig').splitlines():
 if not line.strip():continue
 x=line.split();roster[x[0]]=x[1]
 for pk in x[7].split(','):
  if pk!='-':grp[pk].add(x[0])
for key,ids in {'PetIcon':'27','Consumable':'01 02','MapIcon':'03','EquipmentIcon':'09','CharacterIcon':'06','SkillIcon':'06','BuffIcon':'05','Main':'01 02 03 04 06 10 22','Activity':'18 19 20 21','FirstPackage':'23','PlayMode':'11 13','Level':'03 05 07'}.items():grp[key].update(ids.split())
ids=dict(Inn='01',Hospital='02',Explore='03',Home='04',Building='04',Battle='05',Actor='05',Hero='06',Recruit='06',Tax='07',Shop='08',Blacksmith='09',Dungeon='11',Tower='11',Statue='12',Arena='13',Manor='14',ManorDungeon='15',ManorWarLevel='16',DailyTask='18',SevenDaySign='19',GrowthTrial='20',FirstRecharge='21',Task='22',Launch='23',Opening='23',Login='23',Graveyard='24')
rows=[]
def label(i):return i+' '+roster.get(i,'待核')
a=table('unity');fg=table('fgui')
for owner,k in sorted(set((x['system'],x['type']) for x in a)):
 xs=[x for x in a if (x['system'],x['type'])==(owner,k)]
 links=sum(int(x['inbound'])>0 for x in xs)
 rows.append([label(ids.get(owner,'90')),owner,k,'Unity文件','未知','—',len(xs),links,len(xs)-links,sum(int(x['packaged']) for x in xs),sum(bool(x['origin']) for x in xs),' '.join(sorted(set(y for x in xs for y in x['consumer'].split(';') if y))),'无逐件结论，查历史专项','asset-unity.csv',xs[0]['path']])
for pkg in sorted(set(x['package'] for x in fg)):
 xs=[x for x in fg if x['package']==pkg];owners=sorted(grp[pkg]) or ['90']
 for k in sorted(set(x['type'] for x in xs)):
  zs=[x for x in xs if x['type']==k]
  rows.append([label(owners[0]) if len(owners)==1 else '90 共享',pkg,{'0':'图块','1':'MovieClip','3':'组件','4':'图集','5':'字体'}[k],'原UI项',len(zs),len(zs),'未知','未知','未知','—','—',' '.join(owners),'包内声明，逐件移植待映射','asset-fgui.csv',zs[0]['url']])
for k in sorted(set(x['group'] for x in table('bundles'))):
 xs=[x for x in table('bundles') if x['group']==k]
 rows.append(['90 共享',k,'包','原包',len(xs),sum(x['verified']=='1' for x in xs),'—','—','—','—','—','跨系统','原件已核，使用待查','asset-bundles.csv',xs[0]['bundle']])
for i in roster:
 if i not in ids.values() and i!='90':rows.append([label(i),' '.join(k for k in grp if i in grp[k]),'共享或动态入口','核查提示','未知','见原UI项','未知','未知','未知','—','—',{'10':'Tax/Home','17':'Manor','25':'Common'}.get(i,'见共享包'),'待核专用消费者及绑定','catalog.txt',i])
for r in rows:r[0:1]=['S'+r[0][:2],r[0][3:]]
write('assets','system name group type unit demand available imported bound noInbound packaged originTrace consumers evidence source example',rows)
print(len(rows))
