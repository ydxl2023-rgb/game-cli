"""Validate the decoded Mystic Realm graph and project the numeric Miniwow source tables."""
import argparse
import json
import importlib.util
from collections import Counter
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
spec = importlib.util.spec_from_file_location("manor_tables", ROOT / "tools/manor-resource-system/tables.py")
manor = importlib.util.module_from_spec(spec)
spec.loader.exec_module(manor)
source, fields, values, require = manor.source, manor.fields, manor.values, manor.require
BOOK = ROOT / "config/propMysticRealm.xlsx"
manor.BOOK = BOOK


def realm(name, size):
    rows = source("mysticrealm" + name)
    require(len(rows) == len(set(values(rows, "ID"))) == size, name, "size or duplicate")
    return rows


def index(rows, key="ID"):
    data = {row[key]: row for row in rows}
    require(len(data) == len(rows), "duplicate", key)
    return data


def weighted(rows, key="Weight", total=None):
    weights = values(rows, key)
    require(weights and min(weights) >= 0 and sum(weights) > 0, "invalid weights", rows)
    if total is not None:
        require(sum(weights) == total, "weight total", rows)
    return weights


def nodes(entries):
    return dict(NodeIds=[i["NodeId"]["value"] for i in entries], Weights=weighted(entries, total=10000))


def settings():
    g, = source("global")
    feature, = [x for x in source("featureunlock") if x["ID"]["value"] == 1074]
    gate, = feature["UnlockNeedCondition"]
    require(gate["Type"]["name"] == "ChapterTask" and gate["Value"] == 62701 and not feature["ShowPopup"],
            "secret realm gate")
    hunt, = [x for x in source("manorfunction") if x["ID"]["name"] == "Hunt"]
    require(hunt["Position"] and hunt["Feature"]["value"] == 0, "right list")
    return dict(ID=1, UnlockTaskID=gate["Value"], FeatureID=feature["ID"]["value"], FunctionID=hunt["ID"]["value"],
                APBadgeId=g["APBadgeId"], ApItemId=70070,
                **{k.removeprefix("MysticRealm"): v for k, v in g.items() if k.startswith("MysticRealm")})


def layouts():
    fixed = []
    for x in realm("fixlayout", 1129):
        grid = values(x["Node"], "value")
        require(len(grid) == 25 and grid.count(1) == grid.count(2) == 1 and set(grid) <= set(range(9)),
                "layout", x["ID"])
        fixed.append(dict(ID=x["ID"], Node=grid))
    random = [dict(ID=x["ID"], NodeNum=x["NodeNum"], **nodes(x["Nodes"])) for x in realm("randomlayout", 143)]
    require(all(0 < x["NodeNum"] <= 23 and x["NodeIds"] == [3, 6, 7, 8] for x in random), "random layout")
    return fixed, random


def scenes(main, fixed, resources):
    rows = []
    used = {1: set(), 2: set()}
    for x in realm("scene", 1000):
        effect = x["LayoutEffect"]
        kind = x["Type"]["value"]
        if kind == 1:
            require(effect["$type"].endswith(".MysticRealmFixLayout"), x["ID"])
            ids, weights = [effect["Id"]], [1]
        else:
            require(kind == 2 and effect["$type"].endswith(".MysticRealmTemplateLayout"), x["ID"])
            ids, weights = values(effect["Ids"], "LayoutId"), weighted(effect["Ids"])
            require(len(ids) == len(set(ids)) == 140, "template", x["ID"])
        used[kind].update(ids)
        require(x["ResourceId"] in resources and (x["BattleId"] == 0) == (x["BattleNeedPower"] is None),
                "scene references", x["ID"])
        rows.append(dict(**fields(x, "ID MainId Level"), Type=kind, LayoutIds=ids, Weights=weights,
                         **fields(x, "ResourceId BattleId"), BattleNeedPower=x["BattleNeedPower"] or 0))
    require(used[1] | used[2] == set(values(fixed, "ID")) and len(used[1]) == 300 and len(used[2]) == 829,
            "scene layouts")
    require(Counter(values(rows, "Type")) == {1: 300, 2: 700}, "scene types")
    require({(x["MainId"], x["Level"]) for x in rows} == {(m["ID"], l) for m in main for l in range(1, 11)},
            "scene coordinates")
    require({x["ResourceId"] for x in rows} == set(resources), "resource coverage")
    return rows


def resources(workers):
    rows = []
    for x in realm("resource", 1000):
        random, box, trap, spring, worker, empty = x["NodeData"]
        require([i["Type"]["value"] for i in x["NodeData"]] == [3, 5, 6, 7, 8, 0], "node order", x["ID"])
        loot = box["Items"]
        pool = worker["Workers"]
        reward = empty["Reward"]
        require(all(0 <= i["Min"] <= i["Max"] for i in (trap, spring, reward)), "bounds", x["ID"])
        require(set(values(pool, "WorkerId")) <= workers and min(values(loot, "Num")) > 0, "pool", x["ID"])
        rows.append(dict(ID=x["ID"], **nodes(random["Nodes"]), ItemIds=values(loot, "Id"),
                         Amounts=values(loot, "Num"), ItemWeights=weighted(loot), TrapMin=trap["Min"],
                         TrapMax=trap["Max"], SpringMin=spring["Min"], SpringMax=spring["Max"],
                         WorkerIds=values(pool, "WorkerId"), WorkerWeights=weighted(pool, total=10000),
                         BattleId=worker["BattleId"], EmptyItemId=reward["ItemID"],
                         EmptyMin=reward["Min"], EmptyMax=reward["Max"]))
    require(all(x["NodeIds"] == [5, 6, 7, 8] for x in rows), "random events")
    return rows


