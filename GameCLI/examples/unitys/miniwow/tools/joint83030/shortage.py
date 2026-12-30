"""Branch an inventory-only rejection test from a recorded unmodified session."""
import sys,json,hashlib
from pathlib import Path
sys.path.insert(0,'tools/save-db')
import save_db as db
root=Path('client/Library/GameCLI/Joint83030').resolve()
source=(root/sys.argv[1]).resolve()
assert __debug__ and root==source.parent.parent and source.name.startswith('ledger-')
assert db.digest(source)==sys.argv[2] and (source.parent/'manifest.json').is_file()
raw=json.loads(source.read_bytes())
v=json.loads(raw[db.VILLAGE])
t=json.loads(raw[db.TASK])
status={row['id']:row['status'] for row in t['tasks']}
assert status[60004]==2 and status[60101]==0 and v['recruitmentAcknowledged']
assert v['heroId']==125 and not v['buildings'].get('60018') and 60018001 not in v['buildingUpgradeReceipts']
assert v['items']['70001']==19000
s=raw[db.VILLAGE]
token='"70001":19000'
assert s.count(token)==1
derived={**raw,db.VILLAGE:s.replace(token,'"70001":279')}
check=json.loads(derived[db.VILLAGE])
assert check['items']['70001']==279
check['items']['70001']=19000
assert check==v and raw[db.TASK]==derived[db.TASK] and raw[db.OPENING]==derived[db.OPENING]
p=root/'insufficient.json'
with p.open('x',encoding='utf8') as f:json.dump(derived,f,ensure_ascii=False)
result=db.stage(p,root/'isolated-closeout-short',db.digest(p))
(root/'fixture.json').write_text(json.dumps(dict(result,parent=str(source),parentSHA=db.digest(source),
    changes=[dict(field='items.70001',before=19000,after=279)]),indent=2))
