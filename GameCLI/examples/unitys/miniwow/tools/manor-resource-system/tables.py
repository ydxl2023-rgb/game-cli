"""Project the decoded Manor and Aura records onto the Miniwow e2cs workbook."""
import argparse
import json
import math
import shutil
import sys
import tempfile
from pathlib import Path

from openpyxl import Workbook
from openpyxl.styles import Font, PatternFill
from openpyxl.utils import get_column_letter

ROOT = Path(__file__).resolve().parents[2]
BOOK = ROOT / "config/propManor.xlsx"
SOURCE = ROOT / "research/config-study/tables"


def source(name):
    return json.loads((SOURCE / ("tb" + name + ".json")).read_text(encoding="utf-8-sig"))


def require(valid, *details):
    if not valid:
        raise ValueError(details)


def fields(row, names):
    return {k: row[k] for k in names.split()}


def values(rows, key):
    return [row[key] for row in rows]


def price(cost):
    return dict(NeedItemIDs=values(cost, "Id"), NeedAmounts=values(cost, "Num"))


def settings():
    g, = source("manorglobal")
    features = {f["ID"]["value"]: f for f in source("featureunlock")}
    gates = {}
    for key in (1058, 1022):
        condition, = features[key]["UnlockNeedCondition"]
        require(condition["Type"]["name"] == "ChapterTask", "feature gate", key)
        gates[key] = condition["Value"]
    init = g["InitManorResource"]
    require(len(init) == g["ResMax"], "initial points")
    buy = g["BuyWokerNumCost"]
    fatigue = g["FatigueItem"]
    return dict(ID=1, UnlockTaskID=gates[1058], AuraUnlockTaskID=gates[1022],
                **fields(g, "ResMax ResProtect RefreshItem RefreshCostA RefreshItemPrice FreeRefreshInterval "
                         "StopRefreshOfflineTime Resources LvResources Fatigue ResAutoRefresh DefaultWorkerTemplate "
                         "MaxPullSpeedParameter SpeedMax SpeedMin CarryResourceTrapTime WorkerDefaultMaxLevel "
                         "CancelMinNumOfWorker TalentBaseCoe InitWorkerNum WokerExpItem EqualPowerSpeed"),
                StoneOutputLvLimit=g["StoneOutputLvLimit"],
                StoneThresholds=values(g["StoneOutputRange"], "Min"), StoneRates=values(g["StoneOutputRange"], "Max"),
                StoneType=next(r["Type"]["value"] for r in source("manorresource") if r["Type"]["name"]=="Stone"),
                WoodItems=sorted({d["ItemID"] for r in source("manorresource") if r["Type"]["name"]=="Stone"
                                  for d in r["DropItemNum"]}),
                InitResourceIDs=values(init, "ID"), InitPositions=values(init, "Postion"),
                FatigueThresholds=values(g["FatigueRange"], "Id"), FatigueRates=values(g["FatigueRange"], "Num"),
                BuyItemIDs=values(buy, "ItemID"), BuyCosts=values(buy, "Cost"), BuyAdds=values(buy, "Add"),
                FatigueItemID=fatigue["ItemID"], FatigueCost=fatigue["Cost"], FatigueAdd=fatigue["Add"],
                **fields(source("global")[0], "AuraAttrs AuraTotalResources AuraShowResources"))


def resources():
    rows = []
    types = {}
    for row in source("manorresource"):
        drops = row["DropItemNum"]
        require(drops and all(0 <= d["Min"] <= d["Max"] for d in drops), "drop bounds", row["ID"])
        kind = row["Type"]
        types[kind["name"]] = kind["value"]
        rows.append(dict(**fields(row, "ID Name Desc Icon Level HelpCombatPower SpeedWeight MaxWorkerCount"),
                         Type=kind["value"], Quality=row["Quality"]["value"], DropItemIDs=values(drops, "ItemID"),
                         DropMins=values(drops, "Min"), DropMaxs=values(drops, "Max")))
    levels = []
    available = {(row["Type"], row["Level"]) for row in rows}
    for row in source("manorlv"):
        limits = row["ResourceLimitLevel"]
        require(all((types[key], limit["MaxLv"]) in available for key, limit in limits.items()),
                "level reference", row["ID"])
        special = row["SuperCardResource"]
        levels.append(dict(**fields(row, "ID BuyWokerLimit BossLevelLimit WorkerMaxLv SuperCard"),
                           TalentLimit=float(row["TalentLimit"]), **price(row["NeedItem"]),
                           NeedItem2ID=row["NeedItem2"]["Id"], NeedAmount2=row["NeedItem2"]["Num"],
                           ResourceTypes=[types[key] for key in limits], MaxLevels=values(limits.values(), "MaxLv"),
                           Weights=values(limits.values(), "Weight"), SuperResourceIDs=values(special, "ID"),
                           SuperWeights=values(special, "Weight")))
    return rows, levels


