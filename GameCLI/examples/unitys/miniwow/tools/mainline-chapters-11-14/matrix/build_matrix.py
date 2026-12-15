"""Rebuild the static chapter audit. Reads product files only, never invokes Unity or PlayerPrefs."""
import csv
import hashlib
import json
import re
from functools import lru_cache
from pathlib import Path
from openpyxl import load_workbook

OUT = Path(__file__).resolve().parent
ROOT = OUT.parents[2]
CLIENT = ROOT / "client"
STUDY = ROOT / "research/config-study/tables"
PRIOR = ROOT / "tools/task-dialogue-guide-foundation/matrix"
sources = {}


def source(path):
    sources[path.relative_to(ROOT).as_posix()] = hashlib.sha256(path.read_bytes()).hexdigest()
    return path


def original(name):
    return json.loads(source(STUDY / f"tb{name}.json").read_text("utf-8-sig"))


def read_csv(path, delimiter=","):
    with source(path).open(encoding="utf-8-sig", newline="") as fp:
        return list(csv.DictReader(fp, delimiter=delimiter))


def write(name, records):
    with (OUT / name).open("w", encoding="utf-8-sig", newline="") as fp:
        dst = csv.DictWriter(fp, fieldnames=records[0].keys())
        dst.writeheader()
        dst.writerows(records)


@lru_cache(None)
def excel(name):
    path = source(ROOT / "config" / f"prop{name}.xlsx")
    book = load_workbook(path, data_only=True, read_only=True)
    sheets = {}
    for page in book:
        page.reset_dimensions()
        values = iter(page.values)
        next(values)
        header = next(values)
        next(values)
        sheets[page.title] = {r[0]: dict(zip(header, r), row=index)
                              for index, r in enumerate(values, 4) if r and r[0] is not None}
    book.close()
    return sheets


@lru_cache(None)
def exported(name):
    path = source(CLIENT / f"Assets/Data/Jsons/Excels/{name}Config.bytes")
    return json.loads(path.read_text("utf-8-sig"))["data"]


def data(name, key):
    return exported(name)[str(key)]


def nums(raw):
    return [int(i) for i in re.findall(r"-?\d+", raw or "")]


def pairs(raw):
    return [{"Id": x["Id"], "Num": x["Num"]} for x in raw]


def compact(raw):
    return json.dumps(raw, separators=(",", ":"), ensure_ascii=False)


def checked_pairs(raw, row, saved, field):
    expected = pairs(raw)
    assert nums(row[field]) == [value for r in expected for value in r.values()], (row["ID"], field)
    assert saved[field] == expected, (row["ID"], field)
    return expected


def match(row, saved, fields):
    for field in fields.split():
        assert row[field] == saved[field], (row["ID"], field, row[field], saved[field])


def path_ok(path):
    return path and (CLIENT / path).is_file()


def verify_task(t, row, saved):
    task = t["TaskID"]
    kind = t["FinishConditionType"]
    args = t["FinishConditionValues"]
    assert row["TaskConditionType"] == kind["name"] and row["SourceConditionType"] == kind["value"]
    assert row["TaskBuildingType"] == t["BuildingType"]["name"]
    assert row["SourceBuildingType"] == t["BuildingType"]["value"]
    assert row["TaskConditionShape"] == args["$type"].split(".")[-1]
    for key in ("Param1", "Param2", "Param3"):
        assert row[key] == args.get(key, 0)
    assert row["GuideID"] == t["JumpType"]
    assert row["Description"] == t["TaskDescription"]
    assert data("Language", saved["Description"]) == t["TaskDescription"]
    same = "FinishValue ShowTips QuestValue NPCTalkID Priority TipsDelayTime GuideConversationDelayTime GuideConversationID Icon"
    for field in same.split():
        assert row[field] == t[field], (task, field)
    match(row, saved, same + " ID NumID SourceConditionType Param1 Param2 Param3 GuideID SourceBuildingType")
    checked_pairs(args.get("List", []), row, saved, "ConditionItems")
    return checked_pairs(t["Reward"], row, saved, "Rewards")


def walk(key, seen):
    if key <= 0 or key in seen:
        return
    seen.append(key)
    original_node = guides[key]
    row = task_book["TaskGuide"][key]
    match(row, data("TaskGuide", key), "GroupID SourceGuideType NeedSave ConditionExpression ActionExpression NextID FailureNextID")
    assert row["NextID"] == original_node["NextID"] and row["FailureNextID"] == original_node["FNextID"]
    assert row["GroupID"] == original_node["GroupID"] and row["NeedSave"] == original_node["NeedSave"]
    assert row["SourceGuideType"] == original_node["GuideType"]["value"]
    walk(row["NextID"], seen)
    walk(row["FailureNextID"], seen)


