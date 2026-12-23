"""After chapters.py. Compare model identity with original TextAsset bytes."""
from asset_unity import *
b=list(csv.DictReader((O/'chapter-battles.csv').open(encoding='utf-8-sig')))
s={x['bundle'][19:-7]:x for x in table('spines')}
r=defaultdict(list)
for x in b:
 for z in sorted(set(v.split('/')[0] for v in x['models'].split('|') if v)):
  r[z].append((x['kind'],int(x['id'])))
rows=[]
for z,uses in sorted(r.items()):
 p=s.get(z,{})
 ids=[n for k,n in uses if k=='固定'];random=[n for k,n in uses if k=='随机']
 rows.append([z,p.get('bundle',''),p.get('exactMatch','?'),min(ids,default=''),len(ids),min(random,default=''),len(random),' '.join(str(t[1]) for t in uses)])
write('asset-battle-models','model bundle exactMatch firstFixed fixedCount firstRandom randomCount references',rows)
print(Counter(r[2] for r in rows),sorted((r[3],r[0]) for r in rows if r[3] and r[2]=='0')[:3])
for k in ['固定','随机']:
 print(k,sum(x['kind']==k and any(s.get(v.split('/')[0],{}).get('exactMatch')=='0' for v in x['models'].split('|')) for x in b))
