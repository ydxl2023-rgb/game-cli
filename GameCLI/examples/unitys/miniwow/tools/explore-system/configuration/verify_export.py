"""Compare complete exploration exports with actual source rows and required installed resources.

This is development configuration validation, never independent runtime or UI acceptance.
"""
import argparse
import hashlib
import json
import struct
from pathlib import Path

from openpyxl import load_workbook


ROOT = Path(__file__).resolve().parents[3]
SOURCES = ROOT / "research/config-study/tables"


def source(name):
    return json.loads((SOURCES / (name + ".json")).read_text(encoding="utf8"))


def assert_equal(actual, expected, owner):
    for key, value in expected.items():
        if isinstance(value, float):
            assert struct.pack("f", actual[key]) == struct.pack("f", value), (owner, key, actual[key], value)
        else:
            assert actual[key] == value, (owner, key, actual[key], value)


def resolve_text(identity, data):
    context = data["CommonText"][str(identity)]["Context"]
    return data["Language"][str(context)] if str(context).isdecimal() else context


def read_text_rows(path):
    book = load_workbook(path, read_only=False, data_only=True)
    sheet = book["CommonText"]
    fields = [cell.value for cell in sheet[2]]
    rows = [{field: cell.value for field, cell in zip(fields, row) if field is not None}
            for row in sheet.iter_rows(min_row=4) if row[0].value is not None]
    book.close()
    aliases = [row["ID"] for row in rows]
    numbers = [row["NumID"] for row in rows]
    assert len(set(aliases)) == len(aliases), "Duplicate CommonText aliases"
    assert len(set(numbers)) == len(numbers), "Duplicate CommonText NumID values"

    return rows


def verify_texts(data, baseline):
    rows = read_text_rows(ROOT / "config/propCommonText.xlsx")
    current = {row["ID"]: row for row in rows}
    assert set(data["CommonText"]) == {str(row["NumID"]) for row in rows}, "CommonText source/export IDs"
    for row in rows:
        assert resolve_text(row["NumID"], data) == row["Context"], ("CommonText source/export", row["ID"])
    before = read_text_rows(baseline) if baseline else []
    for row in before:
        assert row["ID"] in current, ("Old CommonText alias removed", row["ID"])
        assert current[row["ID"]] == row, ("Old CommonText row changed", row["ID"], row, current[row["ID"]])

    return dict(sourceRows=len(rows), uniqueAliases=True, uniqueNumIDs=True,
                preservedOldRows=len(before), baseline=str(baseline) if baseline else None)


def verify_excel(file, name, data):
    book = load_workbook(ROOT / "config" / file, read_only=False, data_only=True)
    sheet = book[name]
    fields = [cell.value for cell in sheet[2]]
    kinds = [cell.value for cell in sheet[3]]
    seen = set()
    for row in sheet.iter_rows(min_row=4):
        if row[0].value is None:
            continue
        raw = {field: cell.value for field, cell in zip(fields, row) if field is not None}
        identity = raw["NumID"] if name == "FunctionSystem" else raw["ID"]
        assert identity not in seen, (file, name, "duplicate source identity", identity)
        seen.add(identity)
        actual = data[name][str(identity)]
        for field, kind, cell in zip(fields, kinds, row):
            if field is None:
                continue
            value = cell.value
            if name == "FunctionSystem" and field == "ID":
                value = identity
            if kind == "string":
                assert actual[field] == value or value is None and actual[field] in (None, ""), (name, identity, field)
                continue
            if kind.startswith("List<"):
                values = [] if value is None else str(value).strip("{}").split(",")
                values = [item for item in values if item != ""]
                convert = float if kind == "List<float>" else str if kind == "List<string>" else int
                value = [convert(item) for item in values]
            elif kind == "bool":
                value = bool(value)
            else:
                value = value or 0
            assert_equal(actual, {field: value}, (name, identity))
    book.close()
    assert {str(identity) for identity in seen} == set(data[name]), (name, "source/export identity set")


