"""Static economy and resource checks for chapter 1–10. Does not alter game state."""
import json
from pathlib import Path
import re
import hashlib
import openpyxl

OUT = Path(__file__).resolve().parent
ROOT = OUT.parents[2]
CLIENT = ROOT / "client"
evidence = {}


def file(path):
    evidence[path.relative_to(ROOT).as_posix()] = hashlib.sha256(path.read_bytes()).hexdigest()
    return path


def original(table, column="ID"):
    path = file(ROOT / f"research/config-study/tables/tb{table}.json")
    return {r[column]: r for r in json.loads(path.read_text("utf-8-sig"))}


def local(sheet):
    path = file(CLIENT / f"Assets/Data/Jsons/Excels/{sheet}Config.bytes")
    return {int(k): v for k, v in json.loads(path.read_text("utf-8-sig"))["data"].items()}


def pairs(items):
    return [(i["Id"], i["Num"]) for i in items]


def assets(*paths):
    for path in paths:
        assert path and file(CLIENT / path).is_file(), path


report = {}
villages = local("HomeSettlement")
for i, source in list(original("guildlevel").items())[:5]:
    row = villages[i]
    assert row["DeployHero"] == source["DeployHero"]
    if source["NeedItem"]:
        assert pairs([source["NeedItem"]]) == [(row["CostItemID"], row["Cost"])]
    for req in source["UpgradeCondition"]:
        assert row[{"ChapterTask": "RequiredTaskID", "PassedBoss": "RequiredBossID"}[req["Type"]["name"]]] == req["Value"]
report["settlements"] = [[i, row["RequiredTaskID"], row["RequiredBossID"], row["Cost"], row["DeployHero"]]
                         for i, row in villages.items() if i <= 5]
buildings = original("building")
levels = original("buildinglevel")
building_costs = local("HomeBuildingCost").values()
conditions = local("HomeBuildingCondition").values()
shops = local("HomeBuilding")
building_levels = local("HomeBuildingLevel")
recipes = local("BlacksmithRecipe")
costs = local("BlacksmithCost").values()
equipment = original("heroequip")
report["formulas"] = {}
for shop in (60002, 60016, 60003, 60017, 60018):
    assert shops[shop]["FeatureID"] == buildings[shop]["Feature"]["value"]
    for level in (1, 2, 3) if shop in (60002, 60016, 60003) else range(1,12):
        key = shop * 1000 + level
        expected_cost = pairs(levels[key]["BuildingUpCost"])
        assert expected_cost == [(r["ItemID"], r["Amount"]) for r in building_costs if r["LevelID"] == key]
        assert [(c["Type"]["value"], c["Value"]) for c in levels[key]["BuildingUpCondition"]] == [
            (r["Type"], r["Value"]) for r in conditions if r["OwnerKind"] == 2 and r["OwnerID"] == key]
        if shop in (60017, 60018):
            continue
        for rid in building_levels[key]["NormalFormula"]:
            recipe = recipes[rid]
            src = equipment[rid]
            assert recipe["BuildingID"] == shop and recipe["Tier"] == src["Tier"]
            assert recipe["Price"] == src["Price"] and recipe["Quality"] == src["Quality"]["value"]
            assert recipe["Slot"] == src["EquipmentType"]["value"] and recipe["Trade"] == src["Trade"]["value"]
            assert pairs(src["FormulaCost"]) == [(r["ItemID"], r["Amount"]) for r in costs if r["RecipeID"] == rid]
            assets(recipe["IconPath"], recipe["QualityFramePath"])
            report["formulas"][rid] = [shop, recipe["Level"], recipe["Tier"], recipe["Quality"],
                                        recipe["Slot"], recipe["Trade"], recipe["Price"], pairs(src["FormulaCost"])]
assert len(report["formulas"]) == 21
entries = local("BattleEntry")
stages = original("battle")
rules = local("FightRule")
waves = local("FightWave").values()
models = local("FightModel")
bosses = original("battlearea")[1]["Boss"][:12]
assert bosses == [k for k, r in entries.items() if r["Mode"] == 0][:12]
report["battles"] = {}
for i in bosses + [201001, 201002, 201003]:
    src = stages[i]
    row = rules[i]
    if row["Version"] >= 4:
        assets(row["RoomPath"])
        assert Path(row["RoomPath"]).stem == src["Scene"]
    if i in bosses:
        awards = list(zip(row["RewardItemIDs"], row["RewardAmounts"])) if row["Version"] >= 4 else [
            (row[k+"RewardItemID"], row[k+"RewardAmount"]) for k in ("", "Extra") if row[k+"RewardItemID"]]
        assert pairs(src["Reward"]) == awards
    group = [r for r in waves if r["StageID"] == i]
    actors = sorted({mid for r in group for key in ("Monsters", "MiddleMonsters", "LowerMonsters",
                     "NormalMonsters", "EliteMonsters") for mid in (r[key] or [])})
    assert group and actors and all(mid in models for mid in actors)
    report["battles"][i] = [src["BattleName"], src["Scene"], row["RoomPath"], len(group), actors, pairs(src["Reward"])]