def workers():
    rows = []
    for row in source("manorworkers"):
        offset = row["ModelOffset"]
        talent = row["TalentInitRanges"]
        reward, = row["UnLockReward"]
        rows.append(dict(**fields(row, "ID Name Icon Head Model ModelScale VerticalPivot PersonNum Desc"),
                         Quality=row["Quality"]["value"], HelpCoe=float(row["HelpCoe"]),
                         ModelOffset=[offset["X"], offset["Y"]] if offset else [],
                         TalentMin=float(talent["Min"]), TalentMax=float(talent["Max"]),
                         RewardItemID=reward["Id"], RewardAmount=reward["Num"]))
    quality = []
    for row in source("manorworkerquality"):
        quality.append(dict(ID=row["Quality"]["value"],
                            **fields(row, "Name UpCoeA UpCoeB UpCoeC HelpCoeA HelpCoeB HelpCoeC "
                                     "UpgradeCeoA UpgradeCoeB BaseExp BaseCoe BottomCoe"),
                            TopCoe=float(row["TopCoe"]), ShowCoe=float(row["ShowCoe"]),
                            BreakItemID=row["BreakExp"]["Id"], BreakAmount=row["BreakExp"]["Num"]))
    fetters = [fields(row, "ID Name WorkerId EffectType EffectCoeA Desc") for row in source("manorworkerfetter")]
    require({i for f in fetters for i in f["WorkerId"]} <= set(values(rows, "ID")), "worker references")
    require(set(values(rows, "Quality")) <= set(values(quality, "ID")), "worker qualities")
    return rows, quality, fetters


def auras(order):
    definitions = {x["ID"]: x for x in source("attribute")}
    totals = dict.fromkeys(order, 0)
    rows = []
    for level, row in enumerate(source("aura")):
        condition = row["UnlockNeed"]
        require(level == row["ID"] and (not condition or condition["Type"]["name"] == "ManorLevel"),
                "aura level or unlock condition", row)
        attrs = row["AddAttribute"]
        ids = list(map(int, attrs))
        for key, value in zip(ids, attrs.values()):
            require(definitions[key]["Trade"]["value"] == 999, "trade-specific aura", key)
            totals[key] += value
        rows.append(dict(ID=level, **price(row["UpgradeNeed"]), UnlockLevel=condition["Value"] if condition else 0,
                         AttributeIDs=ids, AttributeValues=list(attrs.values()),
                         AttributeTypes=[definitions[i]["AttributeType"]["value"] for i in ids],
                         Trades=[definitions[i]["Trade"]["value"] for i in ids], Totals=list(totals.values())))
    require(len(rows) == 8991 and not rows[0]["AttributeIDs"], "aura range")
    return rows


def plunder():
    row, = source("manorglobal")
    ranges = [row["Stranger"+key] for key in ("First", "Second", "Third")]
    rates = sorted(row["RobLowDecay"]+row["RobHighBonus"], key=lambda v: v["Min"])
    shop = {r["Id"]: r for r in source("shop")}
    prices = dict(DiamondId=source("global")[0]["DiamondId"])
    for name in ("Kick", "Insert", "Power"):
        offer = row[name+"GoodId"]
        goods = shop[offer["Id"]]
        price, = goods["Price"]
        require(goods["Goods"]["Id"] == row[name+"Card"] and goods["Goods"]["Num"] == 1
                and not goods["Limit"] and price["Id"] == prices["DiamondId"]
                and offer["Price"] == price["Num"], name)
        prices[name+"Price"] = price["Num"]
    return dict(ID=1, **prices, **fields(row, "LootOpenLevelLimit StrangerRange SearchTimes TopEnemyQuantitativeLimitation "
                               "EnemyExpired RecordMax BattleCardRate BattleCardLimit HelpLimitTime ResHelpMax "
                               "HelperLimit KickCardProtect InsertCardProtect InsertNoProtectTime InsertCardRestLimit "
                               "KickCardRestLimit PowerCard KickCard InsertCard ResChallengeDuration ResChallengeDefaultPosition"),
                StrangerMins=values(ranges, "Min"), StrangerMaxs=values(ranges, "Max"),
                RobMins=values(rates, "Min"), RobMaxs=values(rates, "Max"), RobRates=values(rates, "Value"),
                NoDiffYieldTypes=values(row["NoDiffYieldTypes"], "value"))


