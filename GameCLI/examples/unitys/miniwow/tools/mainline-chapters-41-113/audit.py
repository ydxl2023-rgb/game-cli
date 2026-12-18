"""Read-only MW-052 source, workbook, export and reachability checks. No Unity or save access."""
from collections import Counter, defaultdict
from functools import cache
from hashlib import sha256
from pathlib import Path
import csv
import io
import json
import re
import sys

import openpyxl

if not __debug__:
    raise RuntimeError("Run without -O")
OUT = Path(__file__).resolve().parent
BASE = OUT.parents[1]
PRE = BASE / "tools/mainline-preflight-mw053"
CLIENT = BASE / "client"
SRC = CLIENT / "Assets/Scripts/Systems"
FILES = {}
CHECK_ONLY = "--check" in sys.argv


def read(path):
    data = path.read_bytes()
    FILES[path.relative_to(BASE).as_posix()] = sha256(data).hexdigest()
    return data


def rows(name):
    return list(csv.DictReader(read(PRE / (name + ".csv")).decode("utf-8-sig").splitlines(keepends=True)))


def save(name, data):
    dest = OUT / (name + ".csv")
    fp = io.StringIO(newline="")
    writer = csv.DictWriter(fp, fieldnames=list(data[0]), lineterminator="\n")
    writer.writeheader()
    writer.writerows(data)
    payload = fp.getvalue().encode("utf-8-sig")
    if CHECK_ONLY:
        assert dest.read_bytes() == payload, dest
    else:
        dest.write_bytes(payload)


def original(name):
    return json.loads(read(BASE / "research/config-study/tables" / ("tb" + name + ".json")))


def keyed(records, key="ID"):
    table = {int(r[key]): r for r in records}
    assert len(table) == len(records), key
    return table


def unique(pairs):
    data = dict(pairs)
    assert len(data) == len(pairs), "Repeated export key"
    return data


@cache
def exported(name):
    path = CLIENT / "Assets/Data/Jsons/Excels" / (name + "Config.bytes")
    assert Path(str(path) + ".meta").is_file()
    data = json.loads(read(path), object_pairs_hook=unique)
    assert data["name"] == name[:1].lower() + name[1:] + "Config", name
    table = {int(k): v for k, v in data["data"].items()}
    assert len(table) == len(data["data"])
    assert all(v["ID"] == k for k, v in table.items() if isinstance(v, dict)), name
    return table


def join(items):
    return "|".join(map(str, items))


def compact(items):
    return "{" + ",".join(map(str, items)) + "}"


def pairs(items):
    return [dict(Id=x["Id"], Num=x["Num"]) for x in items]


def fields(items):
    return ",".join(compact(x.values()) for x in items)


@cache
def asset(path):
    assert path.startswith("Assets/") and (CLIENT / path).stat().st_size, path
    read(CLIENT / (path + ".meta"))
    read(CLIENT / path)
    return path


@cache
def text(path):
    return read(path).decode("utf-8-sig")


def table(sheet):
    values = list(sheet.values)
    records = [dict(zip(values[1], row), line=i) for i, row in enumerate(values[3:], 4) if row[0]]
    return keyed(records)


def enum(name, key):
    body = enum_text.split("enum E" + name, 1)[1].split("}", 1)[0]
    return int(re.search(r"\b" + key + r" = (\d+)", body)[1])


def verify(name, i, expected):
    bookrow = sheets[name][i]
    dest = exported(name)[i]
    assert dest.keys() == expected.keys(), (name, i, dest.keys() ^ expected.keys())
    for key, value in expected.items():
        src = value
        if key in ("TaskConditionType", "TaskConditionShape", "TaskBuildingType", "TaskGuideType", "TaskCategory"):
            value = enum(key, src)
        elif key == "Description":
            assert value == exported("Language")[int(dest[key])], (name, i, key)
            value = dest[key]
        elif isinstance(value, list):
            src = (fields(value) or None) if not value or isinstance(value[0], dict) else compact(value)
        assert (bookrow[key], dest[key]) == (src, value), (
            name, i, key, bookrow[key], dest[key], src, value)
    return bookrow["line"]


