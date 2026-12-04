"""Record actual three-hero world arrivals, native map selection, cancel/reentry and a complete first battle."""
from pathlib import Path
import hashlib
import importlib.util
import json
import shutil
import sys
import time
import zipfile

HERE = Path(__file__).resolve().parent
sys.argv = [__file__, "dispatch"]
spec = importlib.util.spec_from_file_location("route_helpers", HERE.parent / "independent-final2/run.py")
r = importlib.util.module_from_spec(spec)
spec.loader.exec_module(r)
r.HERE = HERE
events = []


def snapshot(label):
    data = json.loads(r.call("MiniwowExploreDispatchProbe", "Snapshot"))
    events.append({"label": label, "wallTime": time.time(), "data": data})
    (HERE / "events.json").write_text(json.dumps(events, indent=2), encoding="utf8")
    return data


capture = None
r.start_play()
checkpoint = json.loads(r.probe("Backup"))
r.save("backup", checkpoint)
try:
    r.save("detached-rules", json.loads(r.call("MiniwowExploreDispatchProbe", "VerifyRules")))
    r.call("MiniwowExploreDispatchProbe", "Prepare")
    capture = r.CLIENT / r.call("MiniwowBattleVisualCapture", "Begin")
    (HERE / "source.txt").write_text(str(capture), encoding="utf8")
    r.call("MiniwowTaskProbe", "EnterGame")
    time.sleep(2)
    deadline = time.monotonic() + 65
    observed_departing = False
    while time.monotonic() < deadline:
        data = snapshot("actual-world-departure-and-arrival")
        assert data["gold"] == 19000 and not data["receipts"] and not data["passed"]
        observed_departing |= any(hero["phase"] == 1 for hero in data["dispatches"])
        if len(data["actual"]) == 3:
            break
        time.sleep(.3)
    else:
        raise RuntimeError("Three actual world actors did not all reach the original exit")
    assert observed_departing
    assert {hero["heroId"] for hero in data["actual"]} == {125, 129, 133}
    assert all(hero["hiddenByDispatch"] for hero in data["world"])
    baseline = r.observe("town-before-map")
    r.click("TaskClick")
    time.sleep(.3)
    assert r.call("MiniwowTaskGuideProbe", "ClickGuide", "Main/MainPage/ExploreBtn").lower() == "true"
    time.sleep(1.5)
    r.shot("actual-three-explorers")
    audit = json.loads(r.call("MiniwowBattleMapExplorerSetup", "RuntimeAudit"))
    r.save("actual-map", audit)
    assert sum(audit["occupied"]) == 3
    assert sum(marker["active"] for marker in audit["markers"]) == 3
    expected = {hero["heroId"]: hero["power"] for hero in snapshot("actual-map-state")["actual"]}
    assert sorted(marker["powerCount"] for marker in audit["markers"] if marker["active"]) == sorted(expected.values())
    r.click("MapExplorerSelect1")
    selected = json.loads(r.call("MiniwowBattleMapExplorerSetup", "RuntimeAudit"))
    r.save("clicked-current-second-explorer", selected)
    assert selected["selectedId"] == audit["actual"][1]["heroId"]
    r.click("StageClick", retry=True)
    time.sleep(.4)
    r.click("SelectClick", retry=True)
    time.sleep(.3)
    old = snapshot("before-gather-suspends-explorers")["dispatches"]
    r.click("GatherClick", retry=True)
    r.wait_depart()
    suspended = snapshot("live-gathering-suspends-real-dispatches")
    assert all(hero["phase"] == 6 for hero in suspended["dispatches"])
    assert not suspended["actual"]
    r.inspect("gather-three-native-models")
    r.shot("gather-three-native-models")
    r.click("GatherBack", retry=True)
    r.town(baseline)
    time.sleep(.4)
    resumed = snapshot("cancelled-gather-releases-current-owner")
    assert all(hero["dispatchId"] != next(item["dispatchId"] for item in old if item["heroId"] == hero["heroId"])
               for hero in resumed["dispatches"])
    late = json.loads(r.call("MiniwowExploreDispatchProbe", "ReplayRetiredArrivals", json.dumps(old)))
    r.save("retired-explore-arrivals", late)
    assert late["unchanged"]
    r.select()
    r.depart()
    outcome = r.settle()
    r.save("battle-outcome", outcome)
    assert outcome["wins"] == 3 and outcome["gold"] == 19000 and not outcome["claimed"]
    report = json.loads(r.probe("Report"))["battle"]
    r.save("battle-report", report)
    health = [lane["encounters"][-1]["rounds"][-1]["actions"][-1]["heroHp"] for lane in report["formation"]]
    assert health == [65, 58, 44], health
    time.sleep(1.2)
    r.shot("result")
    r.click("ContinueClick", retry=True)
    returned = r.town(baseline)
    assert returned["gold"] == 19000
    r.click("TaskClick", retry=True)
    time.sleep(.4)
    assert r.observe()["gold"] == 19400
    r.probe("RepeatClaim")
    assert r.observe()["gold"] == 19400
    r.save("after-return", snapshot("returned-and-manual-claim"))
    errors = r.cli("console", "--type", "error", "--count", "12")
    r.save("console", errors)
    assert errors["totalCount"] == 0, errors
    r.save("result-status", {"passed": True, "actualExplorers": 3,
        "retiredArrivalsChangedState": False, "wins": 3, "health": health, "manualClaim": 400})
finally:
    try:
        if capture:
            r.end_capture()
            shutil.copyfile(capture / "frames.tsv", HERE / "frames.tsv")
    finally:
        r.restore(checkpoint)
if capture:
    spec = importlib.util.spec_from_file_location("encoder", HERE.parent / "record.py")
    encoder = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(encoder)
    encoder.encode(capture, HERE)
    with zipfile.ZipFile(HERE / "raw-frames.zip", "w", zipfile.ZIP_STORED) as archive:
        for path in sorted(capture.glob("*.jpg")):
            archive.write(path, path.name)
        archive.write(capture / "frames.tsv", "frames.tsv")
hashes = {path.name: hashlib.sha256(path.read_bytes()).hexdigest() for path in HERE.iterdir()
          if path.is_file() and path.name != "sha256.json"}
(HERE / "sha256.json").write_text(json.dumps(hashes, indent=2), encoding="utf8")
print("actual three-hero dispatch, map, cancellation/reentry and full v2 route passed")
