"""Validate growth export against original rows before installing generated assets."""
import argparse
import json
from pathlib import Path

from prepare_growth import prepare


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--output", required=True, type=Path)
    args = parser.parse_args()
    root = Path(__file__).resolve().parents[3]
    _, plan = prepare(root, root / "tools/building-system/ui/formula-asset-request.json")
    tables = {}

    def table(name):
        if name not in tables:
            tables[name] = json.loads((args.output / "json" / (name + "Config.bytes")).read_text(
                encoding="utf-8-sig"))["data"]
        return tables[name]

    for entry in plan["sheets"]:
        actual = table(entry["sheet"])
        for expected in entry["rows"]:
            key = str(expected["NumID"] if entry["sheet"] == "CommonText" else expected["ID"])
            assert key in actual, (entry["sheet"], key, "Missing exported row")
            for field, value in expected.items():
                if entry["sheet"] == "CommonText" and field == "ID":
                    continue
                result = actual[key][field]
                if entry["sheet"] == "CommonText" and field == "Context":
                    result = table("Language").get(str(result), result)
                assert result == value, (entry["sheet"], key, field, value, result)
    levels = table("HomeBuildingLevel")
    assert len(levels) == 464
    assert {identity: sum(row["BuildingID"] == identity for row in levels.values())
            for identity in [60002, 60003, 60016, 60017, 60018, 60005]} == {
                60002: 18, 60003: 18, 60016: 18, 60017: 200, 60018: 200, 60005: 10}
    assert len(table("HomeSettlement")) == 39
    assert len(table("HomeBuildingFormula")) == 126
    source = json.loads((root / "research/config-study/tables/tbbuildinglevel.json").read_text(encoding="utf8"))
    original = {row["ID"]: row for row in source}
    for row in levels.values():
        actual_cost = sorted((item["ItemID"], item["Amount"]) for item in table("HomeBuildingCost").values()
                             if item["LevelID"] == row["ID"])
        expected_cost = sorted((item["Id"], item["Num"]) for item in original[row["ID"]]["BuildingUpCost"])
        assert actual_cost == expected_cost, (row["ID"], "Original costs differ")
        actual_conditions = sorted((item["Type"], item["Value"]) for item in table("HomeBuildingCondition").values()
                                   if item["OwnerKind"] == 2 and item["OwnerID"] == row["ID"])
        expected_conditions = sorted((item["Type"]["value"], item["Value"])
                                     for item in original[row["ID"]]["BuildingUpCondition"])
        assert actual_conditions == expected_conditions, (row["ID"], "Original conditions differ")
    print(json.dumps(dict(passed=True, buildingLevels=464, mainlineBuildingLevels=454,
        inheritedGraveyardLevels=10, originalResearchRows=489, villageLevels=39, formulas=126,
        runtimeAccepted=False)))


if __name__ == "__main__":
    main()
