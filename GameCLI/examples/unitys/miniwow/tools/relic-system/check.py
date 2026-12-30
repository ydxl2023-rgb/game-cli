"""MW-079 read-only consistency checks. Run with Python and openpyxl."""
import json
import re
from pathlib import Path
from collections import Counter

import openpyxl

ROOT = Path(__file__).resolve().parents[2]


def table(name):
    path = ROOT / "research/config-study/tables" / ("tb" + name + ".json")
    return json.loads(path.read_text(encoding="utf-8-sig"))


def exported(name):
    path = ROOT / "client/Assets/Data/Jsons/Excels" / (name + "Config.bytes")
    return {int(key): value for key, value in json.loads(path.read_bytes())["data"].items()}


def index(rows, key):
    result = {row[key]: row for row in rows}
    if len(result) != len(rows):
        raise ValueError(f"Duplicate {key}")
    return result


def check(value, expected, label):
    if value != expected:
        raise ValueError(f"{label}: {value!r} != {expected!r}")


def condition(row):
    return row["Type"]["name"], row["Value"]


def inventory():
    feature, = [r for r in table("featureunlock") if r["ID"]["value"] == 1024]
    check(sorted(map(condition, feature["UnlockNeedCondition"])),
          [("ChapterTask", 63213), ("ServerDay", 2)], "1024")
    packs = index(table("explorationpack"), "Id")
    check(sorted(packs), [1, 2], "pools")
    check(packs[1]["UnlockCondition"], None, "first pool")
    check(condition(packs[2]["UnlockCondition"]), ("ServerDay", 22), "second pool")
    relics = index(table("relic"), "ID")
    levels = index(table("reliclevelup"), "ID")
    stars = index(table("relicstarup"), "ID")
    items = index(table("item"), "Id")
    fragments = set()
    seen = []
    for pool, pack in packs.items():
        check((pack["CostID"], pack["CostNum"]), (190004, 1), pool)
        weights = [s["Num"] for s in pack["StoneProb"]]
        for stone in pack["StoneProb"]:
            check(stone["Id"] in items, True, stone["Id"])
        count = 0
        for group in pack["RelicProb"]:
            weights.extend([group["FullRate"], group["FragRate"]])
            for drop in group["Relics"]:
                key = drop["DropID"]
                seen.append(key)
                count += 1
                row = relics[key]
                check(row["Quality"], group["Quality"], key)
                frag = row["FragNum"]
                fragments.add(frag["Id"])
                check(bool(row["Icon"] and items[frag["Id"]]["Icon"]
                           and frag["Num"] > 0 and drop["Num"] > 0), True, key)
                for n in range(row["MaxLv"] + 1):
                    level = levels[key * 1000 + n]
                    check(level["ResonanceLevel"], n, key)
                    if 1 <= n <= 5:
                        cost, = level["LevelUpConsumption"]
                        check((cost["Id"], cost["Num"]), (190003, [5, 5, 10, 10, 20][n-1]), key)
                        check(condition(level["RelicLevelUpCondition"]),
                              ("MapId", [1, 2, 2, 3, 3][n-1]), key)
                for n in range(row["MaxStar"] + 1):
                    check(stars[key * 1000 + n]["StarTier"], n, key)
        check((count, sum(weights), min(weights) > 0), (23, 10002, True), pool)
        print(f"Pool {pool}: {count} entries, total weight {sum(weights)}")
    check(sorted(seen), sorted(relics), "coverage")
    check(len(fragments), 46, "fragments")
    print(f"{len(seen)} relics, {len(levels)} level rows, {len(stars)} star rows")


def economy():
    for name, sheet, expected in [
        ("Shop", "ShopGoods", {406:(190004,5), **{k:(190004,2) for k in (419,428,437,447)}}),
        ("Arena", "ArenaShop", {5002:(190004,1), 5003:(190003,5)}),
        ("Daily", "DailyStage", [30,60,90]),
        ("GrowthTrial", "GrowthTrialProgress", [5,25,50,80,120]),
    ]:
        book = openpyxl.load_workbook(ROOT / f"config/prop{name}.xlsx", read_only=True)
        try:
            rows = [r for r in book[sheet].values if isinstance(r[0], int)]
            if isinstance(expected, dict):
                actual = {r[0]: r[1:3] for r in rows if r[0] in expected}
            else:
                actual = [r[2] for r in rows]
            check(actual, expected, sheet)
            print(sheet, actual)
        finally:
            book.close()


