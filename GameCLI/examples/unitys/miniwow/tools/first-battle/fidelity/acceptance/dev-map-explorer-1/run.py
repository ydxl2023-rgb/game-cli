"""Actual introductory journey projection plus explicitly detached native presentation samples."""
from pathlib import Path
import hashlib
import importlib.util
import json
import shutil
import sys
import time

HERE = Path(__file__).resolve().parent
sys.argv = [__file__, "map-explorer"]
spec = importlib.util.spec_from_file_location("route_helpers", HERE.parent / "independent-final2/run.py")
r = importlib.util.module_from_spec(spec)
spec.loader.exec_module(r)
r.HERE = HERE
events = []


def audit(label):
    data = json.loads(r.call("MiniwowBattleMapExplorerSetup", "RuntimeAudit"))
    events.append({"label": label, "wallTime": time.time(), "data": data})
    (HERE / "events.json").write_text(json.dumps(events, indent=2), encoding="utf8")
    return data


r.start_play()
checkpoint = json.loads(r.probe("Backup"))
r.save("backup", checkpoint)
capture = None
try:
    r.probe("Prepare", True)
    r.save("projection-rules", json.loads(r.call("MiniwowBattleMapExplorerSetup", "VerifyProjection")))
    capture = r.CLIENT / r.call("MiniwowBattleVisualCapture", "Begin")
    (HERE / "source.txt").write_text(str(capture), encoding="utf8")
    r.call("MiniwowTaskProbe", "EnterGame")
    time.sleep(5)
    r.click("TaskClick")
    time.sleep(.3)
    assert r.call("MiniwowTaskGuideProbe", "ClickGuide", "Main/MainPage/ExploreBtn").lower() == "true"
    phases = set()
    deadline = time.monotonic() + 45
    while time.monotonic() < deadline:
        data = audit("actual-introductory-journey")
        active = [marker for marker in data["markers"] if marker["active"]]
        if data["phase"] not in phases:
            r.shot("actual-" + data["phase"])
        phases.add(data["phase"])
        if data["phase"] == "Completed":
            assert not data["actual"] and not active and not any(data["occupied"])
            break
        if active:
            assert len(active) == 1
            assert active[0]["powerCount"] == 0, "Fixture energy is actually zero, despite full health"
        time.sleep(.2)
    else:
        raise RuntimeError("Actual introductory journey did not complete")
    assert "Traveling" in phases and "Executing" in phases, phases
    r.call("MiniwowExploreProbe", "Unload")
    for state in range(6):
        sample = json.loads(r.call("MiniwowBattleMapExplorerSetup", "SamplePresentation", state))
        r.save("synthetic-source-state-" + str(state), sample)
        assert sample["syntheticPresentationOnly"]
        assert [marker["powerCount"] for marker in sample["markers"] if marker["active"]] == [0, 2, 5]
        time.sleep(.5)
        r.shot("synthetic-state-" + str(state))
    r.click("MapExplorerSelect1")
    assert audit("actual-footer-click")["selectedId"] == 129
    r.click("Explorer2")
    assert audit("actual-marker-click")["selectedId"] == 133
    r.call("MiniwowExploreProbe", "Reload")
    time.sleep(.4)
    assert not any(audit("actual-completed-clears-detached-samples")["occupied"])
    r.click("StageClick", retry=True)
    time.sleep(.4)
    r.click("SelectClick", retry=True)
    time.sleep(.3)
    r.click("GatherClick", retry=True)
    r.wait_depart()
    r.inspect("gather-after-map-change")
    r.shot("gather-after-map-change")
    errors = r.cli("console", "--type", "error", "--count", "12")
    r.save("console", errors)
    assert errors["totalCount"] == 0, errors
    r.save("result-status", {"passed": True, "actualPhases": sorted(phases),
                             "syntheticSamplesAreGameplay": False, "battleNotPlayed": True})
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
hashes = {path.name: hashlib.sha256(path.read_bytes()).hexdigest() for path in HERE.iterdir()
          if path.is_file() and path.name != "sha256.json"}
(HERE / "sha256.json").write_text(json.dumps(hashes, indent=2), encoding="utf8")
print("actual intro projection and detached native presentation samples passed")
