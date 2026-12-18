"""D-PRE. Reconcile original positions, Excel, exports and production consumers, without writing game data."""
from collections import Counter, defaultdict
import csv
import hashlib
import json
from pathlib import Path
import re

import openpyxl

OUT = Path(__file__).resolve().parent
TOOLS = OUT.parent
ROOT = TOOLS.parent
CLIENT = ROOT / "client"
SRC = CLIENT / "Assets/Scripts/Systems"
AUDIT = "full-game-gap-audit/"
MW076 = "task-dialogue-guide-foundation/matrix/"
FIXED = "fixed-battle-expansion/area11-20-500/"
inputs = {}


def load(path):
    data = path.read_bytes()
    inputs[path.relative_to(ROOT).as_posix()] = hashlib.sha256(data).hexdigest()
    return data


def rows(name, key):
    data = load(TOOLS / (name + ".csv")).decode("utf-8-sig")
    records = list(csv.DictReader(data.splitlines(keepends=True)))
    table = {x[key]: x for x in records}
    assert len(table) == len(records), name
    return table


def original(name):
    return json.loads(load(ROOT / "research/config-study/tables" / (name + ".json")))


def indexed(name, key="ID"):
    records = original(name)
    data = {i[key]: i for i in records}
    assert len(data) == len(records), name
    return data


def exported(name):
    data = json.loads(load(CLIENT / "Assets/Data/Jsons/Excels" / (name + "Config.bytes")))["data"]
    return {int(k): v for k, v in data.items()}


def sheet(book, name):
    data = list(book[name].values)
    return {r[0]: dict(zip(data[1], r), row=n) for n, r in enumerate(data[3:], 4) if r[0]}


def write(name, data):
    with (OUT / (name + ".csv")).open("w", encoding="utf-8-sig", newline="") as stream:
        writer = csv.DictWriter(stream, fieldnames=data[0].keys(), lineterminator="\n")
        writer.writeheader()
        writer.writerows(data)


def join(items):
    return "|".join(map(str, items))


def pairs(items):
    return [{"Id": i["Id"], "Num": i["Num"]} for i in items]


def rendered(items):
    return ",".join("{%d,%d}" % (i["Id"], i["Num"]) for i in items)


def asset(path):
    assert path.startswith("Assets/") and (CLIENT / path).is_file(), path
    assert (CLIENT / (path + ".meta")).is_file(), path


def enum(name):
    source = load(CLIENT / "Assets/Scripts/Config/client/ExcelEnumDefine.cs").decode("utf-8-sig")
    body = source.split("enum " + name, 1)[1].split("}", 1)[0]
    return {k: int(v) for k, v in re.findall(r"(\w+) = (\d+)", body)}


# Reuse position and evidence indexes. Historical readiness labels are never carried forward.
audit = rows(AUDIT + "chapters", "task_id")
old = rows(AUDIT + "future-425", "task_id")
bindings = rows(AUDIT + "chapter-guides", "node")
handoff = rows(FIXED + "MAINLINE-HANDOFF", "task")
foundation = rows(MW076 + "conditions", "condition")
positions = rows(MW076 + "positions", "task")
cap = rows("development-tasks/chapter-task-capabilities", "task_id")
forge = rows("forge-task-verification/forge-tasks", "id")
history = [
    ("continuous-01-14/results/delivery-96", "任务"),
    ("mainline-chapters-15-26/matrix/MW055-summary10", "任务"),
    ("mainline-chapters-27-40/evidence/delivery", "task")
]
repairs = rows("mainline-chapters-15-26/matrix/MW055-repairs", "case")
supplement = defaultdict(list)
for case, run in repairs.items():
    if run["receipts"]:
        supplement[run["receipts"]].append(case + "/" + run["run"])
assert len(supplement) == 16
receipts = {i: (k, r) for k, key in history for i, r in rows(k, key).items()}
assert len(receipts) == 329 and len(old) == 425 and old.keys() == handoff.keys()

bookpath = ROOT / "config/propTask.xlsx"
load(bookpath)
book = openpyxl.load_workbook(bookpath, read_only=True, data_only=True)
tasks, chapters, guides = [sheet(book, k) for k in ("Task", "TaskChapter", "TaskGuide")]
book.close()
T, C, G, R, L = map(exported, ("Task", "TaskChapter", "TaskGuide", "TaskRewardDisplay", "Language"))
raw = indexed("tbtask", "TaskID")
originalGuides = indexed("tbguidetask")
items = indexed("tbitem", "Id")
dialogues = original("tbconversation")
groups = {i["GroupID"] for i in dialogues}
languages = original("tblanguage")
guideTriggers = original("tbguidetrigger")
unlock = exported("TaskUnlock")
for u in original("tbtaskunlock"):
    dest = unlock[u["ID"]]
    assert u["TaskId"] == dest["TaskID"] and str(u["TaskId"]) not in audit
    assert pairs(u["TriggerReward"]) == dest["TriggerRewards"]
    assert [(c["Type"]["value"], c["Value"]) for c in u["UnlockCondition"]] == [
        (c["Type"], c["Value"]) for c in dest["Conditions"]]