def tasks():
    book = openpyxl.load_workbook(ROOT / "config/propTask.xlsx", read_only=True)
    try:
        def rows(sheet):
            return {r[0]: r for r in book[sheet].values if isinstance(r[0], int)}
        check(rows("TaskChapter")[113][3], 0, "113 successor")
        check(exported("TaskChapter")[113]["NextChapterID"], 0, "runtime chapter 113")
        guides = rows("TaskGuide")
        runtime_guides = exported("TaskGuide")
        for node in range(9009001, 9009007):
            check(guides[node][8], node + 1 if node < 9009006 else -1, node)
            check((runtime_guides[node]["ActionExpression"], runtime_guides[node]["NextID"]),
                  guides[node][7:9], node)
        local = rows("Task")
    finally:
        book.close()
    source = index(table("task"), "TaskID")
    runtime = exported("Task")
    chapters = {k for r in table("chaptertask") for k in r["TaskId"]}
    for item, expected in [(190004, {63011:10, 63302:1, 63306:5, 63309:5}),
                           (190003, {63012:30, 62907:10, 63499:10})]:
        original, actual = Counter(), Counter()
        for key in chapters:
            for reward in source[key]["Reward"]:
                if reward["Id"] == item:
                    original[key] += reward["Num"]
            if key in local:
                for amount in re.findall(r"{%d,([0-9]+)}" % item, str(local[key][15])):
                    actual[key] += int(amount)
        check(dict(original), expected, item)
        check(dict(actual), expected, item)
        deposits = Counter()
        for key in chapters.intersection(runtime):
            for grant in runtime[key]["Rewards"]:
                if grant["Id"] == item:
                    deposits[key] += grant["Num"]
        check(dict(deposits), expected, f"runtime rewards {item}")
        print(f"{item}: {sum(actual.values())} in {len(actual)} chapter rewards")
    activity, = [a for a in table("taskorientedactivity") if a["ID"] == 5]
    goals = [k for field in activity["TaskField"].values() for k in field["List"]]
    check(len(set(goals)), 85, "activity 5")
    setting = exported("GrowthTrialSetting")[5]
    trial = exported("GrowthTrialTask")
    check([key for day in setting["DayIDs"] for key in trial[day]["TaskIDs"]], goals, "trial order")
    boxes = exported("GrowthTrialProgress")
    check([boxes[key]["ProgressValue"] for key in setting["ProgressIDs"]], [5,25,50,80,120], "trial boxes")
    pool, = [p for p in exported("DailyPool").values() if 80010 in p["TaskIDs"]]
    check(pool["CreateDay"], 2, "runtime daily pool")
    stages = exported("DailyStage")
    check([stages[key]["Threshold"] for key in pool["StageIDs"]], [30,60,90], "runtime daily stages")
    daily, = [d for d in table("dailytask") if 80010 in d["TaskId"]]
    check(list(map(condition, daily["UnlockNeedCondition"])), [("CreateDay", 2)], 80010)
    for offset, (param, target) in enumerate(zip([3,3,3,5,5,0,0,1,1], [1,3,5,1,3,3,5,1,3])):
        key = 90041 + offset
        check(goals.count(key), 1, key)
        row = source[key]
        check((row["FinishConditionType"]["value"], row["FinishConditionValues"]["Param1"],
               row["FinishValue"]), (116 if offset < 5 else 117, param, target), key)
    check(source[80010]["FinishConditionType"]["name"], "RelicDrawTimes", 80010)
    preserved = {
        61431: ("OpenSystem", 97, 55, 1, 1, 1055006),
        61423: ("ReceiveTrialOfGrowthReward", 99, 65, 0, 1, 1055003),
        150002: ("RelicDrawTimes", 118, 66, 0, 10, 1032006),
    }
    for key, (kind, raw, mapped, param, amount, guide) in preserved.items():
        original = source[key]
        product = runtime[key]
        check((original["FinishConditionType"]["name"], original["FinishConditionType"]["value"],
               original["FinishConditionValues"].get("Param1",0), original["FinishValue"], original["JumpType"]),
              (kind, raw, param, amount, guide), ("reference task",key))
        check((product["SourceConditionType"], product["TaskConditionType"], product["Param1"],
               product["FinishValue"], product["GuideID"]), (raw,mapped,param,amount,guide), ("installed task",key))
        check(key in chapters, key != 150002, ("chapter membership",key))
        check(any(key in chapter["TaskIDs"] for chapter in exported("TaskChapter").values()),
              key != 150002, ("installed chapter membership",key))
        print(key, kind, amount, "guide", guide)
    check(runtime[80010]["FinishValue"], 1, "daily draw threshold")
    for key in [80010, *range(90041, 90050)]:
        row = source[key]
        check(row["JumpType"], 9009001, key)
        product = runtime[key]
        check((product["SourceConditionType"], product["Param1"], product["FinishValue"], product["GuideID"]),
              (row["FinishConditionType"]["value"], row["FinishConditionValues"].get("Param1", 0),
               row["FinishValue"], row["JumpType"]), key)
        check((product["TaskConditionType"], product["TaskConditionShape"]),
              (66, 1) if key == 80010 else (36 if key < 90046 else 37, 3), key)
        print(key, row["FinishConditionType"]["name"], row["FinishConditionValues"].get("Param1"), row["FinishValue"])


if __name__ == "__main__":
    economy()
    inventory()
    tasks()
