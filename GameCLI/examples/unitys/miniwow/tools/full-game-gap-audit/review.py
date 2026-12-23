"""Independent review. Run without Unity, database access or previous analysis scripts."""
from pathlib import Path
from collections import Counter
import csv,json,re,hashlib
import openpyxl
out=Path(__file__).resolve().parent
root=out.parents[1]
def read(name):return list(csv.DictReader((out/(name+'.csv')).open(encoding='utf-8-sig')))
def table(k):return json.loads((root/'research/config-study/tables'/('tb'+k+'.json')).read_bytes())
def cfg(k):return {int(a):b for a,b in json.loads((root/'client/Assets/Data/Jsons/Excels'/(k+'Config.bytes')).read_bytes())['data'].items()}
systems=read('systems');features=read('features')
road=(root/'tools/development-tasks/SYSTEM-DEVELOPMENT-ROADMAP.md').read_text(encoding='utf-8-sig')
roadmap={int(n):v for n,v in re.findall(r'(?m)^\|(\d{1,2})\|[^|]*\|([^|]+)\|',road)}
labels='旅店 医院 探索 村庄 战斗 英雄 随机副本 商店 装备 挂机 圣印塔 圣印 竞技场 领地 秘境 战役 抢夺 每日任务 七日签到 成长试炼 查看 任务'.split()
assert len(roadmap)==22 and len(set(i['feature'] for i in features))==len(features)
for n,key in enumerate(labels,1):
 group=[s for s in systems if s['system']==f'S{n:02}' and s['original22']=='是']
 assert len(group)==1 and key in group[0]['name'] and key in roadmap[n],group
 assert sum(i['system']==group[0]['system'] for i in features)==int(group[0]['features'])>0
for x in features:
 assert x['system'] in [s['system'] for s in systems]
 assert x['source']
 file,line=x['source'].split(':')
 text=(root/'research/code-study/managed/decompiled/HotUpdate'/file).read_text(encoding='utf-8-sig').splitlines()[int(line)-1]
 assert x['method'].split('.')[-1] in text,x['feature']
 if x['status']=='完整实现':assert x['target']
chapters=read('chapters');future=read('future-425')
ordered=[(ch['ID'],n,idx) for ch in table('chaptertask') for n,idx in enumerate(ch['TaskId'],1)]
assert [(int(i['chapter']),int(i['position']),int(i['task_id'])) for i in chapters]==ordered
assert len({t for _,_,t in ordered})==754 and chapters[329:]==future and len(future)==425
tasks={v['TaskID']:v for v in table('task')}
g={v['ID']:v for v in table('guidetask')}
c,t,entry,area,rand,tower,building,settlement,rule,levels=map(cfg,'TaskChapter Task BattleEntry ExploreArea ExploreRandomEvent TowerFloor HomeBuildingLevel HomeSettlement FightRule ExploreLevel'.split())
wx=openpyxl.load_workbook(root/'config/propTask.xlsx',read_only=True)
def sheet(n):
 rows=wx[n].values;next(rows);head=next(rows);next(rows)
 return {r[0]:dict(zip(head,r)) for r in rows if r[0]}
excel=sheet('Task'); ch=sheet('TaskChapter');wx.close()
for i,j in enumerate(table('chaptertask'),1):
 assert j['ID']==i and c[i]['TaskIDs']==j['TaskId']==list(map(int,re.findall(r'\d+',ch[i]['TaskIDs'])))
 assert c[i]['NextChapterID']==ch[i]['NextChapterID']==(i+1 if i<40 else 0)
fixed=[n for a in area.values() for n in a['BossIDs']]
missing=set(fixed)-set(entry)
assert max(k for k,v in entry.items() if not v['Mode'])==106008
assert missing=={int(i['id']) for i in read('chapter-battles') if i['kind']=='固定'}
assert {i['BattleID'] for i in rand.values() if not i['ConsumerAvailable']}=={int(i['id']) for i in read('chapter-battles') if i['kind']=='随机'}
b={i['ID']:i for i in table('battle')}
seen=set();types=Counter()
for i in future:
 k=int(i['task_id']);q=tasks[k];kind=q['FinishConditionType']['name']
 assert kind==i['condition']==excel[k]['TaskConditionType'] and q['FinishValue']==int(i['target_value'])==t[k]['FinishValue']==excel[k]['FinishValue']
 assert q['FinishConditionValues']==json.loads(i['parameters'])
 assert q['JumpType']==int(i['guide_entry'])==t[k]['GuideID']==excel[k]['GuideID']
 assert t[k]['Rewards']==[{'Id':r['Id'],'Num':r['Num']} for r in q['Reward']]
 todo=[q['JumpType'],q['GuideConversationID']];visited=set()
 while todo:
  nxt=todo.pop()
  if nxt<=0 or nxt in visited:continue
  visited.add(nxt);todo.extend([g[nxt]['NextID'],g[nxt]['FNextID']])
 assert visited==set(map(int,filter(None,i['guide_nodes'].split('|'))))
 seen.update(visited)
 p=q['FinishConditionValues'].get('Param1');v=q['FinishValue']
 if kind=='PassedBattleId':
  assert p in missing and p not in rule
 elif kind=='GuildLevelTo':assert settlement[v]['RequiredBossID'] in missing
 elif kind=='CumulativeAdventureSelectArea':assert missing.intersection(area[p]['RequiredBossIDs'])
 elif kind=='AreaExploreLevelTo':
  cost=next(z for z in levels.values() if z['AreaID']==p and z['Level']==v-1)['CostItemID']
  sources=[e for e in area[p]['BossIDs'] if any(w['Id']==cost for w in b[e]['Reward'])]
  assert set(sources[:v-1])&missing
 elif kind=='BuildingUpLevelTo':assert any(z['BuildingID']==p and z['Level']==v for z in building.values())
 elif kind=='ClearDesignatedDungeonChapter':assert p in tower
 elif kind=='AssembleAreaQualityRandomBoss':assert p==20 and not any(z['ConsumerAvailable'] for z in rand.values() if z['AreaID']==p)
 types[kind]+=1
assert [k for _,_,k in ordered[329:333]]==[63826,64263,63827,63828]
assert [k for _,_,k in ordered[-7:]]==list(range(64221,64228))
assert types['ForgeAnyEquipment']==31
assert seen=={int(i['node']) for i in read('chapter-guides')}
summary=dict(original_groups=22,positions=754,future=sum(types.values()),condition_counts=types,guide_nodes=len(seen),fixed_absent=len(missing),random_inactive=sum(not r['ConsumerAvailable'] for r in rand.values()),first_required=[n for n in fixed if n<=106012 and n in missing],source_methods=len(features),input_hashes={k:hashlib.sha256((out/(k+'.csv')).read_bytes()).hexdigest() for k in ('features','systems','future-425','chapters')})
(out/'review-check.json').write_text(json.dumps(summary,ensure_ascii=False,indent=2),encoding='utf-8')
print(summary)
