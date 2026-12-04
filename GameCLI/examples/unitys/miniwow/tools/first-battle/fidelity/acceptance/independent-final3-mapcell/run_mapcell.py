from pathlib import Path
import importlib.util
import json
import sys
import time
sys.argv = [__file__, "strong"]
base_path = Path(__file__).resolve().parent.parent / "independent-final2/run.py"
spec = importlib.util.spec_from_file_location("final3_route", base_path)
r = importlib.util.module_from_spec(spec)
spec.loader.exec_module(r)
r.HERE = Path(__file__).resolve().parent
original_start = r.start_play
original_select = r.select

def start():
    original_start()
    r.call("System.Reflection.Assembly", "LoadFrom", str(r.HERE / "IndependentMapCell.dll"))

def cell():
    return json.loads(r.call("IndependentMapCell", "Snapshot"))

def selected(gather=True, natural=False):
    if not natural:
        return original_select(gather, natural)
    r.click("TaskClick")
    time.sleep(.4)
    assert r.call("MiniwowTaskGuideProbe", "ClickGuide", "Main/MainPage/ExploreBtn").lower() == "true"
    samples = []
    deadline = time.monotonic() + 5
    while time.monotonic() < deadline:
        state = cell()
        samples.append(state)
        if state.get("present") and state["idleStarted"]:
            break
        time.sleep(.035)
    else:
        raise RuntimeError("Map cell did not hand off to idle")
    r.save("map-in-handoff", samples)
    assert state["entranceEnabled"] and state["idleEnabled"]
    assert state["entranceLayer"] == 0 and state["idleLayer"] == 1
    assert state["elapsed"] >= .5
    r.save("stage-at-half-second", r.button("StageClick"))
    r.click("StageClick", retry=True)
    time.sleep(.3)
    r.click("StageBackClick", retry=True)
    time.sleep(.6)
    before = cell()
    updates = []
    for _ in range(4):
        updates.append(json.loads(r.call("IndependentMapCell", "Invalidate")))
        time.sleep(.08)
    after = cell()
    r.save("repeated-invalidate", {"before": before, "samples": updates, "after": after})
    assert after["cellInstance"] == before["cellInstance"]
    assert after["entranceTime"] >= before["entranceTime"]
    assert all(x["idleStarted"] for x in updates)
    assert after["sceneName"] == after["expectedSceneName"] == "霍尔山"
    assert after["stageName"] == after["expectedStageName"] == "1.山脚"
    assert abs(after["backingWidth"] - after["stageWidth"] - 9) < .1
    r.shot("map-stable")
    r.click("CloseClick", retry=True)
    time.sleep(.25)
    assert not cell()["present"]
    r.call("MiniwowRecruitProbe", "RepeatOpen")
    reopened = cell()
    r.save("reopened-start", reopened)
    assert reopened["present"] and reopened["cellInstance"] != before["cellInstance"]
    assert not reopened["idleStarted"] and reopened["entranceTime"] < .5
    time.sleep(.65)
    restarted = cell()
    r.save("reopened-idle", restarted)
    assert restarted["cellInstance"] == reopened["cellInstance"] and restarted["idleStarted"]
    assert restarted["entranceEnabled"] and restarted["idleEnabled"]
    r.click("StageClick", retry=True)
    time.sleep(.4)
    r.click("SelectClick", retry=True)
    time.sleep(.4)
    r.click("FourthStageDrop", retry=True)
    time.sleep(.3)
    r.shot("locked-reward")
    r.click("DropTipClose", retry=True)
    time.sleep(.2)
    if gather:
        r.click("GatherClick", retry=True)

r.start_play = start
r.select = selected
r.main()
