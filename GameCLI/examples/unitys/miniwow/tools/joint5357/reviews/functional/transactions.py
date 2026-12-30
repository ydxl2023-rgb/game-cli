import csv,sys,json,hashlib
from pathlib import Path
sys.path.insert(0,'tools/joint5357')
from orders.proof import audit,read,resume,sale,total
root=Path('client/Library/GameCLI/Joint5357')
idx={}
for x in csv.DictReader(open("tools/joint5357/ledger.csv",encoding="utf-8-sig")):
 idx.setdefault(x['run'][:6],[]).append(root/x['run']/x['file'])
for prefix in ['190349','190519','190628','191958','192030','191657','191815','193117','193216']:
 for f,g in zip(idx[prefix],idx[prefix][1:]):
  a,b=read(f),read(g)
  for name,metric in [('call',lambda v:v['recruit']['regularCount']),('arena',lambda v:v['arena']['participation']),('forge',total)]:
   if metric(b[1])>metric(a[1]):
    data=audit(a,b,name)
    if name=='call':data={k:v for k,v in data['order'].items() if k not in ['token','candidates']}
    print(prefix,g.name,data)
for a,b in [('190628','191941'),('193216','193336'),('193414','193530')]:
 x=read(idx[a][-1]); y=read(idx[b][0])
 assert x[0]==y[0]
 assert x[1]['receipts']==y[1]['receipts'] and x[1]['manor']['activeCounts']==y[1]['manor']['activeCounts']
 resume(x,y)
 print(a,b,'PASS')
for mode in ['main','legacy','partial']:
 s=json.loads((root/(mode+'.json')).read_bytes())
 src=Path(s['path']);assert hashlib.sha256(src.read_bytes()).hexdigest()==s['source_sha256']
 print(mode,src.name,s['source_sha256'][:12])
