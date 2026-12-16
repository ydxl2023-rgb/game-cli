"""Create only a detached inventory of owned heroes, retaining the pending draw."""
import json
from pathlib import Path
from route055 import BASE, read, digest, config, ready, roundtrip, publish, current
from late import vill

parent=BASE/'Continuous/MW055-R6/20261216-123023-696c3ad5'
path=parent/'checkpoints/00089.json'
expected='35f4c96065a0d76bf839418c295b0b92dac5f29ab630fa3a7d369279c8173863'
assert __debug__ and digest(path)==expected
restore=read(parent/'restoration.json')
assert restore['exactTyped'] and restore['exactNamespace'] and not restore['backupActive']
source=read(path)
task,v=roundtrip(source)
r=v['recruit']
assert current(task,62113)['status']==0 and r['pendingCall']==137
assert r['pendingCallReceipt']=='f97fec962e534ac485180640bddb4064'
old=r['heroes']
extra=[145,152]
assert set(extra)<=ready & {a['HeroID'] for a in config('RecruitCallPool').values()}
assert not set(extra)&set(old+[v['heroId']])
raw=source[vill]
i=raw.index('"heroes":[',raw.index('"recruit":{'))+len('"heroes":')
previous,end=json.JSONDecoder().raw_decode(raw,i)
assert previous==old
copy={**source,vill:raw[:i]+json.dumps(old+extra,separators=(',',':'))+raw[end:]}
assert roundtrip(copy)==(task,{**v,'recruit':{**r,'heroes':old+extra}})
out=BASE/'Continuous/MW055-assist7/roster/preferences.json'
out.parent.mkdir(parents=True,exist_ok=True)
if not out.exists(): publish(out,copy)
assert read(out)==copy
report=dict(parent=expected,sha256=digest(out),onlyChanged='village.recruit.heroes',added=extra)
index=Path(__file__).with_name('roster7.json')
if not index.exists(): index.write_text(json.dumps(report,indent=2)+'\n')
assert read(index)==report
print(report)