# Reuse D-PRE only when its raw inputs still match. Recheck every TaskChapter cell separately.
baseline = json.loads(read(PRE / "mechanisms.json"))["inputs"]
changed = []
for path, digest in baseline.items():
    if (BASE / path).is_file():
        read(BASE / path)
        if FILES[path] != digest:
            changed.append(path)
    else:
        changed.append(path)
allowed = {"config/propTask.xlsx", "client/Assets/Data/Jsons/Excels/TaskChapterConfig.bytes"}
assert set(changed) == allowed, changed
book = openpyxl.load_workbook(BASE / "config/propTask.xlsx", read_only=True)
try:
    sheets = {k: table(book[k]) for k in ("Task", "TaskChapter", "TaskGuide", "TaskSetting",
                                         "TaskRewardDisplay", "TaskUnlock")}
finally:
    book.close()
enum_text = text(CLIENT / "Assets/Scripts/Config/client/ExcelEnumDefine.cs")
chapters = keyed(original("chaptertask"))
tasks = keyed(original("task"), "TaskID")
guides = keyed(original("guidetask"))
items = keyed(original("item"), "Id")
areas = keyed(original("battlearea"))
assert list(chapters) == list(range(1, 115))
for name, source in (("Task", tasks), ("TaskChapter", chapters), ("TaskGuide", guides)):
    assert source.keys() == sheets[name].keys() == exported(name).keys(), name
settings = exported("TaskSetting")[1]
verify("TaskSetting", 1, settings)
links = exported("TaskChapter")
chain = []
cursor = settings["InitialChapterID"]
while cursor:
    assert cursor not in chain, ("cycle", cursor)
    chain.append(cursor)
    cursor = links[cursor]["NextChapterID"]
assert chain == list(range(1, 114)), chain
all_ids = [i for c in chapters.values() for i in c["TaskId"]]
open_ids = [i for ch in chain for i in links[ch]["TaskIDs"]]
batch = [i for c, r in chapters.items() if 41 <= c <= 113 for i in r["TaskId"]]
assert len(set(all_ids)) == len(all_ids) == 754
assert open_ids == all_ids[:747] and batch == open_ids[329:]
assert not set(chapters[114]["TaskId"]).intersection(open_ids + settings["CapabilityTaskIDs"])
before = rows("chapter-001-040") + rows("chapter-041-114")
assert all_ids == [int(r["task_id"]) for r in before]
prior = keyed(before, "task_id")
owners = keyed(rows("consumers"), "node")
unlock = original("taskunlock")
assert len(unlock) == len(exported("TaskUnlock"))
for u in unlock:
    conditions = [dict(Type=x["Type"]["value"], Value=x["Value"]) for x in u["UnlockCondition"]]
    assert u["TaskId"] not in all_ids and not any(x["Type"] == 6 and x["Value"] in batch for x in conditions)
    verify("TaskUnlock", u["ID"], dict(ID=u["ID"], NumID=u["ID"], TaskID=u["TaskId"],
          TaskCategory=u["TaskType"]["name"], SourceTaskType=u["TaskType"]["value"],
          Conditions=conditions, TriggerRewards=pairs(u["TriggerReward"])))
assert not any(x["Type"]["name"] == "ChapterTask" and x["Value"] in batch
               for r in original("featureunlock") for x in r["UnlockNeedCondition"])
assert not any(x["RequiredTaskID"] in batch for x in exported("HomeFeature").values())
assert not any(x["TriggerType"]["name"] == "TaskComplete" and int(x["Param"][0]) in batch
               for x in original("guidetrigger"))
