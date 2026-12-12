"""Merge reviewed original growth rows through the existing UnityCLI Excel authoring workflow."""
import argparse
import datetime
import hashlib
import importlib.util
import json
from pathlib import Path
import subprocess


def prepare(root, assets):
    specification = importlib.util.spec_from_file_location(
        "existing_region_configuration", root / "tools/explore-system/configuration/prepare_regions.py")
    existing = importlib.util.module_from_spec(specification)
    specification.loader.exec_module(existing)
    source = existing.read_source
    sheet = existing.read_sheet
    original_buildings = {row["ID"]: row for row in source("tbbuilding")}
    original_levels = source("tbbuildinglevel")
    guild = {row["ID"]: row for row in source("tbguildlevel")}
    tasks = {row["TaskID"]: row for row in source("tbtask")}
    battles = {row["ID"]: row for row in source("tbbattle")}
    areas = {row["ID"]: row for row in source("tbbattlearea")}
    items = {row["Id"]: row for row in source("tbitem")}
    features = {row["ID"]["value"]: row for row in source("tbfeatureunlock")}
    previous_text = {row["ID"]: row for row in sheet("propCommonText.xlsx", "CommonText")}
    text_ids = {alias: row["NumID"] for alias, row in previous_text.items()}
    contexts = {alias: row["Context"] for alias, row in previous_text.items()}
    used = {row["NumID"]: alias for alias, row in previous_text.items()}
    additions = []
    next_number = 360200

    def text(alias, context, identity=None):
        nonlocal next_number
        if alias in text_ids:
            assert contexts[alias] == context, (alias, "Existing text differs")
            return text_ids[alias]
        if identity is None:
            while next_number in used:
                next_number += 1
            identity = next_number
            next_number += 1
        assert 360000 <= identity < 370000 and identity not in used, (alias, identity)
        used[identity] = alias
        text_ids[alias] = identity
        contexts[alias] = context
        additions.append(dict(ID=alias, NumID=identity, Context=context))
        return identity

    labels = {
        "TEXT_BUILDING_LEVEL_NAME": "Lv.{0} {1}",
        "TEXT_BUILDING_MAXIMUM": "已满级",
        "TEXT_BUILDING_CONFIGURATION_MISSING": "建筑配置不可用",
        "TEXT_BUILDING_NOT_AVAILABLE": "建筑尚未开放",
        "TEXT_BUILDING_MATERIAL_COST": "{0} × {1}",
        "TEXT_BUILDING_FORMULA_UNLOCKED": "已解锁配方",
        "TEXT_SETTLEMENT_CHANGED": "村庄等级已改变，请重新确认",
        "TEXT_SETTLEMENT_DEPLOY_CAPACITY": "村庄可驻扎{0}人",
        "TEXT_SETTLEMENT_HERO_LIMIT": "英雄可升{0}级",
        "TEXT_SETTLEMENT_TAX_RATE": "税率提升至{0}%",
    }
    for index, (alias, context) in enumerate(labels.items()):
        text(alias, context, 360100 + index)

    def description(condition):
        kind, value = condition["Type"]["name"], condition["Value"]
        if kind == "ChapterTask":
            context = "完成章节任务" + tasks[value]["TaskName"]
        elif kind == "GuildLevel":
            context = "村庄达到" + guild[value]["VllageName"]
        elif kind == "MapId":
            context = "到达" + areas[value]["Name"]
        elif kind == "PassedBoss":
            context = battles[value]["SceneName"] + battles[value]["BattleName"] + "通关"
        else:
            raise ValueError((kind, value))
        return text("TEXT_BUILDING_REQUIREMENT_" + kind.upper() + "_" + str(value), context)

    building_rows = []
    for identity in [60002, 60003, 60016]:
        row = original_buildings[identity]
        if identity == 60002:
            continue
        building_rows.append(dict(ID=identity, FeatureID=row["Feature"]["value"],
            NameTextID=text("TEXT_BUILDING_NAME_" + str(identity), row["Name"]),
            NpcNameTextID=text("TEXT_BUILDING_NPC_" + str(identity), row["NPCName"]),
            InitialModel=row["InitialModelPath"], EntryGuideID=row["JumpType"],
            ConversationID=row["GuideConversationID"]))
    level_rows, costs, conditions = [], [], []
    for row in original_levels:
        identity = row["ID"] // 1000
        if identity in [60005, 60017, 60018]:
            level_rows.append(dict(ID=row["ID"], NormalFormula=[],
                PopupDelayMilliseconds=row["PopupInterfaceDelayTime"]))
            continue
        if identity not in [60002, 60003, 60016]:
            continue
        assert row["BuildingUpNeedTime"] == 0
        level_rows.append(dict(ID=row["ID"], BuildingID=identity, Level=row["Level"],
            Power=row["BuildingPower"], Model=row["ModelPath"], BuildSeconds=0,
            PricePercent=0, CutSeconds=0, Capacity=0, JumpGuideID=row["JumpType"],
            NormalFormula=row["Effect"]["NormalFormula"], PopupDelayMilliseconds=row["PopupInterfaceDelayTime"]))
        costs.extend(dict(ID=row["ID"] * 10 + index, LevelID=row["ID"], ItemID=cost["Id"], Amount=cost["Num"])
            for index, cost in enumerate(row["BuildingUpCost"], 1))
        conditions.extend(dict(ID=row["ID"] * 10 + index, OwnerKind=2, OwnerID=row["ID"],
            Type=condition["Type"]["value"], Value=condition["Value"], DescriptionTextID=description(condition))
            for index, condition in enumerate(row["BuildingUpCondition"], 1))
    for identity in [60002, 60003, 60016]:
        feature_id = original_buildings[identity]["Feature"]["value"]
        conditions.extend(dict(ID=feature_id * 10 + index, OwnerKind=1, OwnerID=feature_id,
            Type=condition["Type"]["value"], Value=condition["Value"], DescriptionTextID=description(condition))
            for index, condition in enumerate(features[feature_id]["UnlockNeedCondition"], 1))

    formulas = []
    request = json.loads(assets.read_text(encoding="utf8"))
    assert request["count"] == len(request["assets"]) == 126
    for asset in request["assets"]:
        item = items[asset["id"]]
        assert item["Icon"] == asset["iconSource"]
        for name, key in [("source", "sha256"), ("metadataSource", "metadataSHA256")]:
            assert hashlib.sha256(Path(asset[name]).read_bytes()).hexdigest() == asset[key]
        row = dict(asset["configuration"])
        row["NameTextID"] = text("TEXT_BUILDING_FORMULA_NAME_" + str(row["ID"]), item["Name"])
        formulas.append(row)
    assert {row["ID"] for row in formulas} == {
        identity for row in level_rows for identity in row["NormalFormula"]}

    village_rows = []
    current_village = {row["ID"]: row for row in sheet("propVillage.xlsx", "HomeSettlement")}
    for identity, original in guild.items():
        row = {name: original[name] for name in
               ["HeroInitLevel", "HeroMaxLevel", "SupplyMax", "AdventureTeamNum", "Goods"]}
        row["ID"] = identity
        row["UnlockDescriptionTextIDs"] = [text("TEXT_SETTLEMENT_UNLOCK_" + str(identity) + "_" + str(index), value)
            for index, value in enumerate(original["UnlockDesc"], 1)]
        next_level = guild.get(identity + 1, original)
        for slot, (name, pattern) in enumerate([
                ("DeployHero", "村庄可驻扎{0}人"), ("HeroMaxLevel", "英雄可升{0}级"),
                ("Tax", "税率提升至{0}%")], 1):
            if current_village[identity]["Benefit" + str(slot) + "TextID"]:
                row["Benefit" + str(slot) + "TextID"] = text(
                    "TEXT_SETTLEMENT_ACTUAL_BENEFIT_" + str(identity) + "_" + str(slot),
                    pattern.format(next_level[name]))
        village_rows.append(row)

    def entry(file, name, fields, rows):
        return dict(file=file, sheet=name, fields=fields, rows=rows)

    plan = dict(schema="miniwow-building-growth-configuration/1", sourceHashes={name:
        hashlib.sha256((existing.TABLES / (name + ".json")).read_bytes()).hexdigest()
        for name in ["tbbuilding", "tbbuildinglevel", "tbfeatureunlock", "tbguildlevel", "tbitem", "tbtask"]},
        differences={"benefits": "Actual next-level DeployHero/HeroMaxLevel/Tax replaces inconsistent static text; original text rows retained.",
                     "futureContracts": "Hero/supply/team/goods outputs do not claim completed future consumers."},
        sheets=[entry("propHomeBuilding.xlsx", "HomeBuilding", [], building_rows),
            entry("propHomeBuilding.xlsx", "HomeBuildingLevel", [("NormalFormula", "List<int>"),
                ("PopupDelayMilliseconds", "int")], level_rows),
            entry("propHomeBuilding.xlsx", "HomeBuildingCost", [], costs),
            entry("propHomeBuilding.xlsx", "HomeBuildingCondition", [], conditions),
            entry("propHomeBuilding.xlsx", "HomeBuildingFormula", [("ID", "int"), ("NameTextID", "int"),
                ("IconPath", "string"), ("OriginalWidth", "int"), ("OriginalHeight", "int"),
                ("OffsetX", "int"), ("OffsetY", "int"), ("PackedWidth", "int"), ("PackedHeight", "int")], formulas),
            entry("propVillage.xlsx", "HomeSettlement", [("HeroInitLevel", "int"), ("HeroMaxLevel", "int"),
                ("SupplyMax", "int"), ("AdventureTeamNum", "int"), ("Goods", "List<int>"),
                ("UnlockDescriptionTextIDs", "List<int>")], village_rows),
            entry("propFunctionSystem.xlsx", "FunctionSystem", [],
                [dict(ID=10014, NumID=10014, ClassType="BuildingSystem", InstallOnStartup=0, Active=1)]),
            entry("propCommonText.xlsx", "CommonText", [], additions)])
    return existing, plan


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--project-root", required=True, type=Path)
    parser.add_argument("--assets", required=True, type=Path)
    parser.add_argument("--apply", action="store_true")
    parser.add_argument("--output", type=Path)
    args = parser.parse_args()
    root = args.project_root.resolve()
    identity = json.loads((root / "client/ProjectSettings/GameCLIProject.json").read_text(encoding="utf-8-sig"))
    assert identity["projectId"] == "p-fac9bb57-0a72-4db3-9f48-7d42e95f37a3"
    assert identity["unityProjectId"] == "83c29c9f-21c1-4597-9691-6707ca146fa7"
    output = args.output or root / "client/Library/GameCLI/BuildingSystem/configuration" \
        / datetime.datetime.now().strftime("%Y%m%d-%H%M%S")
    output.mkdir(parents=True, exist_ok=True)
    existing, plan = prepare(root, args.assets.resolve())
    (output / "growth-plan.json").write_text(json.dumps(plan, ensure_ascii=False, indent=2), encoding="utf8")
    if args.apply:
        response = subprocess.run([str(root / "client/Library/UnityCLI/UnityCLI.exe"),
            "--project", str(root / "client"), "--format", "json", "run", "status"],
            capture_output=True, encoding="utf8", timeout=90, check=True)
        status = json.loads(response.stdout)
        assert status["ok"] and not status["data"]["isPlaying"] \
            and not status["data"]["isPlayingOrWillChangePlaymode"], "Growth authoring requires the stopped Editor lease."
        existing.apply_plan(plan, output)
    print(json.dumps(dict(output=str(output), applied=args.apply,
        counts={entry["sheet"]: len(entry["rows"]) for entry in plan["sheets"]})))


if __name__ == "__main__":
    main()
