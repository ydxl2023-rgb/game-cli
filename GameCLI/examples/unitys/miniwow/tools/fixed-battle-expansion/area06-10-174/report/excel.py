from pathlib import Path as P
import openpyxl as xl,json,collections,csv,hashlib,math,re
from functools import lru_cache
w=P('client/Library/GameCLI/Fixed174'); d=P('tools/fixed-battle-expansion/area06-10-174')
@lru_cache(None)
def h(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def read(p):return json.loads(p.read_bytes())
@lru_cache(None)
def cfg(k):return read(P('client/Assets/Data/Jsons/Excels')/(k+'Config.bytes'))['data']
def eq(a,b):
 if isinstance(b,list):
  if a in ('{}',None,''):return b==[]
  vals=a.strip('{}').split(',')
  return len(vals)==len(b) and all(eq(x,y) for x,y in zip(vals,b))
 if isinstance(b,bool):return str(a).lower() in (str(b).lower(),str(int(b))) or a is None and not b
 if isinstance(b,(int,float)):return math.isclose(float(a or 0),b,rel_tol=2e-6,abs_tol=1e-7)
 return (a or '')==b
issues=[];inc={}
for k in ['Fight','Recruit','CommonText','Language']:
 p=P('config/prop'+k+'.xlsx')
 old=xl.load_workbook(w/'before'/p.name,read_only=True);new=xl.load_workbook(p,read_only=True)
 assert old.sheetnames==new.sheetnames
 for name in new.sheetnames:
  x,y=old[name],new[name];x.reset_dimensions();y.reset_dimensions()
  a=list(x.values); b=list(y.values)
  if k=='Language':
   diff=collections.Counter(a)-collections.Counter(b)
   print('language preserved',len(a),len(b),sum(diff.values()))
   if diff:issues.append((name,'modified',sum(diff.values())))
   for row in b[3:]:
    if len(row)>3 and row[1] and row[3] and cfg(name).get(str(row[1]))!=row[3]:issues.append((name,'export',row[1]))
   continue
  if b[:len(a)]!=a:issues.append((name,'prefix'))
  if len(b)==len(a):continue
  inc[name]=len(b)-len(a)
  for row in b[len(a):]:
   item=cfg(name)[str(row[1 if name=='CommonText' else 0])]
   if name=='CommonText':
    if row[2]!=cfg('Language')[item['Context']]:issues.append((name,row[0],'Context'))
    continue
   for index,key in enumerate(b[1]):
    val=row[index] if index<len(row) else None
    if not eq(val,item[key]):issues.append((name,row[0],key,str(val)[:22],str(item[key])[:22]))
 old.close();new.close()
print(inc,len(issues),issues[:8],flush=True)
assets=list(csv.DictReader((d/'resources.csv').open(encoding='utf-8-sig')))
bundles=set();refs={}
for a in assets:
 p=P('client')/a['target']; m=P(str(p)+'.meta'); bundle=P('client/Library/GameCLI/Continuous/cache106')/a['bundle']
 bundles.add(bundle.name)
 if h(p)!=a['targetSHA256']:issues.append((p.name,'target'))
 guid=re.search(r'^guid: (\w+)',m.read_text(),re.M)[1]
 if guid!=a['GUID']:issues.append((p.name,'guid'))
 if refs.setdefault(guid,p)!=p:issues.append((p.name,'duplicated GUID'))
 if not bundle.exists() or h(bundle)!=a['bundleSHA256']:issues.append((bundle.name,'bundle'))
print('assets',len(assets),len(refs),len(bundles),'issues',len(issues),issues[:8])
(w/'review/excel.json').write_text(json.dumps(dict(increments=inc,assets=len(assets),uniqueGUID=len(refs),bundles=len(bundles),issues=issues),indent=1))