features = defaultdict(list)
for entry in original("tbfeatureunlock"):
    for condition in entry["UnlockNeedCondition"]:
        if condition["Type"]["name"] == "ChapterTask":
            features[condition["Value"]].append(entry["ID"]["name"])
types, shapes = enum("ETaskConditionType"), enum("ETaskConditionShape")
autoIDs = exported("TaskSetting")[1]["AutoUseItemIDs"]
assert len(raw) == len(T) == len(tasks) == 1397
assert len(chapters) == len(C) == 114
assert len(originalGuides) == len(G) == len(guides) == 1594
assert not {int(i["Param"][0]) for i in guideTriggers if i["TriggerType"]["name"] == "TaskComplete"} & set(map(int, old))

# Check natural gates, rewards and map/room references from current exports.
areas, entry, rules, events = map(exported, ("ExploreArea", "BattleEntry", "FightRule", "ExploreRandomEvent"))
battle = indexed("tbbattle")
fight = load(CLIENT / "Assets/Data/Widgets/Battle/UIFight.prefab").decode("utf-8-sig")
room_paths = re.findall(r"- (Assets/.*?\.prefab)", fight.split("roomPaths:")[1].split("stageRooms:")[0])
room_refs = re.findall(r"guid: (\w+)", re.match(r"(?:\s+- \{[^\n]+\})+", fight.split("stageRooms:")[1])[0])
assert len(room_paths) == len(room_refs)
for path, guid in zip(room_paths, room_refs):
    asset(path)
    assert ("guid: " + guid).encode() in load(CLIENT / (path + ".meta"))
default_room = "Assets/Data/Scenes/FirstBattle/map_0.prefab"
asset(default_room)
assert re.search(r"  room: .*guid: (\w+)", fight)[1].encode() in load(CLIENT / (default_room + ".meta"))
fixed = []
areaSource = indexed("tbbattlearea")
for region, area in areaSource.items():
    current = areas[region]
    assert area["Boss"] == current["BossIDs"]
    if region >= 6:
        assert {i["Type"]["name"]: i["Value"] for i in area["UnlockNeedCondition"]} == {
            "PassedBoss": areas[region - 1]["BossIDs"][-1], "ServerDay": current["RequiredServerDay"]}
    for field in ("IconPath", "MapPath", "DetailScene"):
        asset(current[field])
    for stage in area["Boss"]:
        assert entry[stage]["Mode"] == 0 and entry[stage]["AreaID"] == region
        assert rules[stage]["WinsNeeded"] == battle[stage]["PassedNeedWinTeamNum"]
        if rules[stage]["Version"] < 4:
            assert stage in (101001, 101002, 101003, 101004)
        else:
            assert rules[stage]["RoomPath"] in room_paths
        fixed.append(stage)
assert len(fixed) == len(set(fixed)) == 804
for e in events.values():
    stage = e["BattleID"]
    assert e["ConsumerAvailable"] and entry[stage]["Mode"] == 1 and e["AreaID"] == entry[stage]["AreaID"]
    assert rules[stage]["RoomPath"] in room_paths
    asset(e["IconPath"])
assert len(events) == 223
random20 = [i["BattleID"] for i in events.values() if i["AreaID"] == 20]
assert len(random20) == 14

hero, levels, recipes = map(exported, ("HeroResource", "HeroLevel", "BlacksmithRecipe"))
assert len(hero) == 57 and all(x["BattleReady"] and x["WorldReady"] for x in hero.values())
assert {i["LevelGroup"] for i in levels.values() if i["Level"] == 60} == hero.keys()
for recipe in recipes.values():
    asset(recipe["IconPath"])
assert len(recipes) == 196
growth = exported("HeroGrowth")
assert set(growth) == set(hero) and all(i["MaxLevel"] == 60 for i in growth.values())
enhancement = exported("BlacksmithEnhance")
floors, tower = exported("TowerFloor"), exported("TowerSetting")[1]
for i, row in indexed("tbdungeon").items():
    assert row["Layer"] == floors[i]["Layer"] and row["Heros"] == floors[i]["Heros"]
    if row["Layer"] > 1:
        assert floors[floors[i]["PreviousID"]]["NextID"] == i
guild, guildRaw = exported("HomeSettlement"), indexed("tbguildlevel")
build, buildRaw = exported("HomeBuildingLevel"), indexed("tbbuildinglevel")
buildCosts, buildGates = defaultdict(list), defaultdict(list)
for c in exported("HomeBuildingCost").values():
    buildCosts[c["LevelID"]].append((c["ItemID"], c["Amount"]))
for c in exported("HomeBuildingCondition").values():
    if c["OwnerKind"] == 2:
        buildGates[c["OwnerID"]].append((c["Type"], c["Value"]))
