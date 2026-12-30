import json,csv,hashlib,sys
from pathlib import Path
p=Path('tools/joint5357')
sys.path.insert(0,str(p))
from orders.proof import read,audit
raw=Path("client/Library/GameCLI/Joint5357")
r1=json.loads((p/'R1.json').read_bytes())['files']
def file(prefix,name):return next(raw.glob(prefix+"-*/ledger-"+name+".json"))
for name in ['ledger','movies','hits']:
 a,b=[list(csv.DictReader((z/(name+'.csv')).open(encoding="utf-8-sig"))) for z in (p/'reviews/product-R1',p)]
 assert a==b[:len(a)]
 print(name,len(a),len(b))
 if name=='hits':assert all(x['ok']=='True' for x in b[len(a):])
 if name=='ledger':
  for x in b:
   f=raw/x['run']/x['file']
   assert hashlib.sha256(f.read_bytes()).hexdigest()==x['sha256']
for mode,prefix,r,first in [('shade','190628','194646','194613'),('guided','190519','194807','194751')]:
 f=file(prefix,'01-before')
 assert r1[f.as_posix()]==json.loads((raw/(mode+'.json')).read_bytes())['source_sha256']
 old=read(f);start=read(file(r,'01-before'));end=read(file(r,'01-submitted'))
 for data in [read(file(first,'home')),start]:
  assert old[0]==data[0] and old[1]['arena']==data[1]['arena']
 assert start[1]['receipts']==end[1]['receipts']==read(file(r,'end'))[1]['receipts']
 if mode=='shade':
  assert start==read(file(r,'01-toggle'))==read(file('194633','01-cancel'))
 print(mode,audit(start,end,'arena'))
q=raw/'protected'
assert (q/'final-check-R2/miniwow.db').read_bytes()==(q/'a/miniwow.db').read_bytes()==(q/'b/miniwow.db').read_bytes()
assert not json.loads((raw/'stopped-R2.json').read_bytes())['data']['isPlayingOrWillChangePlaymode']
print('PASS')
