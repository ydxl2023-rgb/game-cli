"""Audit configured consumers and reconcile actual before/after arena archives independently."""
import csv
import json
import re
import sys
from collections import Counter
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from check import ROOT, exported, check

HERE = Path(__file__).resolve().parent
SYSTEMS = ROOT / "client/Assets/Scripts/Systems"
CORE = {1:4100, 2:4101, 5:4107, 10005:4112, 10006:4113, 10007:4114}


def write(name, records):
    with (HERE/name).open("w", encoding="utf-8-sig", newline="") as output:
        writer = csv.DictWriter(output, fieldnames=list(records[0]), lineterminator="\n")
        writer.writeheader()
        writer.writerows(records)


def consumers():
    attributes = exported("RelicAttribute")
    base = exported("BlacksmithAttribute")
    stats = exported("HeroStat")
    tokens = (SYSTEMS/"Battle/FightSkillEffectType.cs").read_text(encoding="utf-8")
    body = tokens.split("enum FightAttribute", 1)[1].split("}", 1)[0]
    kinds = {int(k):v for v,k in re.findall(r"(\w+)\s*=\s*(\d+)\b",body)}
    mechanics = (SYSTEMS/"Battle/FightResolver.Mechanics.cs").read_text(encoding="utf-8").splitlines()
    equipment = (SYSTEMS/"Blacksmith/BlacksmithEntity.cs").read_text(encoding="utf-8").splitlines()
    records = []
    for key, row in sorted(attributes.items()):
        effective = row["CommonID"] or key
        kind = row["TypeID"]
        check(base.get(effective,attributes.get(effective))["TypeID"],kind,key)
        check(kind in stats,True,("hero display",key))
        if kind in CORE:
            check(effective,CORE[kind],key)
            source, lines = "BlacksmithEntity.CalculateEquipment",equipment
            token = r"Bonus\("+str(effective)+r"\)"
        else:
            source, lines = "FightResolver.Mechanics",mechanics
            token = r"FightAttribute\."+kinds[kind]+r"\b"
        hits = [str(n) for n,line in enumerate(lines,1) if re.search(token,line.split("//")[0])]
        check(bool(hits),True,("missing consumer",key))
        records.append(dict(attribute=key,trade=row["Trade"],effective=effective,kind=kind,
            hero_stat=stats[kind]["ID"],consumer=source,expression=token.replace("\\","").removesuffix("b") if kind not in CORE else f"Bonus({effective})",
            lines="|".join(hits),evidence="static"))
    write("consumers.csv",records)
    print("Consumer references",len(records),"source attributes",len({x["kind"] for x in records}),"types")


def compare(folder):
    log = (folder/"arena-after.log").read_text(encoding="utf-8-sig")
    owned = set(map(int,re.search(r"owned=([\d,]+) draws=",log)[1].split(",")))
    fights = sorted([json.loads(p.read_bytes()) for p in folder.glob("arena-*.json")],
                    key=lambda row:int(row["attemptId"].split(":")[1]))
    before, after = fights
    members = []
    for report in fights:
        lane, = report["formation"]
        check(any(turn["actions"] for encounter in lane["encounters"] for turn in encounter["rounds"]),True,"arena actions")
        members.append({x["ownedHeroId"]:x for x in lane["members"]})
    check(members[0].keys(),members[1].keys(),"team")
    check(len(members[0]),5,"attacking owners")
    rows = []
    for table in ("RelicLevel", "RelicStar"):
        data = exported(table)
        rows.extend(data[key*1000] for key in owned)
    effects = exported("RelicSetEffect")
    for key, group in exported("RelicSet").items():
        if set(group["Members"]) <= owned:
            check(group["RequiredDay"],1,"only unconditional first-pool sets in arena comparison")
            rows.append(effects[key*1000])
    attributes = exported("RelicAttribute")
    trades = exported("BlacksmithHero")
    result = []
    for hero, old in members[0].items():
        new = members[1][hero]
        a,b = old["attributes"],new["attributes"]
        for field in ("heroId","level","star","skillIds","equipment","baseHealth","baseAttack","baseArmor"):
            check(a[field],b[field],(field,hero))
        trade = trades[hero]["Trade"]
        expected = Counter()
        for row in rows:
            for key,value in zip(row["AttributeIDs"],row["AttributeValues"],strict=True):
                attr = attributes[key]
                if attr["Trade"] in (999,trade):
                    expected[str(attr["CommonID"] or key)] += value
        diff = Counter(b["modifiers"])
        diff.subtract(a["modifiers"])
        check(diff,expected,hero)
        record = dict(hero=hero,trade=trade,opening=before["attemptId"],closing=after["attemptId"],
            modifier_changes="|".join(f"{k}={v}" for k,v in sorted(diff.items()) if v))
        for key in ("maxHealth","attack","armor","power"):
            record[key+"_before"] = old[key]
            record[key+"_after"] = new[key]
        result.append(record)
    write("arena.csv",result)
    print("Verified all modifier deltas for",len(result),"owners from",len(owned),"relics")


if __name__ == "__main__":
    consumers()
    if len(sys.argv)>1:
        compare(Path(sys.argv[1]))