for b in (60017, 60018):
    for n in range(52, 201):
        key = b * 1000 + n
        assert build[key]["Level"] == buildRaw[key]["Level"] == n
        assert build[key]["BuildSeconds"] == buildRaw[key]["BuildingUpNeedTime"] == 0
        assert buildCosts[key] == [(j["Id"], j["Num"]) for j in buildRaw[key]["BuildingUpCost"]]
        assert buildGates[key] == [(j["Type"]["value"], j["Value"]) for j in buildRaw[key]["BuildingUpCondition"]]
explore = {(x["AreaID"], x["Level"]): x for x in exported("ExploreLevel").values()}

# Verify source business inputs. The local recruitment pool also contains approved roster additions.
robots, pools, callLevels, resources = map(exported, ("ArenaRobot", "RecruitCallPool", "RecruitCallLevel", "ManorResource"))
for i, r in indexed("tbrankpvprobot").items():
    assert r["Scope"] == robots[i]["Scope"] and r["Heros"] == robots[i]["Heros"]
for i, r in indexed("tbherocallpool").items():
    assert r["HeroId"] == pools[i]["HeroID"] and r["Probability"] == pools[i]["Probability"]
for i, r in indexed("tbherocalllevel").items():
    assert r["NeedExp"] == callLevels[i]["NeedExp"]
for i, r in indexed("tbmanorresource").items():
    assert resources[i]["SpeedWeight"] == r["SpeedWeight"]
assert original("tbmanorglobal")[0]["RecordMax"] == exported("ManorPlunder")[1]["RecordMax"]
arena, recruit = exported("ArenaSetting")[1], exported("RecruitCallSetting")[1]

# Resolve authored bindings or the actual dynamic key producer. No assertion of visibility or input success.
static_keys = defaultdict(list)
for prefab in sorted((CLIENT / "Assets/Data/Widgets").rglob("*.prefab")):
    for key in re.findall(rb"\btargetKey: ([!-~]+)", prefab.read_bytes()):
        static_keys[key.decode()].append(prefab.relative_to(CLIENT).as_posix())
dynamic = {
    "Level/BossListPage/List/": "Battle/UI/UIBattleStage.cs",
    "Level/ExploreMapPage/BossLayer/": "Battle/UI/UIBattleEntry.cs",
    "Forge/EquipmentDealPage/dealList/": "Blacksmith/UI/UIDealItem.cs",
    "Forge/EquipmentShopPage/heroCom/heroList/": "Blacksmith/UI/UIBlacksmithHero.cs",
    "PvPArena/PvPArenaPreparePage/heroList/": "Arena/UI/UIArena.cs",
    "Manor/ManorLootPage/scrollCom/neighborCom/playerList/": "Manor/UI/UIManorRival.cs"
}
for prefix, source in dynamic.items():
    assert prefix.encode() in load(SRC / source)
direct = "Level/ExploreDifficultPage/BaseCom/ConfirmBtn"
tip = L[int(exported("CommonText")[20001]["Context"])]
guide_usage = defaultdict(list)
resolved = {}
for key, previous in bindings.items():
    gid = int(key)
    row = originalGuides[gid]
    command, args = row["Action"], row["ActionParam"]
    result = G[gid]["ActionExpression"]
    assert previous["action"] == result and previous["original_action"] == command
    if command == "GuideFinger":
        target = args[0]
        assert result == f'GuideFinger("{target}")'
        owner = join(static_keys[target]) or next((source for prefix, source in dynamic.items()
                                                    if target.startswith(prefix)), "")
        if target == direct:
            owner = "选区成功直接转场，原静态末键无调用，见 MW076 DEFERRED.md"
        assert owner, target
    elif command == "Navigation":
        value = int(re.search(r"_(\d+)/", args[0])[1])
        assert result == f"Navigate({value})"
        owner = {60002: "HomeResidentGuide.TryNavigate", 60017: "HomeResidentGuide.TryNavigate",
                 60004: "RecruitSystem.OnPresentation", 60018: "HospitalSystem.OnPresentation"}[value]
    elif command == "Tips":
        assert args == [tip] and result == "Tips(20001)"
        assert b"ShowGuideTip" in load(SRC / "Manor/ManorSystem.cs")
        owner = "ManorSystem.OnPresentation → UIManor.ShowGuideTip，非领地时 HomeSystem.OnTaskPresentation"
    else:
        assert result == command + "(" + (json.dumps(args[0]) if command == "OpenUI" else join(args)) + ")"
        owner = {"ShowMain": "HomeSystem.OnTaskPresentation", "OpenUI": "BattleSystem.OnMapGuide",
                 "SelectExploreArea": "ExploreSystem.OnAreaPresentation", "Wait": "TaskGuideRunner.Tick"}[command]
    resolved[gid] = owner


