"""Build and verify a non-destructive propFight append plan for all Mystic Realm stages."""
import argparse
import inspect
import json
import shutil
import struct
import sys
import tempfile
from pathlib import Path

from openpyxl import Workbook
from fight import ROOT, OUT, inputs, exported, monster_speed, original

sys.path.insert(0, str(ROOT/"tools/statue-system/config"))
import prepare as provider

BOOK = ROOT/"config/propFight.xlsx"


def generate():
    stages, groups, monsters = inputs()
    attributes = original("attribute")
    native = json.loads((OUT/"bindings.json").read_bytes())
    heights = {x["id"]: x["displayHeight"] for x in native["models"]}
    assert set(heights) == set(monsters) and min(heights.values()) > 0
    rows = {k: [] for k in ("FightRule", "FightLane", "FightWave", "FightModel", "FightModelSkill")}
    base = {k: exported(k) for k in rows}
    plays = exported("FightPlay")
    for k, b in stages.items():
        assert not b["Reward"] and b["BattleDrop"] is None and not b["BossMonster"] and b["Scene"] == "map_11"
        assert b["PassedNeedWinTeamNum"] == 0 and len(b["WaveRule"]) == 5
        rule = dict(base["FightRule"][201002], ID=k, WinsNeeded=3)
        assert rule["RoomPath"] == "Assets/Data/Scenes/FirstBattle/map_11.prefab" and not rule["RewardItemIDs"]
        rows["FightRule"].append(rule)
        for lane in range(1, 4):
            rows["FightLane"].append(dict(base["FightLane"][20100200+lane], ID=k*100+lane, StageID=k, DisplayOrder=lane))
        normal, = b["NormalMonsterGroup"]
        elite, = b["EliteMonsterGroup"]
        for i, wave in enumerate(b["WaveRule"], 1):
            assert i == wave["Wave"] and 1 <= wave["Rule"]["value"] <= 3
            assert 0 < wave["Num"]["Min"] <= wave["Num"]["Max"] <= 5
            row = dict(base["FightWave"][20100200+i], ID=k*100+i, StageID=k, Wave=i,
                       MinCount=wave["Num"]["Min"], MaxCount=wave["Num"]["Max"], WaveRule=wave["Rule"]["value"],
                       NormalMonsters=[m["Id"] for m in groups[normal]], NormalWeights=[m["Num"] for m in groups[normal]],
                       EliteMonsters=[m["Id"] for m in groups[elite]], EliteWeights=[m["Num"] for m in groups[elite]])
            rows["FightWave"].append(row)
    for k, x in monsters.items():
        assert x["AttackPlayId"] in plays and x["MonsterQuality"]["name"] in ("Normal", "Elite")
        stats = {r["AttributeID"]: r["Min"] for r in x["BaseAttributeRange"]}
        assert all(r["Min"] == r["Max"] for r in x["BaseAttributeRange"])
        rows["FightModel"].append(dict(base["FightModel"][30085], ID=k, AttackPlayID=x["AttackPlayId"],
              Level=x["MonsterLevel"], Column=x["Column"], DisplayHeight=heights[k],
              IsElite=x["MonsterQuality"]["name"] == "Elite", IsBoss=False, EnemyHealth=stats[4101],
              EnemyArmor=stats[4107], EnemyAttack=stats[4100], Gold=x["Gold"], Speed=monster_speed(x, attributes)))
        rows["FightModelSkill"].append(dict(base["FightModelSkill"][30085], ID=k))
    for name, batch in rows.items():
        assert len({r["ID"] for r in batch}) == len(batch), name
    print({k:len(v) for k,v in rows.items()})
    return rows


def stage(rows, apply):
    before = provider.digest(BOOK)
    work = Path(tempfile.mkdtemp(dir=OUT, prefix="FightTables"))
    print(work, flush=True)
    shutil.copyfile(BOOK, work/BOOK.name)
    schema = Workbook()
    schema.remove(schema.active)
    sheets = {}
    expected = {}
    for name, batch in rows.items():
        old = provider.read(BOOK, name)
        page = schema.create_sheet(name)
        for header in old[:3]:
            page.append(header)
        existing = {r[0]:r for r in old[3:]}
        assert len(existing) == len(old)-3, name
        new = []
        for row in batch:
            assert set(old[1]) == set(row), (name, old[1], row)
            cells = {key:provider.encode(row[key]) for key in old[1]}
            if row["ID"] in existing:
                assert tuple(cells.values()) == existing[row["ID"]], (name, row["ID"])
            else:
                new.append(cells)
        if new:
            expected[name] = old + [tuple(r.values()) for r in new]
            sheets[name] = dict(file=BOOK.name, replace=True, rows=new)
    if not sheets:
        return
    schema.save(work/"schema.xlsx")
    (work/"plan.json").write_text(json.dumps(dict(sheets=sheets)), encoding="utf8")
    # Retain the provider's native insert/dry-run for every row. Append the resulting
    # batches after the existing rows instead of replacing other systems' data.
    host = Path(provider.__file__).with_name("Provider.cs")
    code = host.read_text().replace('table.Elements(ns + "row").Skip(3).Remove();',
                                  'int start = table.Elements(ns + "row").Count() + 1;')
    code = code.replace("int first = 4 + 32 * index;", "int first = start + 32 * index;")
    assert 'int start =' in code and 'int first = start' in code
    (work/"Append.cs").write_text(code)
    scope = dict(vars(provider))
    exec(inspect.getsource(provider.run_provider).replace('Path(__file__).with_name("Provider.cs")',
         'work/"Append.cs"'), scope)
    scope["run_provider"](work)
    for name, complete in expected.items():
        actual = provider.read(work/BOOK.name, name)
        for i, (a,b) in enumerate(zip(actual, complete, strict=True), 1):
            assert a == b, (name, i, a, b)
    assert provider.digest(BOOK) == before, "propFight changed during staging"
    if apply:
        shutil.copyfile(work/BOOK.name, BOOK)
    print("Verified staged append", provider.digest(work/BOOK.name), "applied", apply)


def verify(rows):
    for name, batch in rows.items():
        stored = exported(name)
        for row in batch:
            actual = stored[row["ID"]]
            for key, expected in row.items():
                value = actual[key]
                if isinstance(expected, float):
                    assert struct.pack("<f", value) == struct.pack("<f", expected), (name, key, row["ID"])
                else:
                    assert value == expected, (name, key, row["ID"])


if __name__ == "__main__":
    assert __debug__
    parser = argparse.ArgumentParser(description=__doc__)
    mode = parser.add_mutually_exclusive_group(required=True)
    for key in ("plan", "stage", "apply", "verify"):
        mode.add_argument("--"+key, action="store_true")
    args = parser.parse_args()
    rows = generate()
    if args.verify:
        verify(rows)
    elif args.plan:
        plan = dict(sheets=[dict(file=BOOK.name, sheet=k, fields=[], rows=v) for k,v in rows.items()])
        (OUT/"fight-plan.json").write_text(json.dumps(plan), encoding="utf8")
    else:
        stage(rows, args.apply)
