"""User-approved R3 inventory delta, restricted to a detached copy of R2's last checkpoint."""
import json
import sys
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parents[1]/'tower-system'))
from access import BASE,digest,read,roundtrip,publish,current
from late import vill
from checkpoint import paid

parent=BASE/'Continuous/MW055-R2/20261216-114129-211c57e8'
source=parent/'checkpoints/00025.json'
expected='c96756d6831d83d8d6685ac8b0a3af5a771e3dfa6313cbb9bb5b5f4f45f71832'
output=BASE/'MW055/resource-copy'
restore=read(parent/'restoration.json')
assert __debug__ and digest(source)==expected
assert restore['exactTyped'] and restore['exactNamespace'] and not restore['backupActive']
last=json.loads((parent/'transactions.jsonl').read_text().splitlines()[-1])
assert last['sha256']==expected and last['label']=='restarted'
original=read(source)
tasks,home=roundtrip(original)
assert current(tasks,61709)['status']==0 and not paid(home)
# Common inputs only. Keep 62102's purple recipes and materials, seal rewards and mine unlocks earned.
targets={76011:800,77101:30,77111:30,83009:80,81001:100,70008:10000}
for first,amount in ((76012,25),(76015,40),(76018,50)):
    targets.update({first+i:amount for i in range(3)})
items=dict(home['items'])
delta={}
for key,target in targets.items():
    before=items.get(str(key),0)
    if before<target:
        items[str(key)]=target
        delta[str(key)]=dict(before=before,added=target-before,after=target)
raw=original[vill]
off=raw.index('"items":{')+len('"items":')
previous,end=json.JSONDecoder().raw_decode(raw,off)
assert previous==home['items']
copy={**original,vill:raw[:off]+json.dumps(items,separators=(',',':'))+raw[end:]}
assert roundtrip(copy)==(tasks,{**home,'items':items})
output.mkdir(exist_ok=True)
path=output/'preferences.json'
if not path.exists():
    publish(path,copy)
assert read(path)==copy
report=dict(parent=expected,sha256=digest(path),onlyChanged='village.items',delta=delta)
index=Path(__file__).with_name('assistance.json')
if not index.exists():
    index.write_text(json.dumps(report,indent=2)+'\n')
assert read(index)==report
print(report['sha256'],len(delta))
