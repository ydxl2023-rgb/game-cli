"""Audit direct combat references in deployed JSON and record inherited missing targets."""
import json
import sys
from collections import defaultdict
from pathlib import Path

root = Path(sys.argv[1])
tables = {p.stem[:-6]:json.loads(p.read_text("utf8"))["data"] for p in root.glob("*Config.bytes")}
missing = defaultdict(list)
counts = defaultdict(int)

def check(table, row, field, target, ids):
    kind = f"{table}.{field} -> {target}"
    for value in ids:
        counts[kind] += 1
        if str(value) not in tables[target]:
            missing[kind].append([row["ID"], value])

for r in tables["Character"].values():
    for field, target in (("Skills","Skill"),("SkillList","Skill"),("Equips","Item")):
        check("Character",r,field,target,r[field] or [])
    if r["Talents"]:
        slots = json.loads(r["Talents"])
        check("Character",r,"Talents","Talent",slots.values() if isinstance(slots,dict) else slots)
    check("Character",r,"Attr+1","Attr",[r["Attr"]+1])
    if r["AttrFactor"]:
        check("Character",r,"AttrFactor","AttrFactor",[r["AttrFactor"]])
for table, field, target in (("Chapter","Levels","Level"),("Copy","ChapterId","Chapter"),("Level","SceneID","Scene"),("PlayMode","Chapters","Chapter"),("SkillAttr","GroupId","Skill")):
    for r in tables[table].values():
        ids = r[field]
        check(table,r,field,target,ids if isinstance(ids,list) else [ids])
print(json.dumps({"checked":counts,"missing":missing},indent=2))