def trace(node, seen):
    if node <= 0 or node in seen:
        return
    seen.append(node)
    src, bookrow, dest = originalGuides[node], guides[node], G[node]
    for field in ("GroupID", "NeedSave", "ActionExpression", "ConditionExpression", "NextID", "FailureNextID"):
        assert bookrow[field] == dest[field], (node, field)
    assert src["GroupID"] == dest["GroupID"] and src["NeedSave"] == dest["NeedSave"]
    for left, right in (("NextID", "NextID"), ("FNextID", "FailureNextID")):
        assert src[left] == dest[right]
        trace(src[left], seen)


events_by_type = {
    "PassedBattleId": ("历史首通", "SettleFight 固定战首胜", "passedStages", "战力及前序"),
    "AreaExploreLevelTo": ("当前等级", "UpgradeLevel 扣料升级", "explore.areaLevels", "首通材料"),
    "BuildingUpLevelTo": ("当前等级", "BuildingEntity 校验升级并扣款", "buildingUpgradeReceipts", "区域及升级成本"),
    "GuildLevelTo": ("当前等级", "UpgradeSettlement 成功", "settlementUpgradeReceipts", "首通及升级成本"),
    "CumulativeAdventureSelectArea": ("历史选区", "SelectExploreArea Applied", "explore.areaSelections", "选区不虚构确认页"),
    "ClearDesignatedDungeonChapter": ("历史胜层", "塔层胜利入账", "tower.victories", "逐层战力，钥匙仅用于扫荡"),
    "ForgeAnyEquipment": ("激活后按件", "Forge 成功入库", "forgeBaseline + forgeCarry / forged", "材料及容量"),
    "ManorGatherResourceTimes": ("激活后按点", "DeliverManor 本人防守或自采到账", "manor.activeCounts", "工人和采集点"),
    "ManorPlunderResourceTimes": ("激活后按点", "DeliverManor 本人进攻获奖", "manor.activeCounts", "进攻胜出"),
    "AssembleAreaQualityRandomBoss": ("地区历史胜次", "随机战胜利入账，参数2=0不限品质", "explore.randomEvents.victories", "含激活前胜利"),
    "ManorCheerOthersWinTimes": ("激活后按点", "DeliverManor 他人获胜且本人助威工人仍在受助方", "manor.activeCounts", "有效邀请及胜局"),
    "HeroRecruitmentCount": ("激活后按单", "Call 扣费、一单一个英雄结果或重复转片", "taskCalls", "倍率影响成本和产量，不增订单数"),
    "PVPTimes": ("激活后参战", "SettleArena 入账战报，胜负都计", "arena.activeCounts", "门票及非锁定窗口")
}
# Distinguish references from executable upstream observations.
sources = defaultdict(list)
for file in sorted(SRC.rglob("*.cs")):
    for n, line in enumerate(file.read_text(encoding="utf-8-sig").splitlines(), 1):
        for kind in re.findall(r"ETaskConditionType\.(\w+)", line):
            sources[kind].append(f"{file.relative_to(SRC).as_posix()}:{n}")
        if ("condition = definition.TaskConditionType" in line and file.name == "RecruitSystem.cs"
                or "condition = task.TaskConditionType" in line and file.name == "VillageTaskObservations.cs"):
            sources["ReceiveFreeHero"].append(f"{file.relative_to(SRC).as_posix()}:{n}")