def tables():
    g = settings()
    points, levels = resources()
    roster, quality, fetters = workers()
    aura = auras(g["AuraAttrs"])
    require(g["DefaultWorkerTemplate"] in values(roster, "ID"), "default worker")
    specials = {i for level in levels for i in level["SuperResourceIDs"]}
    require(specials.union(g["InitResourceIDs"]) <= set(values(points, "ID")), "resource references")
    require(max(values(levels, "BuyWokerLimit")) <= len(g["BuyCosts"]), "population costs")
    functions = [dict(ID=row["ID"]["value"], Name=row["Name"], Icon=row["Icon"], Feature=row["Feature"]["value"],
                      Position=int(row["Position"]), OnlySelf=int(row["OnlySelf"])) for row in source("manorfunction")]
    loot = {i for r in points for i in r["DropItemIDs"]}
    materials = {i for r in aura for i in r["NeedItemIDs"]}
    require(materials - loot == {70001}, "aura material source")
    require(set(g["AuraTotalResources"]) == materials & loot and
            set(g["AuraShowResources"]) <= materials, "aura resource bubble")
    used = loot | materials | set(g["Resources"] + g["LvResources"] + g["BuyItemIDs"])
    used.update([g["RefreshItem"], g["FatigueItemID"], g["WokerExpItem"]])
    used.update(i for r in levels for i in r["NeedItemIDs"] + [r["NeedItem2ID"], r["SuperCard"]])
    used.update(values(roster, "RewardItemID") + values(quality, "BreakItemID"))
    items = {i["Id"]: i for i in source("item")}
    language = {r["ID"]: r["SimpleChinese"] for r in source("language")}
    settings_row = plunder()
    used.update(settings_row[k] for k in ("PowerCard", "KickCard", "InsertCard"))
    catalog = []
    for key in sorted(used):
        item = items[key]
        desc = item.get("Desc", "")
        catalog.append(dict(ID=key, Description=language.get(desc, desc) if key in (83023,83024,83025) else "", Name=language.get(item["Name"], item["Name"]), Icon=item["Icon"],
                            SmallIcon=item["SmallIcon"], Quality=item["Quality"]["value"]))
    result = dict(ManorGlobal=[g], ManorLevel=levels, ManorResource=points, ManorWorker=roster,
                  ManorWorkerQuality=quality, ManorWorkerFetter=fetters, ManorFunction=functions,
                  ManorAura=aura, ManorItem=catalog, ManorPlunder=[settings_row])
    for name, rows in result.items():
        require(len(rows) == len(set(values(rows, "ID"))), name, "duplicate keys")
        for row in rows:
            require(all(type(value) == type(rows[0][key]) for key, value in row.items()), name, row)
    return result


def workbook(data, write):
    sys.path.insert(0, str(ROOT / "tools/statue-system/config"))
    from prepare import digest, encode, read, run_provider
    before = digest(BOOK)
    sheets = {}
    book = Workbook()
    book.remove(book.active)
    types = {int: "int", str: "string", float: "float", list: "List<int>"}
    for name, rows in data.items():
        sheet = book.create_sheet(name)
        sheet.append(list(rows[0]))
        sheet.append(list(rows[0]))
        sheet.append([types[type(value)] for value in rows[0].values()])
        sheets[name] = dict(file=BOOK.name, replace=True,
                            rows=[{k: encode(v) for k, v in row.items()} for row in rows])
        for cells in sheet[1:3]:
            for cell in cells:
                cell.font = Font(bold=True, color="FFFFFF")
                cell.fill = PatternFill("solid", fgColor="175C71" if cell.row != 2 else "153851")
        sheet.freeze_panes = "B4"
        for column, field in enumerate(rows[0], 1):
            sheet.column_dimensions[get_column_letter(column)].width = min(64, max(
                len(field) + 4, *(len(str(row[field])) + 2 for row in rows[:50])))
    if not write:
        return
    work = Path(tempfile.mkdtemp(dir=ROOT / "client/Library/GameCLI", prefix="ManorTables"))
    print(work, flush=True)
    book.save(work / "schema.xlsx")
    shutil.copyfile(work / "schema.xlsx", work / BOOK.name)
    (work / "plan.json").write_text(json.dumps(dict(sheets=sheets), ensure_ascii=False), encoding="utf8")
    run_provider(work)
    for name, plan in sheets.items():
        actual = read(work / BOOK.name, name)
        require(actual[:3] == list(book[name].values), name, "schema")
        for index, (expected, found) in enumerate(zip(plan["rows"], actual[3:], strict=True), 4):
            require(tuple(expected.values()) == found, name, index, expected, found)
    require(before == digest(BOOK), "source changed during generation")
    shutil.copyfile(work / BOOK.name, BOOK)


def verify(data, output, installed):
    def read(name):
        raw = (output / "json" / (name + "Config.bytes")).read_text(encoding="utf-8-sig")
        config = json.loads(raw)
        require(config["name"] == name[0].lower() + name[1:] + "Config", name, "binding")
        return config["data"]

    lang = read("Language")
    existing = read("BlacksmithAttribute")
    for row in data["ManorAura"]:
        for key, kind in zip(row["AttributeIDs"], row["AttributeTypes"]):
            require(existing[str(key)]["TypeID"] == kind, "hero projection", key)
    for name, rows in data.items():
        actual = read(name)
        code = output / "csharp/client" / (name + "Config.cs")
        field = name[0].lower() + name[1:] + "Config"
        require(f"public static readonly IReadOnlyDictionary<int, {name}> {field};" in code.read_text(encoding="utf-8-sig"),
                name, "field")
        require(len(actual) == len(rows), name, "count")
        for row in rows:
            record = actual[str(row["ID"])]
            require(record.keys() == row.keys(), name, "fields")
            for key, expected in row.items():
                value = record[key]
                if isinstance(expected, str) and value != expected:
                    value = lang.get(value, value)
                ok = math.isclose(value, expected, rel_tol=1e-6) if isinstance(expected, float) else value == expected
                require(ok, name, row["ID"], key, value, expected)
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
        workbook(data, args.build)
    print({name: len(rows) for name, rows in data.items()})
