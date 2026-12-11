"""Prepare the source item catalog required by all exploration previews and manual levels."""
import argparse
import datetime
import hashlib
import json
from pathlib import Path

from prepare_regions import ROOT, TABLES, apply_plan, read_sheet, read_source


def build_plan():
    items = {row["Id"]: row for row in read_source("tbitem")}
    materials = {item["Id"] for area in read_source("tbbattlearea") for item in area["RewardPreview"]}
    levels = read_source("tbadventurerandomeventlevel")
    identities = materials | {row["UpgradeNeed"]["Id"] for row in levels} \
        | {item["Id"] for row in levels for item in row["Reward"]}
    old = {row["ID"]: row for row in read_sheet("propHomeBuilding.xlsx", "HomeBuildingItem")}
    texts = {row["ID"]: row for row in read_sheet("propCommonText.xlsx", "CommonText")}
    number = max(row["NumID"] for row in texts.values())
    new_texts = []
    rows = []
    imports = []
    for identity in sorted(identities):
        source = items[identity]
        if identity in old:
            if identity in materials:
                frame = "Assets/Data/Widgets/Common/Icons/common_bg_" + str(21 + source["Quality"]["value"]) + ".png"
                changed = dict(ID=identity)
                if old[identity].get("Tier") != source["Tier"]:
                    changed["Tier"] = source["Tier"]
                if old[identity].get("QualityFramePath") != frame:
                    changed["QualityFramePath"] = frame
                if len(changed) > 1:
                    rows.append(changed)
            continue
        text_ids = []
        for part, value in [("NAME", source["Name"]), ("DESC", source["Desc"])]:
            alias = "TEXT_EXPLORE_ITEM_" + part + "_" + str(identity)
            if alias in texts:
                text_ids.append(texts[alias]["NumID"])
            else:
                number += 1
                text_ids.append(number)
                new_texts.append(dict(ID=alias, NumID=number, Context=value))
        icon = "Assets/Data/Widgets/Common/Icons/" + source["Icon"].split("/")[-1] + ".png"
        small = "Assets/Data/Widgets/Common/Icons/" + source["SmallIcon"].split("/")[-1] + ".png"
        frame = "Assets/Data/Widgets/Common/Icons/common_bg_" + str(21 + source["Quality"]["value"]) + ".png"
        rows.append(dict(ID=identity, NameTextID=text_ids[0], DescriptionTextID=text_ids[1],
                         IconSource=source["Icon"], IconPath=icon, SmallIconPath=small,
                         UseSeconds=0, QualityFramePath=frame, SourceGuideID=0, SourceTextID=0,
                         Tier=source["Tier"]))
        imports.append(dict(itemId=identity, source=source, icon=icon, smallIcon=small, frame=frame))
    return dict(schema="miniwow-explore-catalog/1",
                sourceHashes={name: hashlib.sha256((TABLES / (name + ".json")).read_bytes()).hexdigest()
                              for name in ["tbitem", "tbbattlearea", "tbadventurerandomeventlevel"]},
                sheets=[dict(file="propHomeBuilding.xlsx", sheet="HomeBuildingItem", fields=[], rows=rows),
                        dict(file="propCommonText.xlsx", sheet="CommonText", fields=[], rows=new_texts)],
                newCatalogItems=imports, requiredItemIDs=sorted(identities))


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--apply", action="store_true")
    parser.add_argument("--output", type=Path)
    args = parser.parse_args()
    output = args.output or ROOT / "client/Library/GameCLI/ExploreSystem/configuration" \
        / (datetime.datetime.now().strftime("%Y%m%d-%H%M%S") + "-catalog")
    output.mkdir(parents=True, exist_ok=True)
    plan = build_plan()
    (output / "catalog-plan.json").write_text(json.dumps(plan, ensure_ascii=False, indent=2), encoding="utf8")
    if args.apply:
        apply_plan(plan, output)
    print(json.dumps(dict(output=str(output), applied=args.apply,
                          counts={entry["sheet"]: len(entry["rows"]) for entry in plan["sheets"]})))


if __name__ == "__main__":
    main()