scopes = defaultdict(list)
seenIDs = set()
current, future = [], []
last_level = {60017: 51, 60018: 51}
for chapter in original("tbchaptertask"):
    ch = chapter["ID"]
    ids = chapter["TaskId"]
    assert ids == C[ch]["TaskIDs"] == list(map(int, re.findall(r"\d+", chapters[ch]["TaskIDs"])))
    assert C[ch]["NextChapterID"] == chapters[ch]["NextChapterID"] == (ch + 1 if ch < 40 else 0)
    for pos, i in enumerate(ids, 1):
        assert i not in seenIDs
        seenIDs.add(i)
        key = str(i)
        x, out, src, base = tasks[i], T[i], raw[i], audit[key]
        kind = src["FinishConditionType"]["name"]
        params = src["FinishConditionValues"]
        shape = params["$type"].split(".")[-1]
        goal, p = src["FinishValue"], params.get("Param1", 0)
        for lookup, column in ((cap[key], "position"), (positions[key], "pos"), (base, "position")):
            assert (int(lookup["chapter"]), int(lookup[column]), lookup["condition"]) == (ch, pos, kind)
        assert params == json.loads(cap[key]["parameters"]) == json.loads(positions[key]["params"])
        assert goal == int(cap[key]["target_value"]) == int(positions[key]["target"])
        originalText = src["TaskDescription"]
        expected = originalText
        if i == 63501:
            assert p == 4 and areaSource[3]["Name"] in originalText
            expected = originalText.replace(areaSource[3]["Name"], areaSource[p]["Name"])
        assert x["Description"] == expected == L[int(out["Description"])], (i, expected, x["Description"])
        assert x["TaskConditionType"] == kind and out["TaskConditionType"] == types[kind]
        assert x["SourceConditionType"] == src["FinishConditionType"]["value"] == out["SourceConditionType"]
        assert x["TaskConditionShape"] == shape == foundation[kind]["shape"]
        assert out["TaskConditionShape"] == shapes[shape]
        for field in ("FinishValue", "NPCTalkID", "Priority", "GuideConversationID", "GuideConversationDelayTime",
                      "TipsDelayTime", "QuestValue", "ShowTips"):
            assert src[field] == x[field] == out[field], (i, field)
        for field in ("Param1", "Param2", "Param3"):
            assert params.get(field, 0) == x[field] == out[field]
        for field, values in (("ConditionItems", params.get("List", [])), ("Rewards", src["Reward"])):
            assert rendered(values) == (x[field] or "") and pairs(values) == out[field]
        if shape == "ListParamCondition":
            assert all(j["Num"] == 0 and j["Id"] in recipes for j in params["List"])
        assert src["Reward"] == json.loads(cap[key]["reward"])
        for reward in out["Rewards"]:
            rid = reward["Id"]
            assert 0 < reward["Num"] <= 2**63 - 1 and rid in items
            assert items[rid]["AutoUse"] == (rid in autoIDs)
            for path in ("IconPath", "QualityFramePath"):
                asset(R[rid][path])
        assert x["GuideID"] == out["GuideID"] == (1031001 if i == 62202 else src["JumpType"])
        assert src["JumpType"] == int(cap[key]["guide_entry"])
        assert src["NPCTalkID"] == 0 or src["NPCTalkID"] in groups
        nodes = []
        for start in (src["JumpType"], out["GuideID"], src["GuideConversationID"]):
            trace(start, nodes)
        actions = [G[n]["ActionExpression"] for n in nodes]
        assert base["guide_nodes"] == join(nodes) and base["actions"] == join(actions), i
        assert sources[kind], kind
        scopes[kind].append(i)
        row = dict(chapter=ch, position=pos, task_id=i, description=x["Description"], original_text=originalText,
                   original=f"research/config-study/tables/tbchaptertask.json ID={ch} TaskId[{pos-1}] → tbtask.json TaskID={i}",
                   exported=f"client/Assets/Data/Jsons/Excels/TaskConfig.bytes#{i} → LanguageConfig.bytes#{out['Description']}",
                   condition=kind, shape=shape,
                   parameters=cap[key]["parameters"], target_value=goal, activation=f"第{ch-1}章全领后整章签发" if ch>1 else "初章",
                   previous_position=ids[pos-2] if pos>1 else "", next_chapter=C[ch]["NextChapterID"],
                   guide_original=src["JumpType"], guide=out["GuideID"], guide_nodes=join(nodes), actions=join(actions),
                   npc=src["NPCTalkID"], completion_guide=src["GuideConversationID"], unlocks=join(features[i]),
                   reward=rendered(out["Rewards"]), auto_use=join(j["Id"] for j in out["Rewards"] if items[j["Id"]]["AutoUse"]),
                   quest_value=out["QuestValue"], excel=f"propTask.xlsx Task!{x['row']} TaskChapter!{chapters[ch]['row']}",
                   consumer=base["consumer"], field_diff={62202: "已批准圣印引导", 63501: "已批准只改文案为环形山脉，保留地区参数4"}.get(i, ""))
        if ch <= 40:
            path, historyRow = receipts[key]
            if ch <= 14:
                status = "自然" + historyRow["自然状态"]
                evidence = historyRow["辅助流程新增"] + " / " + historyRow["当前证据"]
            elif ch <= 26:
                status = historyRow["实领来源"] + " / " + historyRow["第十轮末档"]
                evidence = list(historyRow.values())[-1]
            else:
                status = historyRow["receiptStatus"] + " / " + historyRow["initialBasis"]
                evidence = historyRow["case"] + "/" + historyRow["run"] + "/" + historyRow["claimed"]
            row.update(history=status, evidence=path + ".csv#" + key, receipt=evidence,
                       supplemental=join(supplement.get(key, [])), scope="历史证据，非本轮通关")
            current.append(row)
            if p in last_level and kind == "BuildingUpLevelTo":
                last_level[p] = goal
            continue

        previous, handed = old[key], handoff[key]
        assert previous["condition"] == handed["condition"] == kind
        assert int(handed["guide"]) == out["GuideID"] and int(handed["goal"]) == goal
        assert int(handed["param1"]) == p and int(handed["param2"]) == out["Param2"]
        assert src["NPCTalkID"] == src["GuideConversationID"] == out["QuestValue"] == 0
        assert out["Rewards"] == [{"Id": 70001, "Num": 10000}] and not row["auto_use"]
        for node in nodes:
            guide_usage[node].append(i)
        region = int(handed["region"] or 0)
        target = int(handed["target"] or 0)
        if region:
            assert areas[region]["RequiredServerDay"] == int(handed["serverDay"])
            assert join(areas[region]["RequiredBossIDs"]) == handed["gate"]
            assert fixed[int(handed["totalPrerequisites"]) - 1] == target
            assert entry[target]["RecommendPower"] == int(handed["recommendPower"])
            assert not handed["firstGapNow"]
        basis, event, save, risk = events_by_type[kind]
        category = "B" if kind in ("ManorGatherResourceTimes", "ManorPlunderResourceTimes") else "C"
        evidence = FIXED + "MAINLINE-HANDOFF.csv#" + key
        cost = handed["cost"]
        gate = handed["gate"]
        resourcesUsed = ""
        if kind == "PassedBattleId":
            assert p == target and entry[p]["AreaID"] == region
            seq = areas[region]["BossIDs"]
            index = seq.index(p)
            assert f'GuideFinger("Level/BossListPage/List/{index}")' in actions
            assert f'GuideFinger("Level/ExploreMapPage/BossLayer/{seq[0]}/Button")' in actions
            gate = f"前关{seq[index-1] if index else gate}，胜{rules[p]['WinsNeeded']}路"
            resourcesUsed = rules[p]["RoomPath"]
        elif kind == "AreaExploreLevelTo":
            assert region == p and explore[p, goal-1]["AllowUpgrade"]
            supplier = [int(n) for n in handed["materialSources"].split("|")]
            assert len(supplier) == goal - 1 and supplier[-1] == target
            for n, stage in enumerate(supplier, 1):
                level = explore[p, n]
                assert level["NextID"] == explore[p, n+1]["ID"] and level["AllowUpgrade"]
                assert level["CostItemID"] == rules[stage]["ExtraRewardItemID"]
                assert level["CostAmount"] == rules[stage]["ExtraRewardAmount"] == 1
                assert any(r["Id"] == level["CostItemID"] and r["Num"] == 1 for r in battle[stage]["Reward"])
            assert areaSource[p]["Name"] in originalText
            cost = f"本次{level['CostItemID']}×1，自1级累计{goal-1}份"
            gate = f"需领{level['RequiredTaskID']}，当前选区{p}，末份材料首通{stage}"
        elif kind == "BuildingUpLevelTo":
            gates = sorted({g for n in range(1, goal+1) for g in buildGates[p*1000+n]})
            assert region == max(value for t, value in gates if t == 1)
            assert target in areas[region]["RequiredBossIDs"]
            bill = [buildCosts[p*1000+n] for n in range(last_level[p]+1, goal+1)]
            assert bill and all(len(x) == 1 and x[0][0] == 70001 for x in bill)
            cost = f"{last_level[p]}→{goal} 共{sum(x[0][1] for x in bill)}金，末级{bill[-1][0][1]}金，耗时0秒"
            last_level[p] = goal
            gate = "累计条件 " + join(f"{t}={v}" for t, v in gates)
        elif kind == "GuildLevelTo":
            level = guild[goal]
            originalLevel = guildRaw[goal]
            assert level["RequiredBossID"] == target == originalLevel["UpgradeCondition"][0]["Value"]
            assert level["CostItemID"] == originalLevel["NeedItem"]["Id"] == 70001
            assert level["Cost"] == originalLevel["NeedItem"]["Num"]
            for k in ("NamePath", "RankPath", "RankLevelPath"):
                asset(level[k])
            cost = f"{level['Cost']}金，立即提交"
            gate = f"首通{target}"
        elif kind == "CumulativeAdventureSelectArea":
            assert region == p and target in areas[region]["RequiredBossIDs"]
            assert f'GuideFinger("Level/ExploreBigMapPage/{p}")' in actions
            assert actions[-1] == f'GuideFinger("{direct}")'
            gate = "异区直接请求，锁区或当前区不增计"
            resourcesUsed = areas[p]["MapPath"]
        elif kind == "ClearDesignatedDungeonChapter":
            gate = f"{tower['UnlockTaskID']}后逐层胜至{floors[p]['Layer']}，挑战不扣钥匙"
            cost = f"仅扫荡扣{tower['KeyItemID']}×{tower['KeyCost']}/次，扫荡不抵胜层"
            evidence = "Home/HomeVillageEntity.Tower.cs#FinishTower"
        elif kind == "ForgeAnyEquipment":
            assert int(forge[key]["target"]) == goal == 3 and out["GuideID"] == 1041001
            cost = "原配方材料/图纸及库存容量，按件计；出售、失败、历史产量不计"
            evidence = "forge-task-verification/forge-tasks.csv#" + key
        elif kind == "AssembleAreaQualityRandomBoss":
            assert (region, p, out["Param2"], goal) == (20, 20, 0, 3)
            resourcesUsed = join(random20)
            gate = "119050首通，地区20随机战实际胜利；受理、普通战或失败不计"
            evidence = "Battle/BattleSystem.Search.cs#ReportSearchProgress"
        elif kind == "HeroRecruitmentCount":
            cost = f"{recruit['CostItemID']}×{recruit['CostCount']}起，倍率{recruit['Multiple']}，续招{recruit['DiamondID']}"
            evidence = "Recruit/RecruitEntity.Dynamic.cs#RecordCallTaskProgress"
        elif kind == "PVPTimes":
            gate = f"已领{arena['UnlockTaskID']}，非锁定期，有效队伍及对手"
            cost = f"{arena['TicketItemID']}×1/场"
            evidence = "Home/HomeVillageEntity.Arena.cs#SettleArena"
        elif kind.startswith("Manor"):
            if kind == "ManorGatherResourceTimes":
                assert (p, out["Param2"]) == (-1, 0)
            gate = risk
            evidence = "Home/HomeVillageEntity.ManorPlunder.cs#DeliverManor"
        else:
            raise AssertionError(kind)
        focus = ch == 114 or kind in ("BuildingUpLevelTo", "GuildLevelTo", "CumulativeAdventureSelectArea",
                                     "ForgeAnyEquipment", "ClearDesignatedDungeonChapter")
        assert focus == (handed["state"] != "按现有观察项核配表")
        row.update(primary=category, focus="末章" if ch == 114 else ("专项" if focus else "常规"),
                   basis=basis, success=event, restore=save + " → TaskEntity.Apply / TaskReceipt",
                   region=region or "", server_day=handed["serverDay"], area_gate=handed["gate"],
                   prerequisite=gate, fixed_dependency=target or "", recommend_power=handed["recommendPower"],
                   material_sources=handed["materialSources"], cost=cost, risks=risk,
                   dialogue="无NPC/完成对话，无新增立绘附图", resources=resourcesUsed or "沿用系统，见 consumers.csv",
                   evidence=evidence, owner="MW-052" if ch < 114 else "MW-057",
                   dispatch="定义已存在，未派发，待跨章、前往、领取及重启联验")
        future.append(row)