events = local("ExploreRandomEvent")
explore = local("ExploreLevel")
report["events"] = {}
for i in (1, 2, 3):
    src = original("adventurerandomevent")[i]
    cfg = events[i]
    assert cfg["ConsumerAvailable"] and cfg["BattleID"] == src["TypeEffect"]["BattleId"]
    assert cfg["Quality"] == src["Quality"] and cfg["AreaID"] == src["AreaId"]
    assert pairs(src["Reward"]) == list(zip(cfg["RewardItemIDs"], cfg["RewardAmounts"]))
    preview = pairs(stages[cfg["BattleID"]]["RewardPreview"])
    assert [(k, v) for k,v in preview if 76000 <= k < 77000 and v > 0] == list(zip(cfg["MaterialItemIDs"], cfg["MaterialWeights"]))
    lv = original("adventurerandomeventlevel")[i]
    assert pairs(lv["Weight"]) == list(enumerate(explore[i]["QualityWeights"]))
    assert pairs([lv["UpgradeNeed"]]) == [(explore[i]["CostItemID"], explore[i]["CostAmount"])]
    report["events"][i] = cfg
report["horn"] = local("ExploreHornSetting")[1]
roster = local("HeroResource")
hero_cfg = local("HeroGrowth")
hero_defs = original("hero")
village_hero = local("VillageSetting")[1]["HeroID"]
world = local("RecruitHero")
smith = local("BlacksmithHero")
ready = []
for i, r in roster.items():
    if not r["BattleReady"] or not r["WorldReady"]:
        continue
    assert i in models and i in smith
    if i != village_hero:
        assert world[i]["ActorID"] > 0
        assets(world[i]["SkeletonPath"])
    ready.append(i)
assert hero_cfg[127]["ChipID"] == hero_defs[127]["ChipID"] == 31127
assert hero_cfg[127]["StarGroup"] == hero_defs[127]["StarGroup"] == 2
assert local("HeroStar")[2001]["CostValue"] == original("herostar")[2001]["CostValue"] == 15
report["readyHeroes"] = ready
pools = local("RecruitCallPool")
for i, src in original("herocallpool").items():
    row = pools[i]
    assert (row["PoolID"], row["HeroID"], row["Probability"], row["NeedActive"]) == (
        src["PoolId"], src["HeroId"], src["Probability"], src["NeedActive"])
call_levels = local("RecruitCallLevel")
for i, src in original("herocalllevel").items():
    row = call_levels[i]
    assert row["NeedExp"] == src["NeedExp"] and list(zip(row["PoolIDs"], row["Weights"])) == pairs(src["Drop"])
report["callPools"] = {i: [r["HeroID"] for r in pools.values() if r["PoolID"] == i] for i in (1,2,3,4)}
report["initialCalls"] = [call_levels[1], call_levels[2], local("RecruitCallSetting")[1]]
ids = [task for i, r in original("chaptertask").items() if i <= 14 for task in r["TaskId"]]
tasks = original("task", "TaskID")
whistles = {i:n for i in ids[:ids.index(60975)] for k,n in pairs(tasks[i]["Reward"]) if k == 81001}
whistles.update({i:n for i in bosses[:4] for k,n in pairs(stages[i]["Reward"]) if k == 81001})
assert sum(whistles.values()) == 23
report["whistlesBefore60975"] = whistles
report["whistleShop"] = [[r["ID"],r["ShopType"],r["RequiredLevel"]] for r in local("ShopGoods").values() if r["ItemID"] == 81001]
report["marketTask"] = local("ShopSetting")[60019]["MarketTaskID"]
report["whistleAndHero145References"] = {}
for workbook in sorted((ROOT / "config").glob("prop*.xlsx")):
    if workbook.stem in ("propCommonText", "propLanguage"):
        continue
    book = openpyxl.load_workbook(file(workbook), read_only=True, data_only=True)
    for sheet in book:
        sheet.reset_dimensions()
        matches = [r[0] for r in sheet.values if re.search(r"\b(81001|30145|31145)\b", str(r))]
        if matches:
            report["whistleAndHero145References"][sheet.title] = matches
    book.close()
report["sha256"] = evidence
(OUT / "economy.json").write_text(json.dumps(report, ensure_ascii=False, indent=2)+"\n", encoding="utf-8")
print("Verified 21 recipes, 12 fixed and 3 random battles, 23 whistles before 60975. Ready heroes", ready)