def tables():
    g = settings()
    main = [fields(x, "ID Name") for x in realm("main", 100)]
    require(values(main, "ID") == list(range(1, 101)), "difficulty order")
    fixed, random = layouts()
    workers = [fields(x, "ID Ap") for x in realm("worker", 21)]
    worker_ids = set(values(workers, "ID"))
    require(worker_ids == set(index(source("manorworkers"))) and min(values(workers, "Ap")) > 0, "roster")
    preview = []
    for x in realm("workerprobabilitypreview", 10):
        rates = x["Probability"]
        preview.append(dict(**fields(x, "ID MinDiff MaxDiff"), WorkerIds=values(rates, "WorkerID"),
                            Probabilities=weighted(rates, "Probability", 10000)))
    resources_by_id = index(resources(worker_ids))
    stages = scenes(main, fixed, resources_by_id)
    for stage in stages:
        resource = resources_by_id[stage["ResourceId"]]
        band, = [p for p in preview if p["MinDiff"] <= stage["MainId"] <= p["MaxDiff"]]
        require(sorted(zip(resource["WorkerIds"], resource["WorkerWeights"])) ==
                sorted(zip(band["WorkerIds"], band["Probabilities"])), "worker preview", stage["ID"])
    choices = []
    for x in realm("choice", 300):
        row = fields(x, "ID Title Desc")
        require(len(x["Choice"]) == 3, "choice", x["ID"])
        for i, option in enumerate(x["Choice"], 1):
            row[f"Name{i}"] = option["Name"]
            row[f"Result{i}"] = option["ResultDesc"]
        row["Values"] = [option["Value"]["value"] for option in x["Choice"]]
        require(set(row["Values"]) <= {5, 6, 7, 8}, "choice events", x["ID"])
        choices.append(row)
    required = {g["TicketId"], g["APBadgeId"], g["ApItemId"]}
    for row in resources_by_id.values():
        required.update(row["ItemIds"] + [row["EmptyItemId"]])
    item = index(source("item"), "Id")
    lang = {x["ID"]: x["SimpleChinese"] for x in source("language")}
    catalog = [dict(ID=k, Name=lang.get(item[k]["Name"], item[k]["Name"]), Icon=item[k]["Icon"],
                    SmallIcon=item[k]["SmallIcon"], Quality=item[k]["Quality"]["value"]) for k in sorted(required)]
    battles = index(source("battle"))
    ids = set(values(resources_by_id.values(), "BattleId")) | (set(values(stages, "BattleId")) - {0})
    require(len(ids) == 400 and all(battles[k]["Scene"] == "map_11" for k in ids), "battle dependencies")
    battle = [dict(ID=k, RecommendPower=battles[k]["RecommendPower"], Name=battles[k]["BattleName"]) for k in sorted(ids)]
    return dict(MysticRealmGlobal=[g], MysticRealmMain=main, MysticRealmScene=stages, MysticRealmFixLayout=fixed,
                MysticRealmRandomLayout=random, MysticRealmResource=list(resources_by_id.values()),
                MysticRealmChoice=choices, MysticRealmWorker=workers, MysticRealmWorkerPreview=preview,
                MysticRealmItem=catalog, MysticRealmBattle=battle)


def verify(data, output, installed):
    def read(name):
        path = output / "json" / (name + "Config.bytes")
        config = json.loads(path.read_bytes())
        require(config["name"] == name[0].lower() + name[1:] + "Config", name, "binding")
        return config["data"]

    language = read("Language")
    for name, rows in data.items():
        result = read(name)
        code = output / "csharp/client" / (name + "Config.cs")
        field = name[0].lower() + name[1:] + "Config"
        require(f"public static readonly IReadOnlyDictionary<int, {name}> {field};" in code.read_text(encoding="utf-8-sig"),
                name, "field")
        require(len(result) == len(rows), name, "count")
        for row in rows:
            actual = result[str(row["ID"])]
            require(actual.keys() == row.keys(), name, "fields")
            for key, expected in row.items():
                value = actual[key]
                if isinstance(expected, str) and value != expected:
                    value = language.get(value, value)
                require(value == expected, name, row["ID"], key, value, expected)
        if installed:
            for src, folder in [(code, "Scripts/Config/client"), (output / "json" / (name+"Config.bytes"), "Data/Jsons/Excels")]:
                require(src.read_bytes() == (ROOT / "client/Assets" / folder / src.name).read_bytes(), "install", name)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    mode = parser.add_mutually_exclusive_group(required=True)
    mode.add_argument("--dry-run", action="store_true")
    mode.add_argument("--build", action="store_true")
    mode.add_argument("--verify", type=Path)
    parser.add_argument("--installed", action="store_true")
    args = parser.parse_args()
    data = tables()
    if args.verify:
        verify(data, args.verify, args.installed)
    else:
        manor.workbook(data, args.build)
    print({name: len(rows) for name, rows in data.items()})
