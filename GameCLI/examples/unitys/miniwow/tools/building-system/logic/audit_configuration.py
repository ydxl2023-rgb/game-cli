"""Compare formally exported growth configuration with the local original reference tables."""

import argparse
import collections
import hashlib
import json
from pathlib import Path


def read(path):
    return json.loads(path.read_text(encoding="utf-8-sig"))


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--reference-product", required=True, type=Path)
    parser.add_argument("--product", required=True, type=Path)
    parser.add_argument("--out", type=Path, default=Path(__file__).parent / "checks/configuration-audit.json")
    args = parser.parse_args()
    reference = args.reference_product / "research/config-study/tables"
    exported = args.product / "client/Assets/Data/Jsons/Excels"
    names = ["tbbuilding", "tbbuildinglevel", "tbguildlevel", "tbfeatureunlock", "tbtask", "tbchaptertask"]
    original = {name: read(reference / (name + ".json")) for name in names}
    targets = ["HomeBuilding", "HomeBuildingLevel", "HomeBuildingCost", "HomeBuildingCondition", "HomeSettlement", "Task"]
    actual = {name: read(exported / (name + "Config.bytes"))["data"] for name in targets}
    selected = {60002, 60003, 60016, 60017, 60018, 60005}
    errors = []
    levels = []
    source_buildings = {row["ID"]: row for row in original["tbbuilding"] if row["ID"] in selected}
    source_features = {row["ID"]["value"]: row for row in original["tbfeatureunlock"]}
    source_levels = [row for row in original["tbbuildinglevel"] if row["ID"] // 1000 in selected]
    for row in source_levels:
        level_id = row["ID"]
        effect = row["Effect"] or {}
        expected = {
            "ID": level_id,
            "BuildingID": level_id // 1000,
            "Level": row["Level"],
            "Power": row["BuildingPower"],
            "Model": row["ModelPath"],
            "BuildSeconds": row["BuildingUpNeedTime"],
            "PricePercent": effect.get("PricePct", 0),
            "CutSeconds": effect.get("CutCdSec", 0),
            "Capacity": effect.get("PeopleNum", 0),
            "JumpGuideID": row["JumpType"],
            "ReviveSeconds": effect.get("CdSec", 0),
            "ReviveHealthPercent": effect.get("HP", 0),
            "NormalFormula": effect.get("NormalFormula", []),
            "PopupDelayMilliseconds": row["PopupInterfaceDelayTime"],
        }
        target = actual["HomeBuildingLevel"].get(str(level_id), {})
        changed = {key: {"source": value, "target": target.get(key)}
                   for key, value in expected.items() if target.get(key) != value}
        if changed:
            errors.append({"table": "HomeBuildingLevel", "id": level_id, "fields": changed})
        source_costs = collections.Counter()
        for cost in row["BuildingUpCost"]:
            source_costs[cost["Id"]] += cost["Num"]
        target_costs = collections.Counter()
        for cost in actual["HomeBuildingCost"].values():
            if cost["LevelID"] == level_id:
                target_costs[cost["ItemID"]] += cost["Amount"]
        if source_costs != target_costs:
            errors.append({"table": "HomeBuildingCost", "id": level_id,
                           "source": dict(source_costs), "target": dict(target_costs)})
        source_conditions = [(condition["Type"]["value"], condition["Value"])
                             for condition in row["BuildingUpCondition"]]
        target_conditions = [(condition["Type"], condition["Value"])
                             for condition in sorted(actual["HomeBuildingCondition"].values(), key=lambda value: value["ID"])
                             if condition["OwnerKind"] == 2 and condition["OwnerID"] == level_id]
        if source_conditions != target_conditions:
            errors.append({"table": "HomeBuildingCondition", "id": level_id,
                           "source": source_conditions, "target": target_conditions})
        levels.append({"levelId": level_id, "buildingId": level_id // 1000,
                       "original": expected, "costTotals": dict(source_costs),
                       "conditions": source_conditions, "configurationMatches": not changed
                       and source_costs == target_costs and source_conditions == target_conditions})
    for building_id, source in source_buildings.items():
        target = actual["HomeBuilding"].get(str(building_id), {})
        expected = {"ID": building_id, "FeatureID": source["Feature"]["value"],
                    "InitialModel": source["InitialModelPath"], "EntryGuideID": source["JumpType"]}
        changed = {key: {"source": value, "target": target.get(key)}
                   for key, value in expected.items() if target.get(key) != value}
        if changed:
            errors.append({"table": "HomeBuilding", "id": building_id, "fields": changed})
        feature_id = source["Feature"]["value"]
        conditions = source_features.get(feature_id, {}).get("UnlockNeedCondition", [])
        expected_conditions = [(item["Type"]["value"], item["Value"]) for item in conditions]
        target_conditions = [(item["Type"], item["Value"])
                             for item in sorted(actual["HomeBuildingCondition"].values(), key=lambda value: value["ID"])
                             if item["OwnerKind"] == 1 and item["OwnerID"] == feature_id]
        if expected_conditions != target_conditions:
            errors.append({"table": "HomeBuildingCondition.Feature", "id": feature_id,
                           "source": expected_conditions, "target": target_conditions})
    settlements = []
    for row in original["tbguildlevel"]:
        target = actual["HomeSettlement"].get(str(row["ID"]), {})
        source_conditions = {condition["Type"]["name"]: condition["Value"]
                             for condition in row["UpgradeCondition"]}
        cost = row["NeedItem"] or {"Id": 0, "Num": 0}
        expected = {key: row[key] for key in ["ID", "DeployHero", "Tax", "HeroInitLevel", "HeroMaxLevel",
                                             "SupplyMax", "AdventureTeamNum", "Goods"]}
        expected.update({"RequiredTaskID": source_conditions.get("ChapterTask", 0),
                         "RequiredBossID": source_conditions.get("PassedBoss", 0),
                         "CostItemID": cost["Id"], "Cost": cost["Num"]})
        changed = {key: {"source": value, "target": target.get(key)}
                   for key, value in expected.items() if target.get(key) != value}
        descriptions = target.get("UnlockDescriptionTextIDs", [])
        if len(descriptions) != len(row["UnlockDesc"]) or any(value <= 0 for value in descriptions):
            changed["UnlockDescriptionTextIDs"] = {"sourceDescriptions": row["UnlockDesc"], "target": descriptions}
        if changed:
            errors.append({"table": "HomeSettlement", "id": row["ID"], "fields": changed})
        settlements.append({"level": row["ID"], "original": expected,
                            "sourceUnlockDescriptions": row["UnlockDesc"], "configurationMatches": not changed})
    chapter_ids = {task_id for chapter in original["tbchaptertask"] for task_id in chapter["TaskId"]}
    references = []
    for row in original["tbtask"]:
        condition = row["FinishConditionType"]["name"]
        if row["TaskID"] not in chapter_ids or condition not in {"BuildingUpLevelTo", "GuildLevelTo"}:
            continue
        param = row["FinishConditionValues"].get("Param1", 0)
        target = actual["Task"].get(str(row["TaskID"]), {})
        matches = target.get("Param1") == param and target.get("FinishValue") == row["FinishValue"]
        if not matches:
            errors.append({"table": "Task", "id": row["TaskID"], "sourceParam": param,
                           "sourceTarget": row["FinishValue"], "target": target})
        references.append({"taskId": row["TaskID"], "condition": condition,
                           "param1": param, "target": row["FinishValue"], "configurationMatches": matches})
    report = {
        "kind": "source-to-formal-export-audit; not runtime or independent acceptance",
        "referenceProduct": str(args.reference_product), "product": str(args.product),
        "sourceHashes": {name: digest(reference / (name + ".json")) for name in names},
        "exportHashes": {name: digest(exported / (name + "Config.bytes")) for name in targets},
        "summary": {"originalBuildingLevels": len(original["tbbuildinglevel"]),
                    "selectedBuildingLevels": len(source_levels), "villageLevels": len(settlements),
                    "mainlineBuildingReferences": sum(item["condition"] == "BuildingUpLevelTo" for item in references),
                    "mainlineVillageReferences": sum(item["condition"] == "GuildLevelTo" for item in references),
                    "mismatches": len(errors)},
        "buildingLevels": levels, "settlements": settlements, "mainlineReferences": references, "errors": errors,
    }
    args.out.parent.mkdir(parents=True, exist_ok=True)
    args.out.write_text(json.dumps(report, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    print(json.dumps(report["summary"], ensure_ascii=False))
    return 1 if errors else 0


if __name__ == "__main__":
    raise SystemExit(main())
