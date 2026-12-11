"""Prepare reviewed exploration rows; apply business cells only through the installed UnityCLI.

The default command writes a proposal under Library and never edits product workbooks.
The integration owner may pass --apply while holding the shared configuration/editor queue.
"""
import argparse
import datetime
import hashlib
import json
from pathlib import Path
import subprocess

from openpyxl import load_workbook


ROOT = Path(__file__).resolve().parents[3]
TABLES = ROOT / "research/config-study/tables"


def read_source(name):
    return json.loads((TABLES / (name + ".json")).read_text(encoding="utf8"))


def read_sheet(file, sheet):
    book = load_workbook(ROOT / "config" / file, read_only=False, data_only=True)
    if sheet not in book.sheetnames:
        book.close()
        return []
    values = list(book[sheet].values)
    fields = values[1]
    rows = [{name: value for name, value in zip(fields, row) if name is not None}
            for row in values[3:] if row[0] is not None]
    book.close()
    return rows


def field_schema(file, sheet):
    book = load_workbook(ROOT / "config" / file, read_only=False, data_only=True)
    values = list(book[sheet].values)
    schema = list(zip(values[1], values[2]))
    book.close()
    return schema


def build_plan():
    areas = read_source("tbbattlearea")
    stages = read_source("tbbattlestage")
    levels = read_source("tbadventurerandomeventlevel")
    events = read_source("tbadventureevent")
    discoveries = read_source("tbadventurerandomevent")
    global_row = read_source("tbglobal")[0]
    monsters = {row["ID"]: row for row in read_source("tbmonster")}
    plays = {row["ID"]: row for row in read_source("tbskillplay")}
    battles = {row["ID"]: row for row in read_source("tbbattle")}
    items = {row["Id"]: row for row in read_source("tbitem")}
    assert (len(areas), len(stages), len(levels), len(events), len(discoveries)) == (20, 4, 193, 80, 223)
    assert {condition["Type"]["name"] for area in areas for condition in area["UnlockNeedCondition"]} \
        == {"PassedBoss", "ServerDay"}

    old_text = {row["ID"]: row for row in read_sheet("propCommonText.xlsx", "CommonText")}
    text_ids = {key: row["NumID"] for key, row in old_text.items()}
    text_rows = []
    next_text = max(text_ids.values())

    def text(alias, value):
        nonlocal next_text
        if alias not in text_ids:
            next_text += 1
            text_ids[alias] = next_text
            text_rows.append(dict(ID=alias, NumID=next_text, Context=value))
        return text_ids[alias]

    texts = {
        "TEXT_EXPLORE_CONSUMER_UNAVAILABLE": "该品质副本的搜索、战斗与掉落尚未交付",
        "TEXT_EXPLORE_AREA_LOCK_BATTLE": "{0}解锁",
        "TEXT_EXPLORE_AREA_LOCK_TIME": "{0}后解锁",
        "TEXT_EXPLORE_AREA_LEVEL_RANGE": "Lv:{0}-{1}",
        "TEXT_EXPLORE_AREA_CURRENT": "探索中",
        "TEXT_EXPLORE_AREA_CLEARED": "已通关",
        "TEXT_EXPLORE_HEALTH": "{0}/{1}",
        "TEXT_EXPLORE_POWER": "行动力：{0}/{1}",
    }
    for alias, value in texts.items():
        text(alias, value)

    area_fields = [("ID", "int"), ("StageID", "int"), ("NameTextID", "int"), ("MinLevel", "int"),
                   ("MaxLevel", "int"), ("MapPath", "string"), ("DetailScene", "string"),
                   ("IconPath", "string"), ("RequiredBossIDs", "List<int>"), ("RequiredServerDay", "int"),
                   ("NeedServerOpenDay", "int"), ("BossIDs", "List<int>"), ("RewardItemIDs", "List<int>"),
                   ("RewardAmounts", "List<int>"), ("FixedBossX", "float"), ("FixedBossY", "float"),
                   ("RandomX", "List<float>"), ("RandomY", "List<float>"), ("InitAdventurePoint", "int")]
    area_rows = []
    for row in areas:
        stage = next(stage for stage in stages if row["ID"] in stage["UnlockArea"])
        required_days = [condition["Value"] for condition in row["UnlockNeedCondition"]
                         if condition["Type"]["name"] == "ServerDay"]
        area_rows.append(dict(
            ID=row["ID"], StageID=stage["ID"], NameTextID=text("TEXT_EXPLORE_AREA_NAME_" + str(row["ID"]), row["Name"]),
            MinLevel=row["LevelRange"][0], MaxLevel=row["LevelRange"][1],
            MapPath="Assets/Data/Widgets/Explore/Maps/" + row["AreaBattleMap"].split("/")[-1] + ".png",
            DetailScene="Assets/Data/Widgets/Explore/Scenes/" + row["AreaDetailScene"].split("/")[-1] + ".prefab",
            IconPath="Assets/Data/Widgets/Explore/Images/" + row["AreaIcon"].split("/")[-1] + ".png",
            RequiredBossIDs=[condition["Value"] for condition in row["UnlockNeedCondition"]
                             if condition["Type"]["name"] == "PassedBoss"],
            RequiredServerDay=max(required_days, default=0), NeedServerOpenDay=row["NeedServerOpenDay"],
            BossIDs=row["Boss"], RewardItemIDs=[item["Id"] for item in row["RewardPreview"]],
            RewardAmounts=[item["Num"] for item in row["RewardPreview"]],
            FixedBossX=row["FixedBossLocation"]["X"], FixedBossY=row["FixedBossLocation"]["Y"],
            RandomX=[point["X"] for point in row["RandomEventLocation"]],
            RandomY=[point["Y"] for point in row["RandomEventLocation"]], InitAdventurePoint=row["InitAdventurePoint"]))

    stage_fields = [("ID", "int"), ("NameTextID", "int"), ("IconPath", "string"),
                    ("AreaIDs", "List<int>"), ("MinLevel", "int"), ("MaxLevel", "int")]
    stage_rows = [dict(ID=row["ID"], NameTextID=text("TEXT_EXPLORE_STAGE_NAME_" + str(row["ID"]), row["Name"]),
                       IconPath="Assets/Data/Widgets/Explore/Images/" + row["Icon"].split("/")[-1] + ".png",
                       AreaIDs=row["UnlockArea"], MinLevel=row["LevelRange"][0], MaxLevel=row["LevelRange"][1])
                  for row in stages]

    level_rows = []
    for row in levels:
        next_row = next((candidate for candidate in levels if candidate["AreaId"] == row["AreaId"]
                         and candidate["Level"] == row["Level"] + 1), None)
        assert [weight["Id"] for weight in row["Weight"]] == list(range(5))
        level_rows.append(dict(ID=row["ID"], AreaID=row["AreaId"], Level=row["Level"],
                               NextID=next_row["ID"] if next_row else 0,
                               CostItemID=row["UpgradeNeed"]["Id"], CostAmount=row["UpgradeNeed"]["Num"],
                               QualityWeights=[weight["Num"] for weight in row["Weight"]],
                               RewardItemIDs=[reward["Id"] for reward in row["Reward"]],
                               RewardAmounts=[reward["Num"] for reward in row["Reward"]],
                               AllowUpgrade=next_row is not None, RequiredTaskID=60756))

    event_rows = []
    monster_ids = []
    material_contract = []
    for row in events:
        kind = row["EventType"]["name"]
        area = next(area for area in areas if area["ID"] == row["AreaId"])
        monster_id = row["TypeEffect"]["MonsterId"] if row["TypeEffect"] is not None else 0
        reward_id = 0
        if monster_id:
            assert kind == "Hunting"
            monster_ids.append(monster_id)
        else:
            # RewardPreview ordering is corroborated against the actual item classification.
            preview_index = {"HerbPicking": 0, "Fishing": 1, "Mining": 2}[kind]
            reward_id = area["RewardPreview"][preview_index]["Id"]
            source_item = items[reward_id]
            material_contract.append(dict(areaId=area["ID"], kind=kind, itemId=reward_id,
                                          itemType=source_item["ItemType"], source=source_item))
        event_rows.append(dict(ID=row["ID"], AreaID=row["AreaId"], EventType=row["EventType"]["value"],
                               Weight=row["Weight"], ExecuteSeconds=global_row["AdventureEventExecuteTime"][kind] / 1000,
                               RewardItemID=reward_id, RewardAmount=1 if reward_id else 0, MonsterID=monster_id))

    old_discoveries = {row["ID"]: row for row in read_sheet("propExplore.xlsx", "ExploreRandomEvent")}
    discovery_rows = []
    for row in discoveries:
        battle = battles[row["TypeEffect"]["BattleId"]]
        assert row["EventType"]["name"] == "Boss"
        old = old_discoveries.get(row["ID"])
        discovery_rows.append(dict(
            ID=row["ID"], BattleID=battle["ID"], RequiredTaskID=60432, AreaID=row["AreaId"],
            CostItemID=battle["BattleGroupCost"]["Id"], CostAmount=battle["BattleGroupCost"]["Num"],
            RewardItemIDs=[item["Id"] for item in row["Reward"]],
            RewardAmounts=[item["Num"] for item in row["Reward"]],
            IconPath=old["IconPath"] if old else "Assets/Data/Widgets/Explore/Images/" + row["Icon"].split("/")[-1] + ".png",
            Quality=row["Quality"], ConsumerAvailable=row["ID"] in [1, 2]))

    model_rows = []
    play_rows = []
    model_fields = field_schema("propFight.xlsx", "FightModel")
    play_fields = field_schema("propFight.xlsx", "FightPlay")
    source_monsters = []
    source_plays = []
    for identity in sorted(monster_ids):
        row = monsters[identity]
        assert row["Skill"] == [] and row["Gold"] == row["Fame"] == row["Exp"] == 0 and row["DropItem"] == []
        assert all(attribute["Min"] == attribute["Max"] for attribute in row["BaseAttributeRange"])
        attrs = {attribute["AttributeID"]: attribute["Min"] for attribute in row["BaseAttributeRange"]}
        model = {name: 0 for name, kind in model_fields}
        model.update(ID=identity, AttackPlayID=row["AttackPlayId"], Level=row["MonsterLevel"],
                     Column=row["Column"], EnemyAttack=attrs[4100], EnemyHealth=attrs[4101],
                     EnemyArmor=attrs[4107], Gold=row["Gold"])
        model_rows.append(model)
        source_monsters.append(row)
        play = plays[row["AttackPlayId"]]
        assert len(play["Animations"]) == 1 and len(play["Particles"]) <= 1
        animation = play["Animations"][0]
        cast = play["Particles"][0] if play["Particles"] else None
        bullet = play["BulletParam"]
        native = {name: 0 for name, kind in play_fields}
        native.update(ID=play["ID"], Clip=animation["Name"], Duration=animation["Time"],
                      HitTimes=play["HitTimes"], DamageDelay=play["DamageTimes"],
                      AdditionalTime=play["AdditionalTime"], Projectile=int(play["FireBullet"]),
                      HitAtFeet=int(play["HitPoint"]["name"] == "Foot"),
                      SourceCastDelay=cast["Delay"] if cast else 0)
        for axis in ["X", "Y", "Z"]:
            native["SourceCast" + axis] = cast["Offset"][axis] if cast else 0
            native["Hit" + axis] = play["HitParticle"]["Offset"][axis] if play["HitParticle"] else 0
            native["BulletStart" + axis] = bullet["StartOffset"][axis] if bullet else 0
            native["BulletEnd" + axis] = bullet["EndOffset"][axis] if bullet else 0
        native["BulletDelay"] = bullet["FireTime"][0] if bullet else 0
        native["BulletMoveTime"] = bullet["MoveTime"] if bullet else 0
        play_rows.append(native)
        source_plays.append(play)

    def sheet(file, name, fields, rows):
        return dict(file=file, sheet=name, fields=fields, rows=rows)

    return dict(
        schema="miniwow-explore-configuration/1",
        sourceHashes={name: hashlib.sha256((TABLES / (name + ".json")).read_bytes()).hexdigest()
                      for name in ["tbbattlearea", "tbbattlestage", "tbadventurerandomeventlevel", "tbadventureevent",
                                   "tbadventurerandomevent", "tbglobal", "tbmonster", "tbskillplay", "tbbattle", "tbitem"]},
        localRules=dict(gatherAmount=1, levelFeatureTask=60756, discoveryFeatureTask=60432,
                        deliveredDiscoveryConsumers=[1, 2], huntingRuleID=101004,
                        displayHeight="Zero means unused report appearance metadata; native detail uses original source geometry."),
        sheets=[sheet("propExplore.xlsx", "ExploreArea", area_fields, area_rows),
                sheet("propExplore.xlsx", "ExploreStage", stage_fields, stage_rows),
                sheet("propExplore.xlsx", "ExploreLevel", field_schema("propExplore.xlsx", "ExploreLevel"), level_rows),
                sheet("propExplore.xlsx", "ExploreRandomEvent", [("ConsumerAvailable", "bool")], discovery_rows),
                sheet("propExploreDispatch.xlsx", "ExploreDispatchEvent", [("MonsterID", "int")], event_rows),
                sheet("propExploreDispatch.xlsx", "ExploreDispatchSetting", [("HuntingRuleID", "int")],
                      [dict(ID=1, HuntingRuleID=101004)]),
                sheet("propFight.xlsx", "FightModel", [], model_rows),
                sheet("propFight.xlsx", "FightPlay", [], play_rows),
                sheet("propCommonText.xlsx", "CommonText", [], text_rows)],
        originalHuntingMonsters=source_monsters, originalHuntingPlays=source_plays,
        materialContract=material_contract, textIDs=text_ids)


