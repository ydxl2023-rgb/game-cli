"""Apply source-authored regional map and reward-preview labels through the existing Excel CLI."""
import argparse
import json
from pathlib import Path

from prepare_regions import apply_plan, read_sheet


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--apply", action="store_true")
    parser.add_argument("--output", required=True, type=Path)
    args = parser.parse_args()
    old = {row["ID"]: row for row in read_sheet("propCommonText.xlsx", "CommonText")}
    number = max(row["NumID"] for row in old.values())
    rows = []
    for alias, context in [("TEXT_EXPLORE_AREA_NEW_HINT", "点击切换到最新地图"),
                           ("TEXT_EXPLORE_AREA_LOCK_STAGE", "通关{0}后可查看"),
                           ("TEXT_EXPLORE_REWARD_PREVIEW", "奖励预览"),
                           ("TEXT_EXPLORE_ITEM_OWNED", "拥有数量: {0}"),
                           ("TEXT_EXPLORE_AREA_LOCK_NOT_READY", "未到解锁时间"),
                           ("TEXT_EXPLORE_AREA_TIME_DAY", "{0}天"),
                           ("TEXT_EXPLORE_AREA_TIME_HOUR", "{0}小时"),
                           ("TEXT_EXPLORE_AREA_TIME_MINUTE", "{0}分钟"),
                           ("TEXT_EXPLORE_AREA_TIME_SECOND", "{0}秒")]:
        if alias in old:
            assert old[alias]["Context"] == context
            rows.append(old[alias])
        else:
            number += 1
            rows.append(dict(ID=alias, NumID=number, Context=context))
    plan = dict(schema="miniwow-original-map-labels/1", sheets=[dict(file="propCommonText.xlsx",
                sheet="CommonText", fields=[], rows=rows)])
    args.output.mkdir(parents=True, exist_ok=False)
    (args.output / "plan.json").write_text(json.dumps(plan, ensure_ascii=False, indent=2), encoding="utf-8")
    if args.apply:
        apply_plan(plan, args.output)
    print(json.dumps(dict(applied=args.apply, rows=rows), ensure_ascii=False))


if __name__ == "__main__":
    main()
