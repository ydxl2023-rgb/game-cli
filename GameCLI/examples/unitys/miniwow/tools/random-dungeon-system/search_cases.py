"""Integrated MW-072 search and calendar cases. Requires an already protected Review at Login."""
from pathlib import Path
import hashlib
import json
import time
import traceback

ROOT = Path(__file__).resolve().parents[2]
VILLAGE = "home.homeentity.village"
TICKS = 10_000_000
HOUR = 3600 * TICKS


def config(name):
    return json.loads((ROOT / f"client/Assets/Data/Jsons/Excels/{name}Config.bytes").read_bytes())["data"]


def active(save):
    return {key: value for key, value in save["explore"]["randomEvents"].items()
            if value["areaId"] == 1 and value["status"] != 3}


def validate_clock(test):
    assert (test["first"], test["repeat"], test["busy"], test["wrong"], test["full"]) == (
        "Applied", "Unavailable", "Gathered", "Unavailable", "Unavailable"), test
    assert test["protectedAll"] and test["unchanged"] and test["balance"] == 2 and test["payments"] == 1
    assert test["deadline"] == test["now"] + 1 and not test["early"] and test["due"]
    assert len(test["area2"]) == 3
    assert all(item["areaId"] == 2 and item["expiresTicks"] == test["later"] + 54000 * TICKS
               for item in test["area2"])
    for stage, start, end in zip(test["stages"], (0, 8, 10, 12, 14, 16, 18, 20, 22),
                                  (8, 10, 12, 14, 16, 18, 20, 22, 24), strict=True):
        assert stage["hour"] == start and stage["tick"] == stage["actual"]
        assert stage["next"] == stage["tick"] + (end - start) * HOUR


def validate_tasks(rows, after):
    targets = {t["ID"]: t for t in config("Task").values() if 60000 <= t["ID"] < 70000
               and t["SourceConditionType"] in (91, 77, 112, 127)}
    assert len(rows) == len(targets) == 26 and {r["id"] for r in rows} == set(targets)
    assert [sum(r["sourceType"] == n for r in rows) for n in (91, 77, 112, 127)] == [17, 4, 4, 1]
    measured = {91: sum(e["victories"] for e in after["explore"]["randomEvents"].values()),
                77: after["tax"]["collections"], 127: len(after["explore"]["search"]["purchases"])}
    defs = config("ExploreRandomEvent")
    for row in rows:
        t = targets[row["id"]]
        assert (row["sourceType"], row["target"], row["param1"], row["param2"]) == (
            t["SourceConditionType"], t["FinishValue"], t["Param1"], t["Param2"]), row
        assert not any(row[k] for k in ("wrongKind", "wrongTask", "wrongArea", "wrongQuality", "zero",
                                         "before", "partialReplay", "repeated")), row
        assert row["applied"] and row["progress"] == t["FinishValue"] and row["status"] == "Completed", row
        assert row["partialProgress"] == int(t["FinishValue"] > 1), row
        if row["sourceType"] == 112:
            definition = defs[str(row["definition"])]
            assert row["declaredAreaWins"] and row["value"] == t["FinishValue"]
            assert (definition["AreaID"], definition["Quality"]) == (t["Param1"], t["Param2"])
        else:
            assert not row["declaredAreaWins"] and row["value"] == measured[row["sourceType"]], row


def validate_payment(before, after):
    events = active(after)
    assert before["items"]["83009"] == 1 and after["items"].get("83009", 0) == 0
    old = before["explore"]["search"]["purchases"]
    fresh = after["explore"]["search"]["purchases"]
    assert len(fresh) == len(old) + 1
    receipt, = [fresh[key] for key in fresh.keys() - old.keys()]
    assert (receipt["areaId"], receipt["ticketId"], receipt["amount"]) == (1, 83009, 1)
    assert len(events) == 3 and not (events.keys() & active(before).keys())
    assert {item["eventId"]: item for item in receipt["discoveries"]} == events
    area = config("ExploreArea")["1"]
    points = set(zip(area["RandomX"], area["RandomY"]))
    occupied = {(v["x"], v["y"]) for v in events.values()}
    assert len(occupied) == 3 and occupied <= points
    defs = config("ExploreRandomEvent")
    level = config("ExploreLevel")[str(before["explore"]["areaLevels"]["1"])]
    for row in events.values():
        source = defs[str(row["defId"])]
        assert row["areaId"] == source["AreaID"] == 1 and row["status"] == 0
        assert row["discoveryLevelId"] == level["ID"] and level["QualityWeights"][source["Quality"]] > 0
        assert row["expiresTicks"] == receipt["createdTicks"] + 54000 * TICKS