assert set(settings["CapabilityTaskIDs"]).isdisjoint(batch)
for f in ("UIChapterTask.prefab", "UIChapterTaskRow.prefab", "UIChapterTaskReward.prefab",
          "UITaskGuideFinger.prefab", "GuideClick.anim", "GuideClick.controller"):
    asset("Assets/Data/Widgets/Task/" + f)
binding = {
    "Battle/UI/UIBattleEntry.cs": "Level/ExploreMapPage/BossLayer/",
    "Battle/UI/UIBattleStage.cs": "Level/BossListPage/List/",
    "Blacksmith/UI/UIBlacksmithHero.cs": "Forge/EquipmentShopPage/heroCom/heroList/",
    "Blacksmith/UI/UIDealItem.cs": "Forge/EquipmentDealPage/dealList/",
}
calls = {
    "HomeResidentGuide.TryNavigate": "Home/HomeResidentGuide.cs",
    "HospitalSystem.OnPresentation": "Hospital/HospitalSystem.cs",
    "HomeSystem.OnTaskPresentation": "Home/HomeSystem.cs",
    "TaskGuideRunner.Tick": "Task/TaskGuideRunner.cs",
}
direct = "Level/ExploreDifficultPage/BaseCom/ConfirmBtn"
usage = defaultdict(list)
nodes = {}


def visit(n, path, task):
    if n <= 0:
        return
    assert n not in path
    path.append(n)
    source, ref = guides[n], owners[n]
    args, command = source["ActionParam"], source["Action"]
    arg = args[0] if args else ""
    owner = ref["owner"]
    if command == "GuideFinger":
        action = f'GuideFinger("{arg}")'
        if owner.startswith("Assets/"):
            for prefab in owner.split("|"):
                body = text(CLIENT / asset(prefab))
                assert re.search(r"targetKey: " + re.escape(arg) + r"\s*$", body, re.M), (arg, prefab)
        elif owner in binding:
            assert arg.startswith(binding[owner]) and binding[owner] in text(SRC / owner)
        else:
            assert arg == direct and "直接转场" in owner
    else:
        assert command in ("Wait", "Navigation", "ShowMain")
        assert owner.split(".")[1] + "(" in text(SRC / calls[owner])
        if command == "Navigation":
            target = int(re.fullmatch(r"\w+_(\d+)/Collider", arg)[1])
            assert target in (60002, 60017, 60018)
            action = f"Navigate({target})"
        else:
            action = f"{command}({arg})"
    assert source["GuideType"]["name"] == "Weak" and ref["action"] == action
    assert str(task) in ref["tasks"].split("|")
    row = verify("TaskGuide", n, dict(ID=n, NumID=n, GroupID=source["GroupID"], TaskGuideType="Weak",
                 SourceGuideType=source["GuideType"]["value"], NeedSave=source["NeedSave"],
                 ActionExpression=action, ConditionExpression="true", NextID=source["NextID"],
                 FailureNextID=source["FNextID"]))
    usage[n].append(task)
    nodes[n] = dict(node=n, excel=row, group=source["GroupID"], condition="true", action=action,
                    owner=owner, next=source["NextID"], failure=source["FNextID"], save=source["NeedSave"])
    for field in ("NextID", "FNextID"):
        visit(source[field], path, task)


battle = keyed(original("battle"))
build = keyed(original("buildinglevel"))
guild = keyed(original("guildlevel"))
tower = keyed(original("dungeon"))
levels = {(r["AreaID"], r["Level"]): r for r in exported("ExploreLevel").values()}
costs, gates = defaultdict(list), defaultdict(list)
for r in exported("HomeBuildingCost").values():
    costs[r["LevelID"]].append((r["ItemID"], r["Amount"]))
for r in exported("HomeBuildingCondition").values():
    if r["OwnerKind"] == 2:
        gates[r["OwnerID"]].append((r["Type"], r["Value"]))