assert len(current) == 329 and len(future) == 425 and len(scopes) == 43
assert set(guide_usage) == set(resolved)
assert len({x["shape"] for x in current + future}) == 5
assert Counter(i["focus"] for i in future) == {"常规": 306, "专项": 112, "末章": 7}
assert set(events_by_type) == {x["condition"] for x in future}
assert last_level == {60017: 200, 60018: 200}
assert [r["task_id"] for r in future[-7:]] == list(range(64221, 64228))

counters = []
contracts = {
    "ManorCheerOthersWinTimes": (
        "Zombie/ManorProxy.RequestHelpResource → ManorHelpJoinRequest(uid,resourceId,beHelpUid,workerId)，响应code仅表受理",
        "Home/HomeVillageEntity.ManorPlunder.cs#DeliverManor → RecordManorTask → ManorProgressFor",
        "ContestResult，胜者非本人，winner=helpTarget，helpers有本人且target=winner，结算后移除点",
        "自己抢夺/接受助威、邀请、助威受理、召回、中断未决、受助方失败",
        "本地领主邀请，助威无分成，见 manor-plunder-cheer/CONTEST.md"),
    "HeroRecruitmentCount": (
        "Zombie/HeroProxy.cs:1058 RequestCallHero → HeroCallRequest(multipleCall,useDiamond)，响应heroId,fragmentNum,newHero",
        "Recruit/RecruitEntity.cs 与 RecruitEntity.Dynamic.cs#Call → RecordCallTaskProgress → HeroProgressFor",
        "callReceipts、pendingCallReceipt 与扣费同笔，一倍和三倍均一次；连续付费逐笔计，重复转片仍计",
        "免费赠送、领英雄奖励、未付款、取消、刷新、余额不足、已提交订单、未决结果重入",
        "单次响应一个英雄结果，沿用本地订单计数。历史regularCount只用于TotalHeroRecruitmentCount"),
    "PVPTimes": (
        "Zombie/PvPArenaProxy.StartBattle → PvpRankChallengeRequest(uid,heroIds)，响应code,win,battleMeta,challengeReward",
        "Home/HomeVillageEntity.Arena.cs#ChallengeArena → SettleArena → ArenaSave.Settle → ArenaProgressFor",
        "revision、pending、对手、票数、战报类型和attemptId校验后同笔入账，胜负均计",
        "购票、开页、刷新、资格拒绝、取消未出战、旧revision、回放、重复应答",
        "本地战报，累计participation只用于CumulativePVPTimes，跨期实测另核")
}
for r in future[-7:]:
    k = r["condition"]
    if k not in contracts:
        continue
    ref, path, receipt, excluded, difference = contracts[k]
    counters.append(dict(task_id=r["task_id"], original_text=r["original_text"], condition=k, target=r["target_value"],
                         original=r["original"], source="research/code-study/managed/decompiled/HotUpdate/" + ref, product=path,
                         commit=receipt, excluded=excluded, difference=difference, store=events_by_type[k][2],
                         activation="整章签发后，Active + ID + EmptyCondition，无附加参数。历史动作不补记",
                         recovery="缺键首笔从task.progress接续；绝对值重放，Completed/Claimed停止，跨键按经济收据恢复",
                         navigation=r["actions"], limit="生产逻辑与实领分列，末章派发后前往及领奖归MW-057"))