chapters = original("chaptertask")
tasks = {r["TaskID"]: r for r in original("task")}
guides = {r["ID"]: r for r in original("guidetask")}
items = {r["Id"]: r for r in original("item")}
features = original("featureunlock")
unlocks = original("taskunlock")
triggers = original("guidetrigger")
conversations = original("conversation")
labels = {r["ID"]: r["SimpleChinese"] for r in original("language")}
task_book = excel("Task")
recruit = excel("Recruit")
prior = {r["condition"]: r for r in read_csv(PRIOR / "consumers.tsv", "\t")}
descriptions = read_csv(ROOT / "tools/development-tasks/chapter-task-capabilities.csv")
notes = {int(r["任务"]): r for r in read_csv(OUT / "inputs.csv")}
ids = [task for c in chapters[:14] for task in c["TaskId"]]
assert [len(c["TaskId"]) for c in chapters[:14]] == [18, 5, 4, 5, 5, 4, 6, 5, 6, 5, 5, 5, 9, 14]
assert len(set(ids)) == 96 and set(notes) == set(ids)
assert not [r for r in unlocks if r["TaskId"] in ids]
assert not [r for r in triggers if any(str(i) in r["Param"] for i in ids)]
target_keys = {r["path"]: r["match"] for r in read_csv(PRIOR / "targets.csv")}
illustrations = {r["line"]: r for r in json.loads(source(OUT.parents[1] / "mainline-chapters-01-10/illustrations/assets.json").read_text("utf-8-sig"))}
automatic = {
    60003: "GuideStoryController.Story3_2:587",
    60004: "GuideStoryController.NewHeroPageClose:177",
    60112: "UIHornAnimationView.PlayStage1:98",
    60113: "StoryManager.CreateCallBubble:395",
    60114: "StoryManager.CreateCallBubble:395",
    60218: "UIHornAnimationView.PlayStage3:116",
}
records = []
displays = {}
nodes = {}
dialogues = {}
live = True
for chapter, ch in enumerate(chapters[:14], 1):
    assert chapter == ch["ID"]
    local = task_book["TaskChapter"][chapter]
    current = data("TaskChapter", chapter)
    assert nums(local["TaskIDs"]) == current["TaskIDs"] == ch["TaskId"]
    assert local["NextChapterID"] == current["NextChapterID"]
    if chapter < 14: assert local["NextChapterID"] == chapter+1
    else:
        assert local["NextChapterID"] == 0
    for pos, task in enumerate(ch["TaskId"], 1):
        position = len(records)
        plan = descriptions[position]
        assert (chapter, pos, task) == tuple(int(plan[k]) for k in ("chapter", "position", "task_id"))
        t = tasks[task]
        row = task_book["Task"][task]
        rewards = verify_task(t, row, data("Task", task))
        receiver = []
        for reward in rewards:
            iid = reward["Id"]
            item = items[iid]
            display = task_book["TaskRewardDisplay"][iid]
            match(display, data("TaskRewardDisplay", iid), "IconPath QualityFramePath HeroID")
            assert path_ok(display["IconPath"]) and path_ok(display["QualityFramePath"])
            assert item["AutoUse"] == (iid in data("TaskSetting", 1)["AutoUseItemIDs"])
            method = "HomeVillageEntity.Add"
            if item["AutoUse"]:
                hero = item["UseEffect"]["HeroId"]
                assert data("RecruitResult", hero)["AutoUseItemID"] == iid and display["HeroID"] == hero
                method = f"RecruitEntity.ActivateReward({hero})，重复转片"
            receiver.append(f"{iid}×{reward['Num']}→{method}")
            displays[iid] = dict(道具=iid,名称=labels.get(item["Name"], item["Name"]),原图=item["Icon"],
                                 自动使用=item["AutoUse"],效果=compact(item["UseEffect"]),处理=method,
                                 显示资源=display["IconPath"],品质框=display["QualityFramePath"])
        sequence = []
        walk(t["JumpType"], sequence)
        walk(t["GuideConversationID"], sequence)
        groups = []
        if t["NPCTalkID"]:
            groups.append(t["NPCTalkID"])
        step = recruit["RecruitStep"].get(task)
        if step:
            match(step, data("RecruitStep", task), "BuildingID RequiredTaskID DialogueGroupID AutoClaim RequiredBuildingLevel")
            if step["DialogueGroupID"] and step["DialogueGroupID"] not in groups:
                groups.append(step["DialogueGroupID"])
        for key in sequence:
            node = guides[key]
            target = task_book["TaskGuide"][key]
            if node["Action"] == "Conversation":
                groups.append(int(node["ActionParam"][0]))
            key_status = ""
            if node["Action"] == "GuideFinger":
                key_status = target_keys[node["ActionParam"][0]]
                if key_status == "missing": print(task,key,node["ActionParam"])
            nodes[key] = dict(既有目标类别=key_status,节点=key,原动作=node["Action"],原参数=compact(node["ActionParam"]),
                              正式动作=target["ActionExpression"],条件=target["ConditionExpression"],
                              模式=target["TaskGuideType"],持久=target["NeedSave"],
                              成功=node["NextID"],失败=node["FNextID"])
        gaps = []
        if t["NPCTalkID"] and (not step or step["DialogueGroupID"] != t["NPCTalkID"]):
            gaps.append("缺对应RecruitStep")
        if step and bool(step["AutoClaim"]) != (task in automatic):
            gaps.append("RecruitStep自动领取和原作不一致")
        if task != 60004 and not step and (task in automatic) != any(
                r["TaskID"] == task and r["AutoClaim"] for r in excel("Opening")["OpeningRescue"].values()):
            gaps.append("OpeningRescue自动领取和原作不一致")
        for group in groups:
            lines = [r for r in conversations if r["GroupID"] == group]
            assert lines
            for line in lines:
                dlg = recruit["RecruitDialogue"].get(line["ID"])
                if not dlg:
                    gaps.append(f"缺对话{line['ID']}")
                else:
                    match(dlg, data("RecruitDialogue", line["ID"]), "GroupID SpeakerTextID ContentTextID PortraitPath Direction")
                    if not path_ok(dlg["PortraitPath"]):
                        gaps.append(f"缺立绘{line['ID']}")
                if line["ExImage"]:
                    name = line["ExImage"].split("/")[-1]
                    if name == "hub_bg_28":
                        assert path_ok("Assets/Data/Widgets/Recruit/Images/hub_bg_28.png")
                    else:
                        art = illustrations[line["ID"]]
                        assert hashlib.sha256(source(CLIENT / art["destination"]).read_bytes()).hexdigest() == art["sha256"]
                        gaps.append(f"{name}原包无对应项，用户批准生成，实显待核")
                dialogues[line["ID"]] = dict(行号=line["ID"],组号=group,发言者=line["CharacterName"],
                                             原立绘=line["CharacterImg"],原附图=line["ExImage"],
                                             正式立绘=dlg["PortraitPath"] if dlg else "",朝向=line["Direction"])
        change = []
        if chapter in (6,7,8,9) and local["NextChapterID"]:
            change.append(f"章界{chapter}→{local['NextChapterID']}")
        if task in (61082,61088) and step:
            change.append("补入店铺对话步骤")
        if task in (60112,60113,60114,60218) and step and not step["AutoClaim"]:
            change.append("关闭招募步骤自动领取")
        if task in (60114, 60219):
            change.append("用户批准生成缺失附图，文件哈希已核")
        if task == 60975 and all(data("HeroResource", i)[field] for i in (137, 141) for field in ("BattleReady", "WorldReady")):
            change.append("137和141双就绪，另见economy.json")
        feature = [f"{f['ID']['value']} {f['ID']['name']}" for f in features
                   if any(c["Type"]["name"]=="ChapterTask" and c["Value"]==task for c in f["UnlockNeedCondition"])]
        source_rule = prior[row["TaskConditionType"]]
        note = notes[task]
        records.append(dict(章=chapter,位置=pos,任务=task,说明=t["TaskDescription"],
            原始依据=f"tbchaptertask[{chapter}].TaskId[{pos-1}] / tbtask.TaskID={task}",
            源表=f"propTask.Task!{row['row']} / TaskChapter!{local['row']}",条件=row["TaskConditionType"],
            原条件号=row["SourceConditionType"],参数=compact(t["FinishConditionValues"]),目标=t["FinishValue"],
            口径=note["口径"] or source_rule["rule_or_gap"],消费者=note["消费者"] or source_rule["source_or_required_event"],
            章前置="新档" if chapter==1 else f"第{chapter-1}章全领",章内前项=ch["TaskId"][pos-2] if pos>1 else "",
            后继位置=ids[position+1] if position+1<len(ids) else "止",正式下章=local["NextChapterID"],
            关联功能=" / ".join(feature),经济与资源前置=note["前置"],原建筑=row["TaskBuildingType"],NPC=t["NPCTalkID"],
            招募步骤门槛=f"{step['RequiredTaskID']}已领 / 建筑{step['BuildingID']}≥{step['RequiredBuildingLevel']}" if step else "",
            对话组=compact(groups),跳转=t["JumpType"],完成引导=t["GuideConversationID"],
            完成引导延迟毫秒=t["GuideConversationDelayTime"],提示延迟毫秒=t["TipsDelayTime"],
            引导节点=compact(sequence),动作=" → ".join(nodes[n]["正式动作"] for n in sequence),
            领取=("原作自动 " + automatic[task] if task in automatic else "手领 HUD/任务页"),
            奖励=compact(rewards),到账=" / ".join(receiver) or "无物品，仅任务状态",
            实现="任务核心字段已比对，章链"+("可达" if live else "未接通"),
            配置变化=" / ".join(change) or "沿用任务定义",风险=" / ".join(gaps+[note["风险"]] if note["风险"] else gaps),
            归属=note["归属"] or source_rule["owner"],自然运行="未验",重启恢复="未验"))
    live = live and local["NextChapterID"] == chapter+1
write("tasks.csv", records)
write("guides.csv", list(nodes.values()))
write("rewards.csv", list(displays.values()))
write("dialogues.csv", list(dialogues.values()))
(OUT / "sources.json").write_text(json.dumps(sources, ensure_ascii=False, indent=2)+"\n", encoding="utf-8")
print(f"{len(records)} tasks, {len(nodes)} guide nodes, {len(displays)} rewards, {len(dialogues)} dialogue lines")




