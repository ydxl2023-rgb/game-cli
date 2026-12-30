"""Verify original routes and replay immutable natural snapshots without opening the player's profile."""
from pathlib import Path
from hashlib import sha256
import json
import re

ROOT = Path(__file__).resolve().parents[3]
HISTORY = "tools/chapter-one-closeout/acceptance/final-fresh-01/"
hashes = {}


def read(path):
    data = (ROOT / path).read_bytes()
    hashes[path] = sha256(data).hexdigest()
    return json.loads(data)


def table(key):
    return read(f"research/config-study/tables/{key}.json")


def exported(key):
    return read(f"client/Assets/Data/Jsons/Excels/{key}Config.bytes")["data"]


def snapshot(key):
    return read(HISTORY + key + ".json")


def check(ok, key):
    if not ok:
        raise ValueError(key)


def routes():
    tasks = exported("Task")
    guides = exported("TaskGuide")
    original = {row["TaskID"]: row for row in table("tbtask")}
    nodes = {row["ID"]: row for row in table("tbguidetask")}
    ids = next(row["TaskId"] for row in table("tbchaptertask") if row["ID"] == 1)
    check(len(ids) == 18 and exported("TaskChapter")["1"]["TaskIDs"] == ids, "order")
    language = exported("Language")
    result = {}
    for key in ids:
        source = original[key]
        task = tasks[str(key)]
        check(language[task["Description"]] == source["TaskDescription"], key)
        node = task["GuideID"]
        check(node == source["JumpType"], key)
        route = {}
        while node > 0:
            check(node not in route, node)
            row = guides[str(node)]
            src = nodes[node]
            action = src["Action"]
            arg = src["ActionParam"][0]
            if action == "Navigation":
                dest = re.fullmatch(r".+_(\d+)/Collider", arg).group(1)
                expected = f"Navigate({dest})"
            elif action == "Wait":
                expected = f"Wait({arg})"
            elif action == "GuideFinger":
                expected = f'GuideFinger("{arg}")'
            else:
                raise ValueError(row)
            check(row["ActionExpression"] == expected and row["FailureNextID"] == src["FNextID"] == 0
                  and row["NextID"] == src["NextID"] and row["NeedSave"] == src["NeedSave"]
                  and row["GroupID"] == src["GroupID"] and row["SourceGuideType"] == src["GuideType"]["value"], node)
            route[node] = expected
            node = row["NextID"]
        result[key] = route
    check(sum(bool(r) for r in result.values()) == 14, "14 nonzero entries")
    return result


def history():
    states = {}
    for phase in ["Movie", "Introduction", "FetchWater", "CarryWater", "Thanks", "Claim",
                  "FetchSecondWater", "CarryHotelWater", "HotelThanks", "CarryHospitalWater",
                  "SecondClaim", "ClearDebris", "RescuePerson", "AwaitRecruit"]:
        snap = snapshot("phase-" + phase)
        expected = {"CarryWater": 10, "CarryHotelWater": 10, "HotelThanks": 5, "CarryHospitalWater": 5}
        check(snap["phase"] == phase and snap["water"] == expected.get(phase, 0), phase)
        check(not snap["save"]["buildings"] and snap["save"]["heroId"] == 0, phase)
        states[phase] = [snap["tracked"], snap["status"], snap["water"]]
    check(states["Claim"] == [60001, "Completed", 0] and states["SecondClaim"] == [60002, "Completed", 0], "claim")
    check(states["RescuePerson"][0] == 60003 and states["AwaitRecruit"][0] == 60004, "rescue")
    initial = snapshot("initial-hero-accepted-before-stop")
    check(initial["save"]["heroId"] == 125 and initial["save"]["recruitmentAcknowledged"], "hero")
    check([t["id"] for t in initial["tasks"] if t["status"] == "Claimed"] == [60001, 60002, 60003, 60004], "claim order")
    check(initial["tracked"] == 60101 and initial["save"]["items"]["70001"] == 19000, "before repair")
    repaired = snapshot("before-claim-60101")["save"]
    check(repaired["buildings"]["60018"] == 1 and repaired["items"]["70001"] == 18720, "after repair")
    pairs = []
    for path in sorted((ROOT / HISTORY).glob("*-before-stop.json")):
        label = path.name.removesuffix("-before-stop.json")
        first = snapshot(label + "-before-stop")
        second = snapshot(label + "-after-restart")
        for key in ("phase", "water", "tracked", "status", "tasks", "save"):
            check(first[key] == second[key], (label, key))
        pairs.append(label)
    check(len(pairs) == 21, "restart count")
    return states, pairs


def configuration():
    actions = exported("OpeningRescue")
    expected = [(60001,60019,10,1.5,0), (60002,60017,5,1.5,0), (60002,60018,5,1.5,0),
                (60003,60018,0,3,0), (60003,60018,0,1,1)]
    for i, values in enumerate(expected, 1):
        row = actions[str(i)]
        check(tuple(row[k] for k in ("TaskID","BuildingID","WaterCost","DurationSeconds","AutoClaim")) == values, i)
    check(next(row["Model"] for row in table("tbhero") if row["ID"] == 125) == ["hero_20025/hero_20025_v"], "125")
    price = next(row["BuildingUpCost"] for row in table("tbbuildinglevel") if row["ID"] == 60018001)
    check([(r["Id"],r["Num"]) for r in price] == [(70001,280)], "price")
    text = exported("CommonText")
    language = exported("Language")
    gold = exported("HomeBuildingItem")["70001"]["NameTextID"]
    return language[text["360801"]["Context"]].format(language[text[str(gold)]["Context"]])


if __name__ == "__main__":
    result = {"routes": routes(), "shortage": configuration()}
    result["historicalStates"], result["historicalRestarts"] = history()
    result["sha256"] = hashes
    print(json.dumps(result, ensure_ascii=False, indent=2))