def encode(value):
    if isinstance(value, list):
        return "{" + ",".join(str(item) for item in value) + "}"
    if isinstance(value, bool):
        return int(value)
    return value


def ensure_schema(entry):
    path = ROOT / "config" / entry["file"]
    book = load_workbook(path)
    modified = False
    if entry["sheet"] not in book.sheetnames:
        page = book.create_sheet(entry["sheet"])
        for values in [[name for name, kind in entry["fields"]]] * 2 + [[kind for name, kind in entry["fields"]]]:
            page.append(values)
        # The installed Excel CLI requires an existing data-key slot to protect the e2cs type row.
        page.cell(4, 1, entry["rows"][0]["ID"])
        modified = True
    page = book[entry["sheet"]]
    names = [cell.value for cell in page[2]]
    for name, kind in entry["fields"]:
        if name in names:
            continue
        column = len(names) + 1
        for index, value in enumerate([name, name, kind], 1):
            page.cell(index, column, value)
        names.append(name)
        modified = True
    if modified:
        book.save(path)
    book.close()


def apply_plan(plan, output):
    cli = ROOT / "client/Library/UnityCLI/UnityCLI.exe"
    actions = []
    for entry in plan["sheets"]:
        if not entry["rows"]:
            continue
        ensure_schema(entry)
        current = {row["ID"]: row for row in read_sheet(entry["file"], entry["sheet"])}
        for row in entry["rows"]:
            values = {name: encode(value) for name, value in row.items()}
            if row["ID"] not in current:
                actions.append((entry, "insert", ["--values-json", json.dumps(values, ensure_ascii=False)]))
                continue
            for field, value in values.items():
                if current[row["ID"]].get(field) != value:
                    actions.append((entry, "set", ["--key-field", "ID", "--key", str(row["ID"]),
                                                    "--field", field, "--value", str(value)]))
    for index, (entry, operation, args) in enumerate(actions):
        command = [str(cli), "--project", str(ROOT / "client"), "--format", "json", "excel", operation,
                   "--file", str(ROOT / "config" / entry["file"]), "--sheet", entry["sheet"],
                   "--header-row", "2", *args]
        for dry in [True, False]:
            process = subprocess.run(command + (["--dry-run"] if dry else []), capture_output=True,
                                     encoding="utf8", timeout=90)
            result = dict(command=command, code=process.returncode, stdout=process.stdout, stderr=process.stderr)
            (output / f"{index:04}-{operation}-{'dry' if dry else 'apply'}.json").write_text(
                json.dumps(result, ensure_ascii=False, indent=2), encoding="utf8")
            response = json.loads(process.stdout)
            if process.returncode or not response.get("ok"):
                raise RuntimeError((entry["file"], entry["sheet"], args, response))
        print(json.dumps(dict(action=index + 1, total=len(actions), file=entry["file"], sheet=entry["sheet"])), flush=True)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--apply", action="store_true", help="Apply reviewed rows through UnityCLI; integration owner only.")
    parser.add_argument("--output", type=Path)
    parser.add_argument("--only", help="Comma-separated sheet names for an early integration slice.")
    args = parser.parse_args()
    output = args.output or ROOT / "client/Library/GameCLI/ExploreSystem/configuration" / datetime.datetime.now().strftime("%Y%m%d-%H%M%S")
    output.mkdir(parents=True, exist_ok=True)
    plan = build_plan()
    if args.only:
        selected = set(args.only.split(","))
        plan["sheets"] = [entry for entry in plan["sheets"] if entry["sheet"] in selected]
        if selected != {entry["sheet"] for entry in plan["sheets"]}:
            raise ValueError("An unknown sheet was requested.")
    (output / "regions-plan.json").write_text(json.dumps(plan, ensure_ascii=False, indent=2), encoding="utf8")
    if args.apply:
        apply_plan(plan, output)
    print(json.dumps(dict(output=str(output), applied=args.apply,
                          counts={entry["sheet"]: len(entry["rows"]) for entry in plan["sheets"]}), ensure_ascii=False))


if __name__ == "__main__":
    main()
