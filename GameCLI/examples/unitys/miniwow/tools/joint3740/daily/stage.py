"""Copy historical checkpoints with date-only translation; no progression writes."""
from pathlib import Path
import sys, json, re, time
tools=Path(__file__).resolve().parents[2]
sys.path.insert(0,str(tools/"save-db"))
import save_db as store
root=tools.parent/"client/Library/GameCLI"
out=Path(sys.argv[1]).resolve()
if not __debug__ or out.parent!=root.resolve()/"Joint3740Daily" or not re.fullmatch("[a-f0-9]{32}",out.name):
    raise ValueError(out)
day=(int(time.time())+8*3600)//86400
first=("screen-cover/20261215-091838-0607abc3","00001","a882d4f3e24d122db5e375b104c0538cda49da35d024211bed393f9cee4318c8")
later=("Joint057-R1reward/20261218-105007-f4eda012","00001","4c08be2b373468a8f9e1e44922780d3a3fa0ae2856067b0ce2b3c575df6ae9dc")
last=("Joint057-R3end/20261218-105636-d352a76a","00007","d6a17bc64c9a7fe849925c1d4153208052aa1338fcd70b63f15f3a4b732d9186")
for name,(run,key,digest) in dict(first=first,later=later,last=last,midnight=last,second=first).items():
    folder=root/"Continuous"/run
    proof=json.loads((folder/"restoration.json").read_bytes())
    assert proof["exactNamespace"] and proof["exactTyped"] and not proof["backupActive"]
    path=folder/"checkpoints"/(key+".json")
    evidence=store.stage(path,out/name,digest)
    f=out/name/"home.homeentity.village.json"
    raw=f.read_bytes().decode()
    d=json.loads(raw)
    shift=day-d["daily"]["day"]-int(name in ("midnight","second"))
    changes={}
    for ref,field in ((d,"createdDay"),(d["daily"],"day")):
        old=ref[field]
        new=old+shift
        anchor='"daily":{' if field=="day" else ""
        item=anchor+f'"{field}":{old}'
        assert raw.count(item)==1
        raw=raw.replace(item,anchor+f'"{field}":{new}')
        ref[field]=new
        changes[("daily." if anchor else "")+field]=[old,new]
    assert json.loads(raw)==d
    f.write_bytes(raw.encode())
    evidence.update(changes=changes,source=str(path),staged=store.digest(f))
    (out/(name+"-source.json")).write_text(json.dumps(evidence,indent=2))
for name,run,key,sha in (
    ("gather","Joint057-dev/20261218-104014-c98e01d8","00005","a1e843b7ba53780b48dc8f19fbc4b03382fa98fe241be4550d62e71942c96051"),
    ("cheer","Joint057-R3end/20261218-105636-d352a76a","00003","24e69a491204782061d5f8d872a0eb7d2ad457d885c97ff1974a01097909726c"),
    ("draw","Joint057-dev/20261218-104014-c98e01d8","00007","482e5a3d005295fd7ced291f3852c37829a5cc26e0d6230e781e3db380319628")):
    folder=root/"Continuous"/run
    proof=json.loads((folder/"restoration.json").read_bytes())
    assert proof["exactNamespace"] and proof["exactTyped"] and not proof["backupActive"]
    path=folder/"checkpoints"/(key+".json")
    evidence=store.stage(path,out/name,sha)
    f=out/name/"home.homeentity.village.json"
    changes={}
    if name=="draw":
        raw=f.read_bytes().decode()
        d=json.loads(raw)
        old=d["daily"]["day"]
        anchor='"daily":{"day":'
        assert raw.count(anchor+str(old))==1
        raw=raw.replace(anchor+str(old),anchor+str(day))
        d["daily"]["day"]=day
        changes["daily.day"]=[old,day]
        assert json.loads(raw)==d
        f.write_bytes(raw.encode())
    evidence.update(changes=changes,source=str(path),staged=store.digest(f))
    (out/(name+"-source.json")).write_text(json.dumps(evidence,indent=2))
