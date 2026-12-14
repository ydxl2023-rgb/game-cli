from pathlib import Path
import openpyxl as x,json
src=Path('research/config-study/tables')
items={r['Id']:r for r in json.loads((src/'tbitem.json').read_bytes())}
lang={r['ID']:r['SimpleChinese'] for r in json.loads((src/'tblanguage.json').read_bytes())}
p=Path('config/propTask.xlsx')
q=p.with_name('propCommonText.xlsx')
b=x.load_workbook(p);a=b['TaskRewardDisplay']
d=x.load_workbook(q);c=d['CommonText']
texts={r[2]:r[1] for r in list(c.values)[3:]}
ids=set(texts.values())
def get(item,field,offset):
 v=item[field]; v=lang.get(v,v)
 if not v:return 0
 if v not in texts:
  n=18100000+item['Id']*2+offset
  assert n not in ids
  c.append([f"TEXT_TASK_ITEM_{item['Id']}_{field.upper()}",n,v]);texts[v]=n;ids.add(n)
 return texts[v]
for i,h in enumerate(('NameTextID','DescriptionTextID','HeroID'),7):
 assert a.cell(2,i).value in (None,h)
 for r,v in enumerate((h,h,'int'),1):a.cell(r,i).value=v
for r in range(4,a.max_row+1):
 item=items[a.cell(r,1).value]
 for i,v in enumerate((get(item,'Name',0),get(item,'Desc',1),item['UseEffect'].get('HeroId',0)),7):a.cell(r,i).value=v
heroes={r['ID']:r['MaxAttribute'][:3] for r in json.loads((src/'tbhero.json').read_bytes())}
if 18000008 not in ids:c.append(['TEXT_TASK_HERO_MAX_STATS',18000008,'最高星级和星级属性'])
for i,h in enumerate(('MaxAttack','MaxArmor','MaxLife'),10):
 assert a.cell(2,i).value in (None,h)
 for r,v in enumerate((h,h,'int'),1):a.cell(r,i).value=v
for r in range(4,a.max_row+1):
 hero=a.cell(r,9).value
 stats=heroes[hero] if hero else []
 if hero:assert [s['AttributeID'] for s in stats]==[4100,4107,4101]
 for i in range(3):a.cell(r,10+i).value=stats[i]['AttributeValue'] if hero else 0
print(c.max_row,a.max_row)
b.save(p);d.save(q)
