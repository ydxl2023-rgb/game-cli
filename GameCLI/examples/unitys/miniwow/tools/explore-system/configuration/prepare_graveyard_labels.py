"""Match the original shared building panel and upgrade level language formatting."""
import argparse
import json
from pathlib import Path

from prepare_regions import apply_plan, read_sheet, read_source


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--apply", action="store_true")
    parser.add_argument("--output", required=True, type=Path)
    args = parser.parse_args()
    common = next(row for row in read_source("tblanguage") if row["ID"] == "Common_Lv")["SimpleChinese"]
    building = next(row for row in read_source("tbbuilding") if row["ID"] == 60005)["Name"]
    old = {row["ID"]: row for row in read_sheet("propCommonText.xlsx", "CommonText")}
    number = max(row["NumID"] for row in old.values())
    rows = []
    for alias, context in [("TEXT_GRAVEYARD_LEVEL", common + building),
                           ("TEXT_GRAVEYARD_UPGRADE_LEVEL", common)]:
        if alias in old:
            identity = old[alias]["NumID"]
        else:
            number += 1
            identity = number
        rows.append(dict(ID=alias, NumID=identity, Context=context))
    plan = dict(schema="miniwow-source-graveyard-labels/1", sheets=[dict(file="propCommonText.xlsx",
                sheet="CommonText", fields=[], rows=rows)])
    args.output.mkdir(parents=True, exist_ok=False)
    (args.output / "plan.json").write_text(json.dumps(plan, ensure_ascii=False, indent=2), encoding="utf-8")
    if args.apply:
        apply_plan(plan, args.output)
    print(json.dumps(dict(applied=args.apply, rows=rows), ensure_ascii=False))


if __name__ == "__main__":
    main()
