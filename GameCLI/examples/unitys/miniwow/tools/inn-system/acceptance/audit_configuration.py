"""Independently compare all 200 inn levels and recipes with recovered source tables.

This reads files only. Source-derived expected prices use Unity-style single float
operations and midpoint-even RoundToInt; six-food recovery is the approved local fix.
Configuration correctness does not certify runtime services, UI, or lawful sources.
"""
import argparse
import hashlib
import json
from pathlib import Path
import struct

ROOT = Path(__file__).resolve().parents[3]


def single(value):
    return struct.unpack("f", struct.pack("f", value))[0]


def original_price(base_price, percent):
    return round(single(single(base_price) * single(single(1) + single(single(percent) / single(100)))))


def audit(manifest=None):
    sources = {}

    def read(path):
        raw = (ROOT / path).read_bytes()
        sources[path] = {"bytes": len(raw), "sha256": hashlib.sha256(raw).hexdigest()}
        return json.loads(raw.decode("utf-8-sig"))

    original = "research/config-study/tables/"
    exported = "client/Assets/Data/Jsons/Excels/"
    levels = [row for row in read(original + "tbbuildinglevel.json") if row["ID"] // 1000 == 60017]
    items = {row["Id"]: row for row in read(original + "tbitem.json")}
    response = read(original + "tbglobal.json")[0]["ResponseEffect"]
    actual_levels = read(exported + "HomeBuildingLevelConfig.bytes")["data"]
    actual_items = read(exported + "HomeBuildingItemConfig.bytes")["data"]
    actual_goods = list(read(exported + "HomeBuildingGoodsConfig.bytes")["data"].values())
    failures = []
    expectations = []

    def equal(identity, field, expected, actual):
        if expected != actual:
            failures.append({"identity": identity, "field": field, "expected": expected, "actual": actual})

    equal("inn", "levels1to200", list(range(1, 201)), sorted(row["Level"] for row in levels))
    equal("original", "ResponseEffect", [5, 15, 50, 80, 100], response)
    for level in levels:
        effect = level["Effect"]
        identity = level["ID"]
        actual = actual_levels.get(str(identity), {})
        fields = {"BuildingID": 60017, "Level": level["Level"], "Power": level["BuildingPower"],
            "Model": level["ModelPath"], "BuildSeconds": level["BuildingUpNeedTime"],
            "PricePercent": effect["PricePct"], "CutSeconds": effect["CutCdSec"], "Capacity": effect["PeopleNum"]}
        for name, value in fields.items():
            equal(identity, name, value, actual.get(name))
        goods = sorted((row for row in actual_goods if row["LevelID"] == identity), key=lambda row: row["Order"])
        equal(identity, "GoodsCount", len(effect["Goods"]), len(goods))
        for order, good in enumerate(effect["Goods"]):
            index = len(response) - len(effect["Goods"]) + order
            recovery = response[max(0, index)]
            expected = {"ID": identity * 10 + order + 1, "LevelID": identity, "Order": order,
                "MaterialID": good["Cost"], "ProductID": good["Craft"],
                "ServiceBasePrice": good["CraftPrice"], "RecoveryPercent": recovery}
            row = goods[order] if order < len(goods) else {}
            for name, value in expected.items():
                equal(expected["ID"], name, value, row.get(name))
            source_item = items[good["Craft"]]
            use_seconds = source_item["UseEffect"]["Time"]
            equal(good["Craft"], "UseSeconds", use_seconds,
                actual_items.get(str(good["Craft"]), {}).get("UseSeconds"))
            expected.update({"Level": level["Level"], "FinalPrice": original_price(good["CraftPrice"], effect["PricePct"]),
                "UseSeconds": use_seconds - effect["CutCdSec"], "Capacity": effect["PeopleNum"],
                "RecoverySource": "approved-local-six-food-fix" if index < 0 else "original-tail-alignment"})
            expectations.append(expected)
    if manifest:
        raw = manifest.read_bytes()
        frozen = json.loads(raw)
        for row in frozen["files"]:
            path = ROOT / row["path"]
            equal(row["path"], "FrozenSha256", row["sha256"],
                hashlib.sha256(path.read_bytes()).hexdigest() if path.exists() else None)
        manifest_record = {"path": str(manifest.resolve()), "sha256": hashlib.sha256(raw).hexdigest()}
    else:
        manifest_record = None
    return {"configurationPassed": not failures, "runtimeAcceptancePassed": False,
        "levels": len(levels), "recipes": len(expectations), "approvedSixFoodCorrections":
            sum(row["RecoverySource"] == "approved-local-six-food-fix" for row in expectations),
        "zeroSecondServices": sum(row["UseSeconds"] == 0 for row in expectations),
        "manifest": manifest_record, "sources": sources, "failures": failures,
        "expectations": expectations,
        "scope": "All original inn level/goods/effect data; no runtime, UI, natural-source, migration, or full-system verdict."}


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--manifest", type=Path)
    parser.add_argument("--output", type=Path, required=True)
    args = parser.parse_args()
    result = audit(args.manifest)
    args.output.parent.mkdir(parents=True, exist_ok=True)
    with args.output.open("x", encoding="utf-8") as stream:
        json.dump(result, stream, ensure_ascii=False, indent=2)
        stream.write("\n")
    print(json.dumps({key: result[key] for key in ["configurationPassed", "runtimeAcceptancePassed",
        "levels", "recipes", "approvedSixFoodCorrections", "zeroSecondServices"]}))
    raise SystemExit(0 if result["configurationPassed"] else 1)
