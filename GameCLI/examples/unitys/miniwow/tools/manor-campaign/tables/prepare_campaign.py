"""Validate the campaign source graph and populate its Excel workbook via UnityCLI."""
import argparse
from collections import Counter
import importlib.util
import json
from pathlib import Path
import shutil
import sys
import tempfile

from openpyxl import Workbook, load_workbook
from openpyxl.utils import get_column_letter

ROOT = Path(__file__).resolve().parents[3]
BOOK = ROOT / "config/propManorCampaign.xlsx"
spec = importlib.util.spec_from_file_location("mystic_tables", ROOT / "tools/manor-mystic-realm/tables.py")
mystic = importlib.util.module_from_spec(spec)
spec.loader.exec_module(mystic)
source, fields, require, values = mystic.source, mystic.fields, mystic.require, mystic.values
sys.path.insert(0, str(ROOT / "tools/statue-system/config"))
from prepare import add_schema, digest, encode, read, run_provider


def local_battle():
    book = load_workbook(ROOT / "config/propFight.xlsx", read_only=True)

    def record(sheet, key):
        page = book[sheet]
        page.reset_dimensions()
        rows = page.iter_rows(min_row=2, values_only=True)
        header = next(rows)
        next(rows)
        row = next(r for r in rows if r[0] == key)
        return dict(zip(header, row))

    try:
        rule = record("FightRule", 201001)
        require((rule["Version"], rule["OrderVersion"]) == (4, 5), "shared battle rule")
        wave = record("FightWave", 1)
        upper = list(map(int, wave["Monsters"].strip("{}").split(",")))
        middle = list(map(int, wave["MiddleMonsters"].strip("{}").split(",")))
        enemies = upper + [middle[0], middle[-1]]
        for model in set(enemies):
            require(record("FightModel", model)["AttackPlayID"] > 0, "attack play", model)
        return dict(FightRuleID=rule["ID"], TeamSize=5, WaveMonsters=enemies, ActionGap=record("FightLane", 1)["ActionGap"])
    finally:
        book.close()


def campaign():
    g, = source("manorglobal")
    settings = dict(ID=1, **fields(g, "InitManorBattleID BattlePlayerNum BattleWaitTime BattleMaxRound "
                                    "BattleHelpTimesLimit BattleRecordLimit BattleLevelRankMinReq "
                                    "BattleCardRate BattleCardLimit PowerCard WarCard"), **local_battle())
    rows = source("manorbattle")
    require(values(rows, "ID") == list(range(1, 501)), "source order")
    require(settings["InitManorBattleID"] == rows[0]["ID"], "initial stage")
    levels = source("manorlv")
    require(set(values(levels, "BossLevelLimit")) - {0} <= set(values(rows, "ID")), "manor upgrade gate")
    require(Counter(values(rows, "Type")) == {0: 400, 1: 100}, "stage types")
    require(Counter(values(rows, "Pop")) == {0: 450, 1: 46, 2: 4}, "population")
    stages = []
    reward_ids, attribute_ids = set(), set()
    last_limit = 0
    for x in rows:
        key, limit = x["ID"], x["MaxWarLevelID"]
        require(key <= limit <= len(rows) and limit >= last_limit, "display limit", key)
        if last_limit != limit:
            print(f"{key}: list cap {limit}")
        last_limit = limit
        # Excel numeric cells reach e2cs through NumericCellValue (double).
        require(all(type(x[f]) is int for f in ("CombatPower", "RecommendPower")), "integer power", key)
        require(0 < x["CombatPower"] <= x["RecommendPower"] < 2**53, "power", key)
        require(x["Kill"] > 0 and x["Name"] and x["Map"], "stage", key)
        rewards, attrs = x["RewardItem"], x["Attribute"]
        require(len(rewards) == 3 and min(values(rewards, "Num")) > 0, "rewards", key)
        require(len(attrs) == 1 and attrs[0]["AttributeValue"] > 0, "attribute", key)
        stage = dict(**fields(x, "ID ShortName Name Type Pop CombatPower RecommendPower Kill Map MaxWarLevelID"),
                     RewardItemIDs=values(rewards, "Id"), RewardAmounts=values(rewards, "Num"),
                     AttributeIDs=values(attrs, "AttributeID"), AttributeValues=values(attrs, "AttributeValue"))
        reward_ids.update(stage["RewardItemIDs"])
        attribute_ids.update(stage["AttributeIDs"])
        stages.append(stage)

    language = {r["ID"]: r["SimpleChinese"] for r in source("language")}
    attributes = mystic.index(source("attribute"))
    totals = {r["ID"]["value"]: r for r in source("totalattribute")}
    buffs = []
    for key in sorted(attribute_ids):
        attr = attributes[key]
        kind = attr["AttributeType"]["value"]
        total = totals[kind]
        require(attr["Trade"]["name"] == "Common" and attr["AttributePlayType"]["name"] == "Produce",
                "unexpected attribute domain", key)
        buffs.append(dict(ID=key, AttributeType=kind, Name=language.get(total["Name"], total["Name"]),
                          DataType=total["DataType"]["value"]))

    items = mystic.index(source("item"), "Id")
    workers = mystic.index(source("manorworkers"))
    catalog = []
    for key in sorted(reward_ids | {g["PowerCard"], g["WarCard"]}):
        item = items[key]
        effect = item["UseEffect"]
        worker = effect.get("WorkerId", 0)
        if item["AutoUse"]:
            require(effect["$type"].endswith(".ManorWorkerEffect") and worker in workers, "worker effect", key)
        else:
            require(effect["$type"].endswith(".NoEffect"), "unmapped effect", key)
        catalog.append(dict(ID=key, Name=language.get(item["Name"], item["Name"]), Icon=item["Icon"],
                            SmallIcon=item["SmallIcon"], Quality=item["Quality"]["value"],
                            AutoUse=int(item["AutoUse"]), WorkerID=worker))
    for stage in stages:
        for key, count in zip(stage["RewardItemIDs"], stage["RewardAmounts"], strict=True):
            if items[key]["AutoUse"]:
                worker = workers[items[key]["UseEffect"]["WorkerId"]]
                require(worker["PersonNum"] * count <= stage["Pop"], "worker population", stage["ID"])
    return dict(ManorCampaignGlobal=[settings], ManorCampaign=stages,
                ManorCampaignItem=catalog, ManorCampaignAttribute=buffs)