forge = keyed(list(csv.DictReader(read(BASE / "tools/forge-task-verification/forge-tasks.csv")
                                  .decode("utf-8-sig").splitlines())), "id")
maxima = defaultdict(int)


def check_target(row, actions, i, goal, p, q, kind):
    region = int(row["region"] or 0)
    target = int(row["fixed_dependency"] or 0)
    if region:
        area = exported("ExploreArea")[region]
        assert areas[region]["Boss"] == area["BossIDs"]
        assert {x["Type"]["name"]: x["Value"] for x in areas[region]["UnlockNeedCondition"]} == {
            "ServerDay": area["RequiredServerDay"], "PassedBoss": areas[region-1]["Boss"][-1]}
        assert area["RequiredBossIDs"] == [areas[region-1]["Boss"][-1]]
        assert area["RequiredServerDay"] == int(row["server_day"])
        for key in ("MapPath", "IconPath", "DetailScene"):
            asset(area[key])
        assert exported("BattleEntry")[target]["Mode"] == 0
    if kind == "PassedBattleId":
        assert target == p and exported("BattleEntry")[p]["AreaID"] == region
        stage = exported("FightRule")[p]
        assert stage["WinsNeeded"] == battle[p]["PassedNeedWinTeamNum"]
        path = asset(stage["RoomPath"])
        assert path == row["resources"] and path in text(CLIENT / "Assets/Data/Widgets/Battle/UIFight.prefab")
        seq = area["BossIDs"]
        assert f'GuideFinger("Level/ExploreMapPage/BossLayer/{seq[0]}/Button")' in actions
        assert f'GuideFinger("Level/BossListPage/List/{seq.index(p)}")' in actions
    elif kind == "AreaExploreLevelTo":
        suppliers = list(map(int, row["material_sources"].split("|")))
        assert p == region and len(suppliers) == goal-1 and suppliers[-1] == target
        for n, stage in enumerate(suppliers, 1):
            level, fight = levels[p, n], exported("FightRule")[stage]
            assert stage in area["BossIDs"] and level["AllowUpgrade"]
            assert level["RequiredTaskID"] in open_ids[:329]
            assert level["NextID"] == levels[p, n + 1]["ID"]
            assert level["CostItemID"] == fight["ExtraRewardItemID"] and level["CostAmount"] == fight["ExtraRewardAmount"]
            assert dict(Id=level["CostItemID"], Num=level["CostAmount"]) in pairs(battle[stage]["Reward"])
    elif kind == "CumulativeAdventureSelectArea":
        assert p == region and target in area["RequiredBossIDs"]
        assert f'GuideFinger("Level/ExploreBigMapPage/{p}")' in actions and direct in actions[-1]
    elif kind == "BuildingUpLevelTo":
        assert actions[0] == f"Navigate({p})"
        for n in range(maxima[p]+1, goal+1):
            lid = p * 1000 + n
            original_level, level = build[lid], exported("HomeBuildingLevel")[lid]
            assert level["Level"] == original_level["Level"] == n and level["BuildingID"] == p
            assert level["BuildSeconds"] == original_level["BuildingUpNeedTime"] == 0
            assert costs[lid] == [(j["Id"], j["Num"]) for j in original_level["BuildingUpCost"]]
            assert gates[lid] == [(j["Type"]["value"], j["Value"]) for j in original_level["BuildingUpCondition"]]
        assert target in area["RequiredBossIDs"] and goal > maxima[p]
        maxima[p] = goal
    elif kind == "GuildLevelTo":
        ref, level = guild[goal], exported("HomeSettlement")[goal]
        assert level["RequiredBossID"] == target == ref["UpgradeCondition"][0]["Value"]
        assert level["CostItemID"] == ref["NeedItem"]["Id"] and level["Cost"] == ref["NeedItem"]["Num"]
        for name, path in level.items():
            if name.endswith("Path") and path:
                asset(path)
    elif kind == "ClearDesignatedDungeonChapter":
        floor = exported("TowerFloor")[p]
        assert tower[p]["Layer"] == floor["Layer"] and tower[p]["Heros"] == floor["Heros"]
        assert exported("TowerFloor")[floor["PreviousID"]]["NextID"] == p
        assert exported("TowerSetting")[1]["UnlockTaskID"] in open_ids[:329]
        maxima["tower"] = max(maxima["tower"], floor["Layer"])
    elif kind == "ForgeAnyEquipment":
        assert goal == int(forge[i]["target"]) and actions[0] == "Navigate(60002)"
    elif kind == "ManorGatherResourceTimes":
        assert (p, q) == (-1, 0) and exported("ManorResource") and 'GuideFinger("Main/MainPage/WorldBtn")' in actions
        asset("Assets/Data/Widgets/Manor/UIManor.prefab")
    else:
        raise ValueError(kind)


