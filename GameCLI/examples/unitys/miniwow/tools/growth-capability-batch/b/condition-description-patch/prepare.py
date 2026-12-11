"""Prepare a frozen-input-safe building condition description correction in B only."""
from pathlib import Path
import difflib
import hashlib
import json
import openpyxl

folder = Path(__file__).resolve().parent
root = folder.parents[3]


def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def read_table(name):
    return json.loads((root / "client/Assets/Data/Jsons/Excels" / (name + ".bytes")).read_text(encoding="utf-8-sig"))["data"]


def original_table(name):
    return json.loads((root / "research/config-study/tables" / (name + ".json")).read_text(encoding="utf-8-sig"))


texts = read_table("CommonTextConfig")
language = read_table("LanguageConfig")


def text(identity):
    return language[texts[str(identity)]["Context"]]


battles = read_table("BattleEntryConfig")
original_battles = {row["ID"]: row for row in original_table("tbbattle")}
battle_evidence = []
for identity in [101001, 101002, 101003, 101004]:
    row = battles[str(identity)]
    source = original_battles[identity]
    assert text(row["TitleTextID"]) == source["SceneName"]
    assert text(row["NameTextID"]) == source["BattleName"]
    battle_evidence.append({"ID": identity, "sourceSceneName": source["SceneName"],
        "sourceBattleName": source["BattleName"], "TitleTextID": row["TitleTextID"],
        "NameTextID": row["NameTextID"], "AreaTitleTextID": row["AreaTitleTextID"],
        "actualAreaTitle": text(row["AreaTitleTextID"])})
settlements = read_table("HomeSettlementConfig")
original_settlements = {row["ID"]: row for row in original_table("tbguildlevel")}
settlement_evidence = []
for identity in [1, 2]:
    row = settlements[str(identity)]
    assert text(row["NameTextID"]) == original_settlements[identity]["VllageName"]
    settlement_evidence.append({"ID": identity, "NameTextID": row["NameTextID"], "name": text(row["NameTextID"])})
tasks = read_table("TaskConfig")
original_tasks = {row["TaskID"]: row for row in original_table("tbtask")}
task_evidence = []
for identity in [60220, 60756, 60860, 60861]:
    assert tasks[str(identity)]["Name"] == original_tasks[identity]["TaskName"]
    task_evidence.append({"ID": identity, "Name": tasks[str(identity)]["Name"]})
source_book = root / "config/propCommonText.xlsx"
book = openpyxl.load_workbook(source_book, read_only=False, data_only=False)
source_rows = [list(row) for row in book["CommonText"].iter_rows(values_only=True)
               if row[0] == "TEXT_BUILDING_BOSS_REQUIREMENT"]
book.close()
new_template = "升级条件: <color=#FD2B2B>{0}{1}通关</color>"
contract = {"workbook": "config/propCommonText.xlsx", "sheet": "CommonText", "operation": "set-existing-row",
    "key": {"ID": "TEXT_BUILDING_BOSS_REQUIREMENT"},
    "values": {"ID": "TEXT_BUILDING_BOSS_REQUIREMENT", "NumID": 92130154, "Context": new_template},
    "previousExportedText": text(92130154), "sourceWorkbookSha256": sha(source_book),
    "actualSourceRows": source_rows,
    "instructions": "M must confirm the authoritative frozen Excel source, update that source through the existing formal Excel workflow, then export normally. Preserve alias and NumID; do not edit generated C#/bytes/LanguageConfig. No Excel is changed by this B package.",
    "existingGuildLevelTemplate": {"NumID": 309150, "Context": text(309150)},
    "existingChapterTaskTemplate": {"NumID": 309161, "Context": text(309161)}}