assert len(counters) == 3
capability = []
for kind, task_ids in sorted(scopes.items()):
    requirement = foundation[kind]
    assert int(requirement["positions"]) == len(task_ids)
    after = [i for i in task_ids if str(i) in old]
    basis = requirement["rule_or_gap"]
    paths = join(dict.fromkeys(audit[str(i)]["consumer"] for i in task_ids))
    event = basis
    ledger = "历史见 chapter-001-040.csv 对应任务及收据索引"
    if after:
        basis, event, ledger, _ = events_by_type[kind]
        paths = old[str(after[0])]["consumer"]
    else:
        if kind == "OpenSystem":
            paths = "FirstRechargeSystem.Observe / DailyTaskSystem.Presented"
        if kind == "AssembleRandomBossTimes":
            basis = event = "历史随机胜次，BattleSystem.ReportProgress"
        if kind == "TaxTime":
            basis = event = "TaxSystem 真实税金领取累计"
        if kind == "FinishTalk":
            basis = event = "救火救援、吹哨或已完成NPC对话"
    capability.append(dict(condition=kind, original_type=raw[task_ids[0]]["FinishConditionType"]["value"],
                           local_type=types[kind], shape=requirement["shape"], count=len(task_ids),
                           historical=len(task_ids)-len(after), future=len(after), future_ids=join(after),
                           basis=basis, success=event, consumer=paths, ledger=ledger,
                           source_locations=join(sources[kind]), scope="静态机制，不代替业务运行"))
