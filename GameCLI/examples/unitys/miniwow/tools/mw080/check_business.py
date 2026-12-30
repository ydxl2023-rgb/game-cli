"""Read-only comparison of original daily/trial contracts, workbook and runtime export."""

import json
import re
from pathlib import Path

from openpyxl import load_workbook


ROOT = Path(__file__).resolve().parents[2]
SCOPE = (80007, 80011, 90032, 90033, 90034, 90035, 90050, 90065, 90081)


def read(path):
    return json.loads((ROOT / path).read_text(encoding="utf-8-sig"))


def source(name):
    return read(f"research/config-study/tables/tb{name}.json")


def export(name):
    return read(f"client/Assets/Data/Jsons/Excels/{name}Config.bytes")["data"]


def workbook_rows(book, sheet, ids):
    workbook = load_workbook(ROOT / f"config/prop{book}.xlsx", read_only=True, data_only=True)
    try:
        rows = workbook[sheet].iter_rows(min_row=2, values_only=True)
        columns = next(rows)
        return {r[0]: dict(zip(columns, r)) for r in rows if r[0] in ids}
    finally:
        workbook.close()


def check():
    gates = {x["ID"]["value"]: x["UnlockNeedCondition"] for x in source("featureunlock")}
    daily = export("DailySetting")["1"]
    trial = export("GrowthTrialSetting")["5"]
    for feature, gate in ((daily["FeatureID"], daily["RequiredTaskID"]),
                          (trial["FeatureID"], trial["RequiredTaskID"]),
                          (1058, export("ManorGlobal")["1"]["UnlockTaskID"])):
        condition, = gates[feature]
        assert condition["Type"]["name"] == "ChapterTask" and condition["Value"] == gate, feature
    assert trial["DurationDays"] == 7
    pools = export("DailyPool")
    daily_ids = set()
    for pool in source("dailytask"):
        runtime = pools[str(pool["ID"])]
        assert runtime["TaskIDs"] == pool["TaskId"]
        assert runtime["StageIDs"] == pool["ProgressTaskID"]
        assert runtime["CreateDay"] == pool["UnlockNeedCondition"][0]["Value"]
        daily_ids.update(runtime["TaskIDs"])
    field = next(a for a in source("taskorientedactivity") if a["ID"] == 5)["TaskField"]
    days = export("GrowthTrialTask")
    groups = export("GrowthTrialGroup")
    assert list(map(int, field)) == trial["DayIDs"] == list(map(int, days))
    day_by_task = {}
    for day, day_tasks in field.items():
        row = days[day]
        assert day_tasks["List"] == row["TaskIDs"] == [
            task for group in row["GroupIDs"] for task in groups[str(group)]["TaskIDs"]]
        for task in row["TaskIDs"]:
            assert task not in day_by_task
            day_by_task[task] = int(day)
    assert len(daily_ids) == 11 and len(day_by_task) == 85
    requested = daily_ids.union(day_by_task)
    raw = {row["TaskID"]: row for row in source("task") if row["TaskID"] in requested}
    excel = workbook_rows("Task", "Task", requested)
    exported = export("Task")
    enums = (ROOT / "client/Assets/Scripts/Config/client/ExcelEnumDefine.cs").read_text(encoding="utf-8-sig")
    for key in ("TaskConditionType", "TaskConditionShape"):
        body = enums.split("public enum E" + key, 1)[1].split("}", 1)[0]
        values = {k: int(v) for k, v in re.findall(r"(\w+)\s*=\s*(\d+)", body)}
        for task in requested:
            assert values[excel[task][key]] == exported[str(task)][key], (task, key)
    for task in sorted(requested):
        original, sheet, runtime = raw[task], excel[task], exported[str(task)]
        condition = original["FinishConditionType"]
        params = original["FinishConditionValues"]
        assert condition["name"] == sheet["TaskConditionType"], task
        assert params["$type"].split(".")[-1] == sheet["TaskConditionShape"], task
        expected = dict(SourceConditionType=condition["value"], FinishValue=original["FinishValue"],
                        GuideID=original["JumpType"])
        for key in ("Param1", "Param2", "Param3"):
            expected[key] = params.get(key, 0)
        for key, value in expected.items():
            assert value == sheet[key] == runtime[key], (task, key, value, sheet[key], runtime[key])
        rewards = [{k: item[k] for k in ("Id", "Num")} for item in original["Reward"]]
        assert rewards == runtime["Rewards"], task
        assert ",".join("{%d,%d}" % (r["Id"], r["Num"]) for r in rewards) == sheet["Rewards"], task
        if task in SCOPE:
            print(task, day_by_task.get(task, "daily"), condition["name"],
                  runtime["FinishValue"], runtime["GuideID"])
    chapters = workbook_rows("Task", "TaskChapter", {113, 114})
    runtime_chapters = export("TaskChapter")
    for chapter, successor in ((113, 114), (114, 0)):
        assert chapters[chapter]["NextChapterID"] == runtime_chapters[str(chapter)]["NextChapterID"] == successor, chapter
    print("PASS 11 daily + 85 trial, 3 feature gates, 113 -> 114 -> 0")


if __name__ == "__main__":
    if not __debug__:
        raise SystemExit("Assertions must be enabled")
    check()