(folder / "TEXT-CONTRACT.json").write_text(json.dumps(contract, ensure_ascii=False, indent=2), encoding="utf-8")
evidence = {"referenceMethods": ["research/code-study/managed/decompiled/HotUpdate/Zombie/PlayerProxy.cs:GetConditionDesc",
    "research/code-study/managed/decompiled/HotUpdate/Zombie/UIBuildingPanel.cs:Refresh"],
    "battles": battle_evidence, "settlements": settlement_evidence, "tasks": task_evidence,
    "expected101004": new_template.format(original_battles[101004]["SceneName"], original_battles[101004]["BattleName"]),
    "expectedGuildLevel2": text(309150).format(text(settlements["2"]["NameTextID"])),
    "expectedChapterTask60220": text(309161).format(tasks["60220"]["Name"]),
    "difference": "AreaTitleTextID identifies 新生平原, whereas TitleTextID precisely carries the original battle SceneName 霍尔山. Reuse TitleTextID + NameTextID without adding configuration fields or exposing IDs.",
    "sourceHashes": {str(path.relative_to(root)): sha(path) for path in [
        root / "research/code-study/managed/decompiled/HotUpdate/Zombie/PlayerProxy.cs",
        root / "research/code-study/managed/decompiled/HotUpdate/Zombie/UIBuildingPanel.cs",
        root / "research/config-study/tables/tbbattle.json",
        root / "research/config-study/tables/tbguildlevel.json",
        root / "research/config-study/tables/tbtask.json",
        root / "client/Assets/Data/Jsons/Excels/BattleEntryConfig.bytes",
        root / "client/Assets/Data/Jsons/Excels/HomeSettlementConfig.bytes",
        root / "client/Assets/Data/Jsons/Excels/TaskConfig.bytes",
        root / "client/Assets/Data/Jsons/Excels/CommonTextConfig.bytes",
        root / "client/Assets/Data/Jsons/Excels/LanguageConfig.bytes"]}}
(folder / "SOURCE-EVIDENCE.json").write_text(json.dumps(evidence, ensure_ascii=False, indent=2), encoding="utf-8")
ui_path = "client/Assets/Scripts/Systems/Blacksmith/UI/UIBlacksmith.cs"
editor_path = "client/Assets/Editor/MiniwowBuildingGrowthSetup.cs"
changes = []
before = (root / ui_path).read_text(encoding="utf-8-sig")
old = '''        if (requirement != null)
            vm.UpgradeRequirement = requirement.Type == (int)HomeBuildingConditionType.PassedBoss
                ? string.Format(CommonText.Get(Config.Excel.TEXT_BUILDING_BOSS_REQUIREMENT), requirement.Value)
                : string.Format(CommonText.Get(Config.Excel.TEXT_BUILDING_TASK_REQUIREMENT), requirement.Value);'''
new = '''        if (requirement != null)
        {
            switch ((HomeBuildingConditionType)requirement.Type)
            {
                case HomeBuildingConditionType.PassedBoss:
                    var battle = Config.Excel.battleEntryConfig[requirement.Value];
                    vm.UpgradeRequirement = string.Format(CommonText.Get(Config.Excel.TEXT_BUILDING_BOSS_REQUIREMENT),
                        CommonText.Get(battle.TitleTextID), CommonText.Get(battle.NameTextID));
                    break;
                case HomeBuildingConditionType.GuildLevel:
                    vm.UpgradeRequirement = string.Format(CommonText.Get(Config.Excel.TEXT_BUILDING_REQUIREMENT),
                        CommonText.Get(Config.Excel.homeSettlementConfig[requirement.Value].NameTextID));
                    break;
                case HomeBuildingConditionType.ChapterTask:
                    vm.UpgradeRequirement = string.Format(CommonText.Get(Config.Excel.TEXT_BUILDING_TASK_REQUIREMENT),
                        Config.Excel.taskConfig[requirement.Value].Name);
                    break;
            }
        }'''
assert before.count(old) == 1
changes.append((ui_path, before, before.replace(old, new)))
before = (root / editor_path).read_text(encoding="utf-8-sig")
old = '            requirement.color = new Color32(253, 43, 43, 255);'
new = '            requirement.color = new Color32(255, 245, 228, 255);'
assert before.count(old) == 1
changes.append((editor_path, before, before.replace(old, new)))
patch = []
files = []
for path, before, after in changes:
    destination = folder / "candidate" / path
    destination.parent.mkdir(parents=True, exist_ok=True)
    destination.write_text(after, encoding="utf-8", newline="\n")
    files.append({"path": path, "baseSha256": sha(root / path), "candidateSha256": sha(destination)})
    git_path = "GameCLI/examples/unitys/miniwow/" + path
    patch.extend(difflib.unified_diff(before.splitlines(keepends=True), after.splitlines(keepends=True),
        fromfile="a/" + git_path, tofile="b/" + git_path))
(folder / "condition-description.patch").write_text("".join(patch), encoding="utf-8", newline="\n")
(folder / "manifest.json").write_text(json.dumps({"files": files,
    "patchSha256": sha(folder / "condition-description.patch")}, indent=2), encoding="utf-8")
print(json.dumps({"files": files, "expected101004": evidence["expected101004"],
    "sourceWorkbookContainsAlias": bool(source_rows)}, ensure_ascii=True))