consumers = []
for node, owner in sorted(resolved.items()):
    conf = G[node]
    consumers.append(dict(node=node, action=conf["ActionExpression"], condition=conf["ConditionExpression"],
                          source=f"research/config-study/tables/tbguidetask.json#{node}",
                          original_tasks=join(raw[i]["TaskDescription"] for i in guide_usage[node]),
                          excel=f"config/propTask.xlsx TaskGuide!{guides[node]['row']}",
                          exported=f"client/Assets/Data/Jsons/Excels/TaskGuideConfig.bytes#{node}",
                          original=originalGuides[node]["Action"] + "(" + join(originalGuides[node]["ActionParam"]) + ")",
                          owner=owner, tasks=join(guide_usage[node]), next=conf["NextID"], failure=conf["FailureNextID"],
                          save=conf["NeedSave"], scope="仅静态映射，实际可见性、绑定和首射线按实录判定"))
summary = dict(
    positions=len(seenIDs), chapterCount=len(C), open=len(current), future=len(future),
    classes={k: sum(i["primary"] == k for i in future) for k in "ABCDEFG"},
    focus=Counter(i["focus"] for i in future), conditions=len(scopes), remainingConditions=len(events_by_type),
    conditions41to113=len({i["condition"] for i in future[:-7]}),
    futureByType=Counter(i["condition"] for i in future), shapes=Counter(i["shape"] for i in current + future),
    guideNodes=len(resolved), historicalStaticConfirmNodes=sum(direct in i["action"] for i in consumers),
    fixed=len(fixed), referencedFixedGates=sum(bool(i["fixed_dependency"]) for i in future),
    random=len(events), area20Random=random20, maxRecommendedPower=max(int(i["recommend_power"] or 0) for i in future),
    towerMaxTarget=max(floors[T[i]["Param1"]]["Layer"] for i in scopes["ClearDesignatedDungeonChapter"]),
    towerFloors=len(floors), heroes=len(hero), recipes=len(recipes), maxHeroLevel=max(h["Level"] for h in levels.values()),
    maxEquipmentTier=max(r["Tier"] for r in recipes.values()), maxEnhancement=max(r["Level"] for r in enhancement.values()),
    maxBuilding=last_level, settlementMax=max(guild), additionalReceiptCoverage=len(supplement),
    innHospitalGoldFrom51=sum(v[0][1] for k, v in buildCosts.items() if k//1000 in (60017,60018) and k%1000>51),
    villageGoldFrom16=sum(v["Cost"] for k, v in guild.items() if k>16),
    futureRewardGold=sum(T[i["task_id"]]["Rewards"][0]["Num"] for i in future),
    originalLanguageRows=len(languages), originalTriggerRows=len(guideTriggers), inputs=inputs,
    scope="原版与当前导出、Excel主线字段、消费端和依赖静态核验。未开放后续章节，未测自然通关。")
assert sum(summary["classes"].values()) == 425
write("chapter-001-040", current)
write("chapter-041-114", future)
write("capability-matrix", capability)
write("consumers", consumers)
write("counters", counters)
(OUT / "mechanisms.json").write_text(json.dumps(summary, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
print(json.dumps({k: v for k, v in summary.items() if k != "inputs"}, ensure_ascii=False))

