"""Trace the R5 branch back to the last campaign checkpoint, including both assistance deltas."""
from pathlib import Path
import hashlib, json
base=Path(__file__).resolve().parents[4] / "client/Library/GameCLI"
p=base/"Continuous/Plunder-R5Main/20261217-085710-a7bf465a/checkpoints/00283.json"
assert __debug__
h=lambda p:hashlib.sha256(p.read_bytes()).hexdigest()
read=lambda p:json.loads(p.read_bytes())
assert h(p) == "caa0e63ab090dc34386acbe8817dd87c454e0b9aa91810169b2fb5f1ba33c8a9"
while True:
    assert base in p.parents
    if p.name=="preferences.json":
        d=read(p.parent/"delta.json")
        src=Path(d["source"])
        assert base in src.parents and h(p)==d["sha256"] and h(src)==d["parent"]
        a,b=read(src),read(p)
        k="home.homeentity.village"
        av,bv=json.loads(a.pop(k)),json.loads(b.pop(k))
        ai,bi=av.pop("items"),bv.pop("items")
        assert a==b and av==bv
        for i,x in d["delta"].items():
            assert ai.get(i,0)==x["before"] and ai.get(i,0)+x["added"]==bi[i]==x["after"] and x["added"]>0
            ai[i]=bi[i]
        assert ai==bi
        print(p.parent.name,len(d["delta"]),h(p))
        p=src
        continue
    r=p.parents[1]
    if not r.parent.name.startswith("Plunder-"):
        assert r.parent.name == "Campaign-R2Main" and h(p) == "8bcc5da17a88672db13610b37537150711de4228d57423dc4db972e2e9bf45eb"
        print("prior",r.parent.name, p.name, h(p))
        break
    src=read(r/"source.json")
    prev=src["sha256"]
    for j,l in enumerate((r/"transactions.jsonl").read_text().splitlines(),1):
        tx=json.loads(l)
        assert Path(tx["path"]).parent == p.parent and prev==tx["parent"] and tx["sha256"]==h(Path(tx["path"]))
        prev=tx["sha256"]
        if Path(tx["path"])==p:break
    else:raise ValueError(p.name)
    print(r.parent.name,j,prev)
    p=Path(src["path"])
    assert base in p.parents and h(p)==src["sha256"]
