"""Prepare original boss-condition descriptions without installing their battle consumers."""
import argparse
import datetime
import hashlib
import json
from pathlib import Path

from prepare_regions import ROOT, TABLES, apply_plan, read_sheet, read_source


def build_plan():
    areas = read_source("tbbattlearea")
    battles = {row["ID"]: row for row in read_source("tbbattle")}
    language = {row["ID"]: row["SimpleChinese"] for row in read_source("tblanguage")}
    existing = {row["ID"]: row for row in read_sheet("propCommonText.xlsx", "CommonText")}
    number = max(row["NumID"] for row in existing.values())
    text_rows = []
    area_rows = []
    correspondence = []
    for area in areas:
        identities = []
        for condition in area["UnlockNeedCondition"]:
            if condition["Type"]["name"] != "PassedBoss":
                continue
            boss_id = condition["Value"]
            battle = battles[boss_id]
            description = language.get(battle["SceneName"], battle["SceneName"]) \
                + language.get(battle["BattleName"], battle["BattleName"]) + "通关"
            alias = "TEXT_EXPLORE_AREA_BOSS_REQUIREMENT_" + str(boss_id)
            if alias in existing:
                row = existing[alias]
                assert row["Context"] == description, ("Source condition description drift", alias)
                identity = row["NumID"]
            else:
                number += 1
                identity = number
                row = dict(ID=alias, NumID=identity, Context=description)
                existing[alias] = row
                text_rows.append(row)
            identities.append(identity)
            correspondence.append(dict(areaId=area["ID"], bossId=boss_id, alias=alias, textId=identity,
                                       sceneName=battle["SceneName"], battleName=battle["BattleName"],
                                       description=description))
        area_rows.append(dict(ID=area["ID"], RequiredBossTextIDs=identities))
    assert len(area_rows) == 20 and len(correspondence) == 19

    lock = existing["TEXT_EXPLORE_AREA_LOCK_BATTLE"]
    assert lock["Context"] in ["通关{0}后解锁", "{0}解锁"]
    if lock["Context"] != "{0}解锁":
        text_rows.append(dict(ID=lock["ID"], NumID=lock["NumID"], Context="{0}解锁"))

    return dict(schema="miniwow-explore-area-conditions/1",
                sourceMethod="PlayerProxy.GetConditionDesc PassedBoss: UIUtils.Language(SceneName) + UIUtils.Language(BattleName) + 通关",
                sourceHashes={name: hashlib.sha256((TABLES / (name + ".json")).read_bytes()).hexdigest()
                              for name in ["tbbattlearea", "tbbattle", "tblanguage"]},
                sheets=[dict(file="propExplore.xlsx", sheet="ExploreArea", fields=[("RequiredBossTextIDs", "List<int>")],
                             rows=area_rows),
                        dict(file="propCommonText.xlsx", sheet="CommonText", fields=[], rows=text_rows)],
                correspondence=correspondence,
                scope="Descriptions and their parallel configuration references only; no fixed battle, hero or reward unlocks.")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--apply", action="store_true")
    parser.add_argument("--output", type=Path)
    args = parser.parse_args()
    output = args.output or ROOT / "client/Library/GameCLI/ExploreSystem/configuration" \
        / (datetime.datetime.now().strftime("%Y%m%d-%H%M%S") + "-area-conditions")
    output.mkdir(parents=True, exist_ok=True)
    plan = build_plan()
    (output / "area-conditions-plan.json").write_text(json.dumps(plan, ensure_ascii=False, indent=2), encoding="utf8")
    if args.apply:
        apply_plan(plan, output)
    print(json.dumps(dict(output=str(output), applied=args.apply, areaRows=20, originalDescriptions=19,
                          commonTextRows=len(plan["sheets"][1]["rows"]))))


if __name__ == "__main__":
    main()