summary, boundaries, details, rewards = [], [], [], []
for ch, c in chapters.items():
    ids = c["TaskId"]
    nxt = ch + 1 if ch < 113 else 0
    line = verify("TaskChapter", ch, dict(ID=ch, NumID=ch, TaskIDs=ids, NextChapterID=nxt))
    summary.append(dict(chapter=ch, row=line, count=len(ids), first=ids[0], last=ids[-1], task_ids=join(ids),
                        next_chapter=nxt, reachable=ch in chain, source_match=True))
    if 40 <= ch <= 113:
        boundaries.append(dict(chapter=ch, last=ids[-1], source_next=ch+1, next_chapter=nxt,
                               next_task=chapters[nxt]["TaskId"][0] if nxt else "",
                               result="顺序一致" if nxt else "阶段停止，保留114定义"))
    for pos, i in enumerate(ids, 1):
        ref = tasks[i]
        old = prior[i]
        condition = ref["FinishConditionType"]
        params = ref["FinishConditionValues"]
        kind = condition["name"]
        shape = params["$type"].split(".")[-1]
        p, q, z = [params.get("Param"+str(k), 0) for k in (1, 2, 3)]
        assert (ch, pos, kind, shape) == (int(old["chapter"]), int(old["position"]), old["condition"], old["shape"])
        assert ref["JumpType"] == int(old["guide_original"])
        assert params == json.loads(old["parameters"]) and ref["FinishValue"] == int(old["target_value"])
        desc = ref["TaskDescription"]
        if i == 63501:
            assert p == 4 and areas[3]["Name"] in desc
            desc = desc.replace(areas[3]["Name"], areas[p]["Name"])
        guide = 1031001 if i == 62202 else ref["JumpType"]
        expected = dict(ID=i, NumID=i, Name=ref["TaskName"], Icon=ref["Icon"] or None, Description=desc,
                        TaskConditionType=kind, SourceConditionType=condition["value"], TaskConditionShape=shape,
                        Param1=p, Param2=q, Param3=z, ConditionItems=pairs(params.get("List", [])),
                        GuideID=guide, Rewards=pairs(ref["Reward"]), TaskBuildingType=ref["BuildingType"]["name"],
                        SourceBuildingType=ref["BuildingType"]["value"])
        for key in ("FinishValue", "ShowTips", "QuestValue", "NPCTalkID", "Priority", "TipsDelayTime",
                    "GuideConversationDelayTime", "GuideConversationID"):
            expected[key] = ref[key]
        verify("Task", i, expected)
        if ch <= 40 and kind == "BuildingUpLevelTo":
            maxima[p] = max(maxima[p], ref["FinishValue"])
        if i not in batch:
            continue
        assert ref["NPCTalkID"] == ref["GuideConversationID"] == 0 and not old["unlocks"]
        path = []
        visit(guide, path, i)
        actions = [nodes[n]["action"] for n in path]
        assert guide == int(old["guide"]) and desc == old["description"]
        assert path and join(path) == old["guide_nodes"] and join(actions) == old["actions"]
        check_target(old, actions, i, ref["FinishValue"], p, q, kind)
        assert fields(expected["Rewards"]) == old["reward"]
        for r in expected["Rewards"]:
            rid = r["Id"]
            assert 0 < r["Num"] <= 2**63 - 1
            auto = items[rid]["AutoUse"]
            assert auto == (rid in settings["AutoUseItemIDs"]) == (str(rid) in old["auto_use"].split("|"))
            display = exported("TaskRewardDisplay")[rid]
            verify("TaskRewardDisplay", rid, display)
            for key in ("NameTextID", "DescriptionTextID"):
                if display[key]:
                    assert exported("Language")[int(exported("CommonText")[display[key]]["Context"])]
            rewards.append(dict(chapter=ch, position=pos, task_id=i, item=rid, amount=r["Num"], auto_use=auto,
                                icon=asset(display["IconPath"]), frame=asset(display["QualityFramePath"])))
        keys = ("chapter position task_id description original exported condition shape parameters target_value "
                "activation guide guide_nodes actions npc completion_guide unlocks reward auto_use excel consumer "
                "region server_day area_gate prerequisite fixed_dependency material_sources cost basis success restore "
                "risks dialogue resources evidence").split()
        detail = {k: old[k] for k in keys}
        if not detail["resources"].startswith("Assets/"):
            detail["resources"] = join(dict.fromkeys(nodes[n]["owner"] for n in path if nodes[n]["owner"].startswith("Assets/")))
        detail.update(next_chapter=nxt, reachable=ch in chain, result="配置一致",
                      unlock_check="无附加任务或功能解锁及完成触发映射", guide_count=len(path))
        details.append(detail)