def validate_page(page, events, height):
    assert page["height"] == height and page["width"] == 1080 and page["area"] == 1
    assert page["open"] and page["background"] == Path(config("ExploreArea")["1"]["MapPath"]).stem
    assert page["labels"]["Balance"] == "0" and page["labels"]["Cost"] == "x1"
    assert "下次自动刷新" in page["labels"]["Time"]
    controls = {c["name"]: c for c in page["controls"]}
    for name in ["SearchBtn", "CloseBtn", "MapMotion_SearchBtn"]:
        c = controls[name]
        bottom = 64 if height == 2400 else 0
        top = height - (96 if height == 2400 else 0)
        assert -1 <= c["left"] < c["right"] <= 1081 and bottom-1 <= c["bottom"] < c["top"] <= top+1, c
    assert len(page["markers"]) == len(events)
    defs = config("ExploreRandomEvent")
    for event in events.values():
        marker, = [m for m in page["markers"] if abs(m["x"]-(event["x"]-360)*.9) < .1
                   and abs(m["y"]+event["y"]*.9) < .1]
        source = defs[str(event["defId"])]
        assert marker["quality"] == "expl_icon_42_" + str(source["Quality"]+1)
        assert marker["icon"] == Path(source["IconPath"]).stem


def run(r, path):
    raw = Path(path).read_bytes()
    assert hashlib.sha256(raw).hexdigest() == "57e7d1eac0f0fbf719fef14bb8518408ec8366a4256cfdcf8158d6858304fb82"
    prefs = json.loads(raw)
    save = json.loads(prefs[VILLAGE])
    assert not save["items"].get("83009") and not active(save)
    assert r.call("MiniwowPrebattleProbe", "IsLoginReady").lower() == "true"
    area = config("ExploreArea")["1"]
    x, y = area["RandomX"][0], area["RandomY"][0]
    key = "072-declared-short-expiry"
    save["items"]["83009"] = 1
    failures = []

    def observer(method, *args):
        return json.loads(r.call("SearchObserver", method, *args))

    def load():
        r.call("System.Reflection.Assembly", "LoadFrom", str(Path(r.arguments.observer).resolve()))

    def check(label, action, *args):
        try:
            action(*args)
        except Exception:
            failures.append(dict(case=label, error=traceback.format_exc()))
            r.save("search-issues", failures)

    def inspect(label):
        value = observer("Inspect")
        r.save("search-" + label, value)
        return value

    def viewport(height):
        r.call("MiniwowHomeProbe", "SetResolution", 1080, height)
        r.wait_read(lambda: json.loads(r.call("MiniwowHomeProbe", "GameViewGeometry"))["renderSize"]
                    == [1080, height], "GameView " + str(height), 15)
        r.wait_read(lambda: (observer("Inspect") or {}).get("height") == height, "canvas " + str(height), 15)
        inset = observer("Insets", height == 2400)
        r.save("search-inset-" + str(height), inset)
        if height == 2400 and inset["views"] + inset["layouts"] == 0:
            failures.append({"case": "insets", "error": "No active safe-area consumer"})

    def close_to_login(label):
        if r.call("MiniwowPrebattleProbe", "IsLoginReady").lower() != "true":
            r.return_login(label)

    try:
        r.button("EnterClick", False)
        deadline = 621355968000000000 + time.time_ns() // 100 + 30 * TICKS
        save["explore"]["randomEvents"][key] = dict(eventId=key, defId=1, areaId=1, x=x, y=y,
            discoveryLevelId=1, expiresTicks=deadline, status=0, assemblies=[], victories=0)
        prefs[VILLAGE] = json.dumps(save, ensure_ascii=False)
        r.save("search-declared-input", prefs)
        r.save("search-input-origin", dict(source=str(path), natural=False, edits={"83009": 1,
               "declaredSlot": key, "deadlineUtcTicks": deadline}, clock="system UTC unchanged",
               detachedCases="Snapshot only, area 2, status, tickets, clock. TaskCases uses detached TaskEntity "
                             "with real counts and declared area-quality victories; no task rewards or receipts."))
        r.call("MiniwowPrebattleProbe", "RestoreUser", str((r.output / "search-declared-input.json").resolve()))
        r.full_restart()
        load()
        def home_ready():
            state = r.observe()
            return state["save"] if state.get("input") else None
        started = r.wait_read(home_ready, "restarted search Home input", 30)
        r.save("search-restarted-input", started)
        assert started["items"].get("83009") == 1, "declared ticket absent after full restart"
        assert started["explore"]["currentAreaId"] == 1
        assert not started["explore"]["search"]["purchases"], "stale paid history"
        assert active(started).get(key, {}).get("expiresTicks") == deadline, "declared slot missing or expired"
        assert all(started["explore"]["randomEvents"][k]["attemptId"] == v["attemptId"]
                   for k, v in save["explore"]["randomEvents"].items() if k != key)
        with r.video("search-visible", resize=True):
            r.button("MapClick")
            r.button("MapMotion_SearchBtn")
            r.button("SearchBtn", False)
            opened = inspect("before-expiry")
            first = r.observe()["save"]
            r.save("search-before-expiry-save", first)
            if key in active(first) and opened["ticks"] < deadline:
                def expired():
                    current = r.observe()["save"]
                    return current if key not in current["explore"]["randomEvents"] else None
                expired_save = r.wait_read(expired, "declared event naturally expired on live timer", 32)
                r.save("search-after-expiry-save", expired_save)
                last = inspect("after-expiry")
                if last["ticks"] < deadline or last["labels"]["Time"] == opened["labels"]["Time"]:
                    failures.append({"case": "expiry", "error": "clock or timer did not cross boundary"})
            else:
                failures.append({"case": "expiry", "error": "initial frame missed live short window"})
            before = r.observe()["save"]
            r.save("search-before-payment", before)
            r.button("SearchBtn")
            after = r.observe()["save"]
            r.save("search-after-payment", after)
            check("payment", validate_payment, before, after)
            def task_cases():
                rows = observer("TaskCases")
                r.save("search-task-apply", rows)
                validate_tasks(rows, after)
            check("task-apply", task_cases)
            initial = active(after)
            r.wait_read(lambda: (observer("Inspect") or {}).get("labels", {}).get("Balance") == "0",
                        "actual post-debit label", 10)
            check("1920", validate_page, inspect("paid-1920"), initial, 1920)
            r.button("CloseBtn")
            r.button("MapMotion_SearchBtn")
            r.button("SearchBtn", False)
            check("reopen", validate_page, inspect("reopened-1920"), initial, 1920)
            try:
                for h in (2160, 2340, 2400):
                    viewport(h)
                    check(str(h), validate_page, inspect("geometry-" + str(h)), initial, h)
                r.button("SearchBtn")
                denied = inspect("denied")
                no_debit = r.observe()["save"]
                r.save("search-after-denial", no_debit)
                if ("不足" not in denied["labels"]["Feedback"] or no_debit["items"].get("83009", 0) or
                        active(no_debit) != initial or no_debit["explore"]["search"] != after["explore"]["search"]):
                    failures.append({"case": "insufficient", "error": "denial feedback or ledger mismatch"})
                r.button("CloseBtn")
                r.button("MapMotion_SearchBtn")
                r.button("SearchBtn", False)
                check("reopen-2400", validate_page, inspect("reopened-2400"), initial, 2400)
            finally:
                try:
                    observer("Insets", False)
                finally:
                    r.call("MiniwowHomeProbe", "SetResolution", 1080, 1920)
            r.button("CloseBtn")
            r.button("MapMotion_SearchBtn", False)
            boundary = observer("Boundaries")
            r.save("search-declared-boundaries", boundary)
            check("clock", validate_clock, boundary)
            r.return_login("search-paid")
        r.full_restart()
        r.wait_read(lambda: r.observe()["input"], "search restart Home", 30)
        restored = r.observe()["save"]
        r.save("search-restored", restored)
        if (restored["items"].get("83009", 0) or active(restored) != initial or
                restored["explore"]["search"] != after["explore"]["search"]):
            failures.append({"case": "restart", "error": "check paid receipt, scheduled refresh and event ids"})
    finally:
        r.save("search-issues", failures)
        close_to_login("after-search")
    assert not failures, failures