def check_book(path, schema, sheets):
    for name, plan in sheets.items():
        actual = read(path, name)
        require(actual[:3] == list(schema[name].values), "schema", name)
        for row, (expected, found) in enumerate(zip(plan["rows"], actual[3:], strict=True), 4):
            normalized = tuple("" if v is None else v for v in found)
            require(tuple(expected.values()) == normalized, name, row, expected, found)


def workbook(data, build):
    before = digest(BOOK)
    schema = Workbook()
    schema.remove(schema.active)
    sheets = {}
    for name, rows in data.items():
        add_schema(schema, name, [{k: int(v) if isinstance(v, float) else v for k, v in rows[0].items()}])
        page = schema[name]
        for col, field in enumerate(rows[0], 1):
            if field in ("CombatPower", "RecommendPower"):
                page.cell(3, col).value = "long"
            if isinstance(rows[0][field], float):
                page.cell(3, col).value = "float"
            page.column_dimensions[get_column_letter(col)].width = max(len(field) + 3, 18)
        sheets[name] = dict(file=BOOK.name, replace=True, rows=[{k: encode(v) for k, v in r.items()} for r in rows])
    if not build:
        if before:
            check_book(BOOK, schema, sheets)
        return
    work = Path(tempfile.mkdtemp(dir=ROOT / "client/Library/GameCLI", prefix="CampaignTables"))
    print(work, flush=True)
    schema.save(work / "schema.xlsx")
    shutil.copyfile(work / "schema.xlsx", work / BOOK.name)
    (work / "plan.json").write_text(json.dumps(dict(sheets=sheets), ensure_ascii=False), encoding="utf8")
    run_provider(work)
    check_book(work / BOOK.name, schema, sheets)
    require(before == digest(BOOK), "concurrent edit")
    if before:
        shutil.copyfile(BOOK, work / "original.xlsx")
    shutil.copyfile(work / BOOK.name, BOOK)
    check_book(BOOK, schema, sheets)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    mode = parser.add_mutually_exclusive_group(required=True)
    mode.add_argument("--dry-run", action="store_true")
    mode.add_argument("--build", action="store_true")
    mode.add_argument("--verify", type=Path)
    parser.add_argument("--installed", action="store_true")
    args = parser.parse_args()
    data = campaign()
    workbook(data, args.build)
    if args.verify:
        mystic.verify(data, args.verify, args.installed)
        code = (args.verify / "csharp/client/ManorCampaignConfig.cs").read_text(encoding="utf-8-sig")
        for field in ("CombatPower", "RecommendPower"):
            require(f"public long {field} " in code, "long power field", field)
    print({name: len(rows) for name, rows in data.items()}, digest(BOOK))