by_kind = Counter(r["condition"] for r in details)
totals = Counter()
for reward in rewards:
    totals[reward["item"]] += reward["amount"]
assert len(details) == len(batch) == 418 and len(by_kind) == 8 and len(rewards) == len(details)
conditions = []
for kind, count in by_kind.items():
    group = [r for r in details if r["condition"] == kind]
    conditions.append(dict(condition=kind, count=count, shape=join(sorted({r["shape"] for r in group})),
                           first=group[0]["task_id"], last=group[-1]["task_id"],
                           max_goal=max(int(r["target_value"]) for r in group), basis=group[0]["basis"],
                           consumer=group[0]["consumer"], success=group[0]["success"], restore=group[0]["restore"]))
report = dict(scope="静态数据和现有目标绑定。无实际操作或领取结论。", original=len(all_ids),
              reachable=len(open_ids), chapters=len(chain), previous=len(open_ids)-len(batch),
              batch=len(details), batchChapters=len(chain)-40, boundaries=len(boundaries),
              terminal=chain[-1], deferred=chapters[114]["TaskId"], first=batch[0], last=batch[-1],
              byCondition=by_kind, byShape=Counter(r["shape"] for r in details), rewards=totals,
              autoUse=sum(r["auto_use"] for r in rewards), guideNodes=len(nodes),
              guideReferences=sum(map(len, usage.values())), directTransfers=sum(direct in r["actions"] for r in details),
              maxLevels=maxima, preflightInputs=len(baseline), changed=changed, files=FILES)
save("chapters", summary)
save("boundaries", boundaries)
save("tasks-418", details)
save("conditions", conditions)
save("rewards", rewards)
save("guides", [dict(row, tasks=join(usage[n])) for n, row in nodes.items()])
payload = json.dumps(report, ensure_ascii=False, indent=2) + "\n"
if CHECK_ONLY:
    assert (OUT / "validation.json").read_text(encoding="utf-8") == payload
else:
    (OUT / "validation.json").write_text(payload, encoding="utf-8")
print(json.dumps({k:v for k,v in report.items() if k != "files"}, ensure_ascii=False, indent=2))