def verify(directory, skip_resources, baseline):
    sheets = {"propExplore.xlsx": ["ExploreArea", "ExploreStage", "ExploreLevel", "ExploreRandomEvent"],
              "propExploreDispatch.xlsx": ["ExploreDispatchEvent", "ExploreDispatchSetting", "ExploreDispatchHero"],
              "propFight.xlsx": ["FightModel", "FightPlay"],
              "propHomeBuilding.xlsx": ["HomeBuilding", "HomeBuildingLevel", "HomeBuildingCost",
                                        "HomeBuildingCondition", "HomeGraveyardSetting", "HomeBuildingItem"],
              "propFunctionSystem.xlsx": ["FunctionSystem"]}
    names = [name for group in sheets.values() for name in group] + ["CommonText", "Language", "BattleEntry", "FightRule", "RecruitHero", "HeroResource", "VillageSetting"]
    data = {name: json.loads((directory / (name + "Config.bytes")).read_text(encoding="utf-8-sig"))["data"]
            for name in names}
    texts = verify_texts(data, baseline)
    for file, group in sheets.items():
        for name in group:
            verify_excel(file, name, data)
    heroes = data["ExploreDispatchHero"]
    assert set(heroes) == {identity for identity, row in data["HeroResource"].items() if row["WorldReady"]}
    assert {"125", "127", "129", "133", "138", "139", "143"} <= set(heroes)
    assert len({row["ActorID"] for row in heroes.values()}) == len(heroes)
    main = data["VillageSetting"]["1"]
    main_id = str(main["HeroID"])
    assert heroes[main_id]["ActorID"] == main["ActorID"]
    for identity in set(heroes) - {main_id}:
        recruit = data["RecruitHero"][identity]
        assert heroes[identity]["ActorID"] == recruit["ActorID"]
        for axis in "XYZ":
            assert_equal(heroes[identity], {"Return" + axis: float(recruit["End" + axis])}, ("dispatch hero", identity))

    areas = source("tbbattlearea")
    stages = source("tbbattlestage")
    levels = source("tbadventurerandomeventlevel")
    events = source("tbadventureevent")
    discoveries = source("tbadventurerandomevent")
    global_row = source("tbglobal")[0]
    monsters = {row["ID"]: row for row in source("tbmonster")}
    plays = {row["ID"]: row for row in source("tbskillplay")}
    battles = {row["ID"]: row for row in source("tbbattle")}
    original_language = {row["ID"]: row["SimpleChinese"] for row in source("tblanguage")}
    items = {row["Id"]: row for row in source("tbitem")}
    resources = set()
    for name, originals in [("ExploreArea", areas), ("ExploreStage", stages), ("ExploreLevel", levels),
                            ("ExploreDispatchEvent", events), ("ExploreRandomEvent", discoveries)]:
        assert set(data[name]) == {str(row["ID"]) for row in originals}, name
    for row in stages:
        actual = data["ExploreStage"][str(row["ID"])]
        assert_equal(actual, dict(AreaIDs=row["UnlockArea"], MinLevel=row["LevelRange"][0],
                                  MaxLevel=row["LevelRange"][1]), ("stage", row["ID"]))
        assert resolve_text(actual["NameTextID"], data) == row["Name"]
        resources.add(actual["IconPath"])
    for row in areas:
        actual = data["ExploreArea"][str(row["ID"])]
        stage = next(stage for stage in stages if row["ID"] in stage["UnlockArea"])
        required_day = max((condition["Value"] for condition in row["UnlockNeedCondition"]
                            if condition["Type"]["name"] == "ServerDay"), default=0)
        assert_equal(actual, dict(StageID=stage["ID"], MinLevel=row["LevelRange"][0], MaxLevel=row["LevelRange"][1],
                                  RequiredBossIDs=[condition["Value"] for condition in row["UnlockNeedCondition"]
                                                   if condition["Type"]["name"] == "PassedBoss"],
                                  RequiredServerDay=required_day, NeedServerOpenDay=row["NeedServerOpenDay"],
                                  BossIDs=row["Boss"], RewardItemIDs=[item["Id"] for item in row["RewardPreview"]],
                                  RewardAmounts=[item["Num"] for item in row["RewardPreview"]],
                                  FixedBossX=row["FixedBossLocation"]["X"], FixedBossY=row["FixedBossLocation"]["Y"],
                                  RandomX=[point["X"] for point in row["RandomEventLocation"]],
                                  RandomY=[point["Y"] for point in row["RandomEventLocation"]],
                                  InitAdventurePoint=row["InitAdventurePoint"]), ("area", row["ID"]))
        assert resolve_text(actual["NameTextID"], data) == row["Name"]
        assert len(actual["RequiredBossTextIDs"]) == len(actual["RequiredBossIDs"])
        for boss_id, text_id in zip(actual["RequiredBossIDs"], actual["RequiredBossTextIDs"]):
            battle = battles[boss_id]
            original_description = original_language.get(battle["SceneName"], battle["SceneName"]) \
                + original_language.get(battle["BattleName"], battle["BattleName"]) + "通关"
            assert resolve_text(text_id, data) == original_description, ("original area boss description", row["ID"], boss_id)
        assert Path(actual["MapPath"]).stem == row["AreaBattleMap"].split("/")[-1]
        assert Path(actual["DetailScene"]).stem == row["AreaDetailScene"].split("/")[-1]
        resources.update(actual[field] for field in ["MapPath", "DetailScene", "IconPath"])
    for row in levels:
        actual = data["ExploreLevel"][str(row["ID"])]
        next_id = next((candidate["ID"] for candidate in levels if candidate["AreaId"] == row["AreaId"]
                        and candidate["Level"] == row["Level"] + 1), 0)
        assert_equal(actual, dict(AreaID=row["AreaId"], Level=row["Level"], NextID=next_id,
                                  CostItemID=row["UpgradeNeed"]["Id"], CostAmount=row["UpgradeNeed"]["Num"],
                                  QualityWeights=[weight["Num"] for weight in row["Weight"]],
                                  RewardItemIDs=[item["Id"] for item in row["Reward"]],
                                  RewardAmounts=[item["Num"] for item in row["Reward"]],
                                  AllowUpgrade=next_id != 0, RequiredTaskID=60756), ("level", row["ID"]))
    for row in events:
        actual = data["ExploreDispatchEvent"][str(row["ID"])]
        kind = row["EventType"]["name"]
        monster_id = row["TypeEffect"]["MonsterId"] if row["TypeEffect"] else 0
        if monster_id:
            reward_id = 0
        else:
            area = next(area for area in areas if area["ID"] == row["AreaId"])
            reward_id = area["RewardPreview"][["HerbPicking", "Fishing", "Mining"].index(kind)]["Id"]
        assert_equal(actual, dict(AreaID=row["AreaId"], EventType=row["EventType"]["value"], Weight=row["Weight"],
                                  ExecuteSeconds=global_row["AdventureEventExecuteTime"][kind] / 1000,
                                  MonsterID=monster_id, RewardItemID=reward_id, RewardAmount=1 if reward_id else 0),
                     ("event", row["ID"]))
    groups = {group["ID"]: group for group in source("tbmonstergroup")}
    assert len(discoveries) == len(data["ExploreRandomEvent"]) == 223
    for row in discoveries:
        actual = data["ExploreRandomEvent"][str(row["ID"])]
        battle = battles[row["TypeEffect"]["BattleId"]]
        assert_equal(actual, dict(AreaID=row["AreaId"], Quality=row["Quality"], BattleID=battle["ID"],
                                  CostItemID=battle["BattleGroupCost"]["Id"], CostAmount=battle["BattleGroupCost"]["Num"],
                                  RewardItemIDs=[item["Id"] for item in row["Reward"]],
                                  RewardAmounts=[item["Num"] for item in row["Reward"]],
                                  ConsumerAvailable=True, RequiredTaskID=60432), ("discovery", row["ID"]))
        stage = str(actual["BattleID"])
        entry = data["BattleEntry"][stage]
        assert entry["Mode"] == 1 and entry["AreaID"] == row["AreaId"]
        room = data["FightRule"][stage]["RoomPath"]
        assert Path(room).stem == battle["Scene"]
        resources.add(room)
        ids = [member["Id"] for kind in ("NormalMonsterGroup", "EliteMonsterGroup")
               for group in battle[kind] for member in groups[group]["Monster"]]
        assert len(ids) == len(set(ids)) == 7
        for identity in ids:
            model = data["FightModel"][str(identity)]
            assert model["DisplayHeight"] > 0 and model["AttackPlayID"] == monsters[identity]["AttackPlayId"]
            assert str(model["AttackPlayID"]) in data["FightPlay"]
        resources.add(actual["IconPath"])
    monster_ids = sorted({row["TypeEffect"]["MonsterId"] for row in events if row["TypeEffect"]})
    for identity in monster_ids:
        row = monsters[identity]
        attributes = {attribute["AttributeID"]: attribute["Min"] for attribute in row["BaseAttributeRange"]}
        assert all(attribute["Min"] == attribute["Max"] for attribute in row["BaseAttributeRange"])
        assert row["Skill"] == row["DropItem"] == [] and row["Gold"] == row["Fame"] == row["Exp"] == 0
        model = data["FightModel"][str(identity)]
        assert_equal(model, dict(AttackPlayID=row["AttackPlayId"], SkillID=0, SkillPlayID=0, EnemyAttack=attributes[4100],
                                 EnemyHealth=attributes[4101], EnemyArmor=attributes[4107], Gold=0,
                                 Level=row["MonsterLevel"], Column=row["Column"], IsBoss=False, IsElite=False), identity)
        original = plays[row["AttackPlayId"]]
        actual = data["FightPlay"][str(row["AttackPlayId"])]
        assert_equal(actual, dict(Clip=original["Animations"][0]["Name"], Duration=original["Animations"][0]["Time"],
                                  HitTimes=original["HitTimes"], DamageDelay=original["DamageTimes"],
                                  AdditionalTime=original["AdditionalTime"], Projectile=int(original["FireBullet"])), identity)
        cast = original["Particles"][0] if original["Particles"] else None
        bullet = original["BulletParam"]
        assert_equal(actual, dict(SourceCastDelay=cast["Delay"] if cast else 0,
                                  BulletDelay=bullet["FireTime"][0] if bullet else 0,
                                  BulletMoveTime=bullet["MoveTime"] if bullet else 0), identity)
        for axis in "XYZ":
            assert_equal(actual, {"SourceCast" + axis: cast["Offset"][axis] if cast else 0,
                                  "Hit" + axis: original["HitParticle"]["Offset"][axis],
                                  "BulletStart" + axis: bullet["StartOffset"][axis] if bullet else 0,
                                  "BulletEnd" + axis: bullet["EndOffset"][axis] if bullet else 0}, identity)
        model_name = row["Model"][0].split("/")[-1]
        prefix = "Assets/Data/Widgets/Explore/Models/" + model_name + "/"
        resources.update(prefix + part for part in ["Skeleton.asset", "Atlas.asset", model_name + ".png",
                                                     model_name + ".skel.bytes", model_name + ".atlas.txt"])
    rule_id = data["ExploreDispatchSetting"]["1"]["HuntingRuleID"]
    assert rule_id == 101004 and data["FightRule"][str(rule_id)]["Version"] == 3
    material_ids = {item["Id"] for area in areas for item in area["RewardPreview"]}
    required_items = set(material_ids)
    required_items |= {row["UpgradeNeed"]["Id"] for row in levels}
    required_items |= {item["Id"] for row in levels for item in row["Reward"]}
    for identity in required_items:
        actual = data["HomeBuildingItem"][str(identity)]
        assert actual["IconSource"] == items[identity]["Icon"]
        if identity in material_ids:
            frame = "Assets/Data/Widgets/Common/Icons/common_bg_" + str(21 + items[identity]["Quality"]["value"]) + ".png"
            assert actual["QualityFramePath"] == frame, ("original material quality frame", identity, frame)
        for field in ["IconPath", "SmallIconPath", "QualityFramePath"]:
            if actual.get(field):
                resources.add(actual[field])
        for field in ["NameTextID", "DescriptionTextID"]:
            assert resolve_text(actual[field], data) == items[identity]["Name" if field == "NameTextID" else "Desc"]

    sanctuary = [row for row in source("tbbuildinglevel") if row["ID"] // 1000 == 60005]
    assert len(sanctuary) == 10
    for row in sanctuary:
        actual = data["HomeBuildingLevel"][str(row["ID"])]
        assert_equal(actual, dict(BuildingID=60005, Level=row["Level"], Power=row["BuildingPower"],
                                  Model=row["ModelPath"], BuildSeconds=row["BuildingUpNeedTime"],
                                  Capacity=row["Effect"]["PeopleNum"], ReviveSeconds=row["Effect"]["CdSec"],
                                  ReviveHealthPercent=row["Effect"]["HP"]), row["ID"])
        actual_costs = sorted((item for item in data["HomeBuildingCost"].values() if item["LevelID"] == row["ID"]),
                              key=lambda item: item["ID"])
        assert [(item["ItemID"], item["Amount"]) for item in actual_costs] == [(item["Id"], item["Num"]) for item in row["BuildingUpCost"]]
        actual_conditions = sorted((item for item in data["HomeBuildingCondition"].values()
                                     if item["OwnerKind"] == 2 and item["OwnerID"] == row["ID"]), key=lambda item: item["ID"])
        assert [(item["Type"], item["Value"]) for item in actual_conditions] == [
            (item["Type"]["value"], item["Value"]) for item in row["BuildingUpCondition"]]
    assert_equal(data["HomeGraveyardSetting"]["60005"], dict(GoldID=global_row["CoinsId"],
                  SpeedUpCost=global_row["ReviveSpeedUpCost"], MoveSpeedTimes=1), "sanctuary setting")
    assert_equal(data["HomeBuildingCondition"]["10411"], dict(OwnerKind=1, OwnerID=1041, Type=6, Value=60101), "feature1041")
    assert data["FunctionSystem"]["10013"]["ClassType"] == "GraveyardSystem"
    missing = [path for path in sorted(resources) if not (ROOT / "client" / path).is_file()
               or not Path(str(ROOT / "client" / path) + ".meta").is_file()]
    report = dict(dataStatus="passed", resourceStatus="not_checked" if skip_resources else "failed" if missing else "passed",
                  status="passed" if skip_resources or not missing else "failed", scope="configuration-only",
                  originalCounts=dict(areas=20, stages=4, levels=193, events=80, discoveries=223, huntingMonsters=20,
                                      huntingPlays=20, sanctuaryLevels=10),
                  configuredHeroPool=7, maximumConcurrentJourneys=6,
                  originalMaterialQualityFrames=len(material_ids),
                  originalAreaBossDescriptions=sum(len(row["RequiredBossTextIDs"]) for row in data["ExploreArea"].values()),
                  resourceChecksSkipped=skip_resources, requiredResourceCount=len(resources), missingResources=missing,
                  commonTextValidation=texts,
                  sourceHashes={name: hashlib.sha256((SOURCES / (name + ".json")).read_bytes()).hexdigest()
                                for name in ["tbbattlearea", "tbbattlestage", "tbadventurerandomeventlevel", "tbadventureevent",
                                             "tbadventurerandomevent", "tbglobal", "tbmonster", "tbskillplay", "tbitem", "tbbuildinglevel",
                                             "tbbattle", "tblanguage"]},
                  limitation="Source and Excel fidelity do not sign world arrival, persisted results, UI dynamics or independent acceptance.")
    return report


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--output", type=Path)
    parser.add_argument("--report", type=Path)
    parser.add_argument("--skip-resource-files", action="store_true")
    parser.add_argument("--baseline-common-text", type=Path,
                        help="Full pre-change workbook used to prove every old alias, NumID and value remains intact.")
    args = parser.parse_args()
    directory = args.output / "json" if args.output else ROOT / "client/Assets/Data/Jsons/Excels"
    baseline = args.baseline_common_text
    protected = ROOT / "client/Library/GameCLI/ExploreSystem/configuration/before-regions-source/propCommonText.xlsx"
    if baseline is None and protected.is_file():
        baseline = protected
    report = verify(directory, args.skip_resource_files, baseline)
    if args.report:
        args.report.parent.mkdir(parents=True, exist_ok=True)
        args.report.write_text(json.dumps(report, ensure_ascii=False, indent=2), encoding="utf8")
    print(json.dumps(report, ensure_ascii=False))
    if report["status"] != "passed":
        raise SystemExit(1)


if __name__ == "__main__":
    main()
