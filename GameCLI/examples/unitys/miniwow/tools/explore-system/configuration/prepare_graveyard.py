"""Prepare the source sanctuary dependency; integration alone applies its Excel business cells."""
import argparse
import datetime
import hashlib
import json
from pathlib import Path

from prepare_regions import ROOT, TABLES, apply_plan, read_sheet, read_source


def build_plan():
    building = next(row for row in read_source("tbbuilding") if row["ID"] == 60005)
    feature = next(row for row in read_source("tbfeatureunlock") if row["ID"]["value"] == 1041)
    levels = [row for row in read_source("tbbuildinglevel") if 60005001 <= row["ID"] <= 60005010]
    guild = {row["ID"]: row for row in read_source("tbguildlevel")}
    global_row = read_source("tbglobal")[0]
    original_language = {row["ID"]: row for row in read_source("tblanguage")}
    systems = read_sheet("propFunctionSystem.xlsx", "FunctionSystem")
    occupied = next((row for row in systems if row["NumID"] == 10013), None)
    assert occupied is None or occupied["ClassType"] == "GraveyardSystem"
    assert len(levels) == 10 and global_row["CoinsId"] == 70001 and global_row["ReviveSpeedUpCost"] == 81
    assert all(row["Effect"]["CdSec"] == 10 and row["Effect"]["HP"] == 100
               and row["Effect"]["PeopleNum"] == 9 + row["Level"] for row in levels)
    old_texts = {row["ID"]: row for row in read_sheet("propCommonText.xlsx", "CommonText")}
    number = max(row["NumID"] for row in old_texts.values())
    new_texts = []
    text_ids = {}

    def text(alias, value):
        nonlocal number
        if alias in old_texts:
            text_ids[alias] = old_texts[alias]["NumID"]
            if old_texts[alias]["Context"] != value:
                new_texts.append(dict(ID=alias, NumID=text_ids[alias], Context=value))
        elif alias not in text_ids:
            number += 1
            text_ids[alias] = number
            new_texts.append(dict(ID=alias, NumID=number, Context=value))
        return text_ids[alias]

    values = {
        "TEXT_GRAVEYARD_TITLE": building["Name"],
        "TEXT_GRAVEYARD_NPC": building["NPCName"],
        "TEXT_GRAVEYARD_WAIT": "排队中...",
        "TEXT_GRAVEYARD_EMPTY": "暂无英雄",
        "TEXT_GRAVEYARD_SPEED": "加速复活",
        "TEXT_GRAVEYARD_REPAIR": "建造",
        "TEXT_GRAVEYARD_RECOVERY": "复活时间：{0}秒",
        "TEXT_GRAVEYARD_CAPACITY": "复活人数：{0}/{1}",
        "TEXT_GRAVEYARD_INSUFFICIENT": "金币不足",
        "TEXT_GRAVEYARD_CHANGED": "当前复活状态已改变",
        "TEXT_GRAVEYARD_LEVEL": original_language["Common_Lv"]["SimpleChinese"] + building["Name"],
        "TEXT_GRAVEYARD_UPGRADE_LEVEL": original_language["Common_Lv"]["SimpleChinese"],
        "TEXT_GRAVEYARD_COMPLETED": "复活完成",
        "TEXT_GRAVEYARD_LOCKED": "领取主线任务奖励后开放",
        "TEXT_GRAVEYARD_INFO_TITLE": original_language["Graveyard_Title"]["SimpleChinese"],
        "TEXT_GRAVEYARD_INFO": original_language["Graveyard_Info"]["SimpleChinese"].replace("\\n", "\n"),
        "TEXT_GRAVEYARD_HERO": "{0}：{1}/{2}",
    }
    for alias, value in values.items():
        text(alias, value)

    level_rows = []
    costs = []
    conditions = []
    for row in levels:
        level_rows.append(dict(ID=row["ID"], BuildingID=60005, Level=row["Level"], Power=row["BuildingPower"],
                               Model=row["ModelPath"], BuildSeconds=row["BuildingUpNeedTime"],
                               PricePercent=0, CutSeconds=0, Capacity=row["Effect"]["PeopleNum"],
                               JumpGuideID=row["JumpType"], ReviveSeconds=row["Effect"]["CdSec"],
                               ReviveHealthPercent=row["Effect"]["HP"]))
        for index, cost in enumerate(row["BuildingUpCost"], 1):
            costs.append(dict(ID=row["ID"] * 10 + index, LevelID=row["ID"], ItemID=cost["Id"], Amount=cost["Num"]))
        for index, condition in enumerate(row["BuildingUpCondition"], 1):
            assert condition["Type"]["name"] == "GuildLevel"
            name = guild[condition["Value"]]["VllageName"]
            description = text("TEXT_GRAVEYARD_GUILD_REQUIREMENT_" + str(condition["Value"]), "村庄达到" + name)
            conditions.append(dict(ID=row["ID"] * 10 + index, OwnerKind=2, OwnerID=row["ID"],
                                   Type=condition["Type"]["value"], Value=condition["Value"],
                                   DescriptionTextID=description))
    for index, condition in enumerate(feature["UnlockNeedCondition"], 1):
        assert condition["Type"]["name"] == "ChapterTask" and condition["Value"] == 60101
        conditions.append(dict(ID=1041 * 10 + index, OwnerKind=1, OwnerID=1041,
                               Type=condition["Type"]["value"], Value=condition["Value"],
                               DescriptionTextID=text_ids["TEXT_GRAVEYARD_LOCKED"]))

    building_row = dict(ID=building["ID"], FeatureID=building["Feature"]["value"],
                        NameTextID=text_ids["TEXT_GRAVEYARD_TITLE"], NpcNameTextID=text_ids["TEXT_GRAVEYARD_NPC"],
                        InitialModel=building["InitialModelPath"], EntryGuideID=building["JumpType"],
                        ConversationID=building["GuideConversationID"])
    old_conditions = {row["ID"]: row for row in read_sheet("propHomeBuilding.xlsx", "HomeBuildingCondition")}
    for condition in conditions:
        old = old_conditions.get(condition["ID"])
        assert old is None or (old["OwnerKind"], old["OwnerID"]) == (condition["OwnerKind"], condition["OwnerID"])

    def sheet(file, name, fields, rows):
        return dict(file=file, sheet=name, fields=fields, rows=rows)

    return dict(schema="miniwow-graveyard-configuration/1",
                sourceHashes={name: hashlib.sha256((TABLES / (name + ".json")).read_bytes()).hexdigest()
                              for name in ["tbbuilding", "tbfeatureunlock", "tbbuildinglevel", "tbglobal", "tbguildlevel"]},
                originalBuilding=building, originalFeature=feature, originalLevels=levels,
                localRules=dict(ordinaryRevive="Free, ten seconds from actual arrival, full actual maximum HP.",
                                speedUp="81 original player gold in the same completion transaction.",
                                MoveSpeedTimes="Normal BuildingHeroAI.SelectAction is 1; group bypass is not deployment."),
                sheets=[sheet("propHomeBuilding.xlsx", "HomeBuilding", [], [building_row]),
                        sheet("propHomeBuilding.xlsx", "HomeBuildingLevel", [("ReviveSeconds", "int"),
                              ("ReviveHealthPercent", "int")], level_rows),
                        sheet("propHomeBuilding.xlsx", "HomeBuildingCost", [], costs),
                        sheet("propHomeBuilding.xlsx", "HomeBuildingCondition", [], conditions),
                        sheet("propHomeBuilding.xlsx", "HomeGraveyardSetting", [("ID", "int"), ("GoldID", "int"),
                              ("SpeedUpCost", "int"), ("MoveSpeedTimes", "float")],
                              [dict(ID=60005, GoldID=global_row["CoinsId"], SpeedUpCost=global_row["ReviveSpeedUpCost"],
                                    MoveSpeedTimes=1)]),
                        sheet("propFunctionSystem.xlsx", "FunctionSystem", [],
                              [dict(ID=10013, NumID=10013, ClassType="GraveyardSystem", InstallOnStartup=0, Active=1)]),
                        sheet("propCommonText.xlsx", "CommonText", [], new_texts)], textIDs=text_ids)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--apply", action="store_true")
    parser.add_argument("--output", type=Path)
    args = parser.parse_args()
    output = args.output or ROOT / "client/Library/GameCLI/ExploreSystem/configuration" \
        / (datetime.datetime.now().strftime("%Y%m%d-%H%M%S") + "-graveyard")
    output.mkdir(parents=True, exist_ok=True)
    plan = build_plan()
    (output / "graveyard-plan.json").write_text(json.dumps(plan, ensure_ascii=False, indent=2), encoding="utf8")
    if args.apply:
        apply_plan(plan, output)
    print(json.dumps(dict(output=str(output), applied=args.apply,
                          counts={entry["sheet"]: len(entry["rows"]) for entry in plan["sheets"]})))


if __name__ == "__main__":
    main()
