"""Independent original-table expectations and formal export audit for hospital60018.

This is offline data evidence. It never opens Unity, edits Excel, changes game
configuration or claims a natural high-level gameplay run.
"""
import argparse
import hashlib
import json
from pathlib import Path
import struct

ROOT = Path(__file__).resolve().parents[3]
ORIGINAL = ROOT / "research/config-study/tables"
EXPORTED = ROOT / "client/Assets/Data/Jsons/Excels"


def read(path):
    return json.loads(path.read_text(encoding="utf-8-sig"))


def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def single(value):
    return struct.unpack("<f", struct.pack("<f", value))[0]


def final_price(price, percent):
    return round(single(single(price) * single(single(1) + single(single(percent) / single(100)))))


def audit():
    levels = [row for row in read(ORIGINAL / "tbbuildinglevel.json") if row["ID"] // 1000 == 60018]
    items = {row["Id"]: row for row in read(ORIGINAL / "tbitem.json")}
    response = read(ORIGINAL / "tbglobal.json")[0]["ResponseEffect"]
    assert response == [5, 15, 50, 80, 100]
    exports = {name: read(EXPORTED / (name + "Config.bytes"))["data"]
        for name in ["HomeBuildingLevel", "HomeBuildingGoods", "HomeBuildingItem", "HomeBuildingCondition",
            "HomeBuildingCost", "HomeHospitalSetting", "VillageSetting"]}
    failures = []

    def equal(identity, field, actual, expected):
        if actual != expected:
            failures.append({"id": identity, "field": field, "expected": expected, "actual": actual})

    equal("hospital", "levels", sorted(row["Level"] for row in levels), list(range(1, 201)))
    actual_levels = [row for row in exports["HomeBuildingLevel"].values() if row["BuildingID"] == 60018]
    equal("hospital", "formalLevelCount", len(actual_levels), 200)
    expectations = []
    recovered_conflicts = 0
    for original in sorted(levels, key=lambda row: row["Level"]):
        identity = original["ID"]
        effect = original["Effect"]
        level = exports["HomeBuildingLevel"].get(str(identity), {})
        for field, expected in {"BuildingID": 60018, "Level": original["Level"],
                "Power": original["BuildingPower"], "Model": original["ModelPath"],
                "BuildSeconds": original["BuildingUpNeedTime"], "PricePercent": effect["PricePct"],
                "CutSeconds": effect["CutCdSec"], "Capacity": effect["PeopleNum"],
                "JumpGuideID": original["JumpType"]}.items():
            equal(identity, field, level.get(field), expected)
        goods = sorted([row for row in exports["HomeBuildingGoods"].values() if row["LevelID"] == identity],
            key=lambda row: row["Order"])
        equal(identity, "goodsCount", len(goods), len(effect["Goods"]))
        expected_recovery = [5, 5, 15, 50, 80, 100] if len(effect["Goods"]) == 6 \
            else response[len(response) - len(effect["Goods"]):]
        for order, item in enumerate(effect["Goods"]):
            actual = goods[order] if order < len(goods) else {}
            expected = {"ID": identity * 10 + order + 1, "LevelID": identity, "Order": order,
                "MaterialID": item["Cost"], "ProductID": item["Craft"],
                "ServiceBasePrice": item["CraftPrice"], "RecoveryPercent": expected_recovery[order]}
            for field, value in expected.items():
                equal(expected["ID"], field, actual.get(field), value)
            exported_item = exports["HomeBuildingItem"].get(str(item["Craft"]), {})
            original_item = items[item["Craft"]]
            equal(item["Craft"], "UseSeconds", exported_item.get("UseSeconds"), original_item["UseEffect"]["Time"])
            equal(item["Craft"], "IconSource", exported_item.get("IconSource"), original_item["Icon"])
            expectations.append({"Level": original["Level"], "Order": order, "LevelID": identity,
                "MaterialID": item["Cost"], "ProductID": item["Craft"],
                "OriginalServiceBasePrice": item["CraftPrice"],
                "OriginalPricePercent": effect["PricePct"],
                "FinalPrice": final_price(item["CraftPrice"], effect["PricePct"]),
                "UseSeconds": original_item["UseEffect"]["Time"] - effect["CutCdSec"],
                "RecoveryPercent": expected_recovery[order], "Capacity": effect["PeopleNum"]})
            recovered_conflicts += len(effect["Goods"]) == 6 and order == 0
        actual_conditions = [row for row in exports["HomeBuildingCondition"].values()
            if row["OwnerKind"] == 2 and row["OwnerID"] == identity]
        equal(identity, "conditions", sorted((row["Type"], row["Value"]) for row in actual_conditions),
            sorted((row["Type"]["value"], row["Value"]) for row in original["BuildingUpCondition"]))
        costs = [row for row in exports["HomeBuildingCost"].values() if row.get("LevelID") == identity]
        actual_costs = sorted((row.get("ItemID"), row.get("Amount")) for row in costs)
        equal(identity, "costs", actual_costs, sorted((row["Id"], row["Num"]) for row in original["BuildingUpCost"]))
    setting = exports["HomeHospitalSetting"].get("60018", {})
    for field, value in {"CraftSeconds": 3.0, "FlightSeconds": .5, "AutoTargetCount": 10,
            "AutoBatchSeconds": 3.0}.items():
        equal(60018, field, setting.get(field), value)
    village = exports["VillageSetting"].get("1", {})
    equal("manual", "MaterialCost", village.get("MaterialCost"), 1)
    equal("manual", "OutputCount", village.get("OutputCount"), 1)
    equal("hospital", "allGoods", len(expectations), 1050)
    equal("hospital", "sixTierOldestApprovedCorrections", recovered_conflicts, 150)
    sources = [{"path": str(path.relative_to(ROOT)), "sha256": sha(path)}
        for path in [ORIGINAL / (name + ".json") for name in ["tbbuildinglevel", "tbitem", "tbglobal"]]]
    sources += [{"path": str((EXPORTED / (name + "Config.bytes")).relative_to(ROOT)),
        "sha256": sha(EXPORTED / (name + "Config.bytes"))} for name in exports]
    return {"configurationPassed": not failures, "fixtureOnly": True, "runtimeAcceptancePassed": False,
        "naturalHighLevelGameplayClaimed": False, "levels": len(levels), "goods": len(expectations),
        "approvedSixTierCorrections": recovered_conflicts, "failures": failures,
        "expectations": expectations, "sources": sources}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--output", type=Path, required=True)
    args = parser.parse_args()
    assert args.output.resolve().is_relative_to((ROOT / "client/Library").resolve())
    result = audit()
    args.output.parent.mkdir(parents=True, exist_ok=True)
    with args.output.open("x", encoding="utf-8") as stream:
        stream.write(json.dumps(result, ensure_ascii=False, indent=2) + "\n")
    print(json.dumps({key: result[key] for key in ["configurationPassed", "levels", "goods",
        "approvedSixTierCorrections", "failures", "runtimeAcceptancePassed"]}, ensure_ascii=False))
    raise SystemExit(0 if result["configurationPassed"] else 1)


if __name__ == "__main__":
    main()
