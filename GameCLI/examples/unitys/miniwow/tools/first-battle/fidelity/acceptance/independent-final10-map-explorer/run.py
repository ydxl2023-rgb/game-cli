"""Independent final10 actual single journey and detached identity/rendering acceptance."""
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
    r.call("System.Reflection.Assembly", "LoadFrom", str(HERE / "IndependentMapExplorerV2.dll"))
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
        r.save("world-"+data["phase"],json.loads(r.call("MiniwowExploreProbe","Snapshot")))
        expected={"Leaving":0,"Traveling":1,"Executing":1,"Returning":0,"Completed":0}[data["phase"]]
        assert len(active)==expected and len(data["actual"])==expected and sum(data["occupied"])==expected,data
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
    detached_baseline=json.loads(r.call("IndependentMapExplorerV2","Snapshot"))
    r.save("detached-baseline",detached_baseline)
    for state in range(6):
        sample = json.loads(r.call("MiniwowBattleMapExplorerSetup", "SamplePresentation", state))
        r.save("synthetic-source-state-" + str(state), sample)
        assert sample["syntheticPresentationOnly"]
        assert [marker["powerCount"] for marker in sample["markers"] if marker["active"]] == [0, 2, 5]
        r.save("independent-state-"+str(state),json.loads(r.call("IndependentMapExplorerV2","Snapshot")))
        time.sleep(.5)
        r.shot("synthetic-state-" + str(state))
    r.click("MapExplorerSelect1")
    assert audit("actual-footer-click")["selectedId"] == 129
    r.click("Explorer2")
    assert audit("actual-marker-click")["selectedId"] == 133
    # Identity must survive a refresh and changed list order, not index zero.
    def checked_refresh(mode,label,ids,selected):
        value=json.loads(r.call("IndependentMapExplorerV2","Refresh",mode))
        r.save(label,value)
        assert value["ids"]==ids and value["selectedId"]==selected,value
        assert value["durableHash"]==detached_baseline["durableHash"],value
        return value
    before=json.loads(r.call("IndependentMapExplorerV2","Snapshot"))
    same=checked_refresh(0,"same-order-refresh",[125,129,133],133)
    assert [x["stateStarted"] for x in before["markers"]]==[x["stateStarted"] for x in same["markers"]]
    checked_refresh(1,"reversed-selection",[133,129,125],133)
    r.click("MapExplorerSelect2")
    after=json.loads(r.call("IndependentMapExplorerV2","Snapshot"));r.save("reordered-footer-click",after)
    assert after["selectedId"]==125,after
    checked_refresh(0,"reordered-refresh",[133,129,125],125)
    filtered=checked_refresh(4,"cross-area-filter",[133,129,125],125)
    assert [x["heroId"] for x in filtered["markers"] if x["active"]]==[129,125],filtered
    r.click("MapExplorerSelect0")
    after=json.loads(r.call("IndependentMapExplorerV2","Snapshot"));r.save("off-area-footer-click",after)
    assert after["selectedId"]==133,after
    checked_refresh(2,"selected-removed-fallback",[129,125],129)
    empty=checked_refresh(3,"owned-but-no-dispatch",[],0)
    assert empty["ownedCount"]==3 and not any(empty["occupied"]) and not any(x["active"] for x in empty["markers"]),empty
    r.call("MiniwowBattleMapExplorerSetup","SamplePresentation",5)
    # Native clip expectations are decoded from supplied source, not copied from runtime sampler.
    source=json.loads((HERE.parents[1]/"exact/map-explorer-assets/sources.json").read_text(encoding="utf8"))
    state_names=["None","Herb","Fishing","Mining","Move","Battle"]
    clip_samples=[]
    for native in source["clips"]:
        page=native["node"]["gears"][0]["pages"][0]
        state=next(i for i,p in enumerate(source["controllers"][2]["pages"]) if p[0]==page)
        frame_data=native["native"]["frames"]
        durations=[(native["native"]["intervalMs"]+f["addDelayMs"])/1000 for f in frame_data]
        total=sum(durations);last_start=sum(durations[:-1])
        for elapsed in [0,.067,last_start+.03,total-.01,total+.01]:
            values=json.loads(r.call("IndependentMapExplorerV2","SampleClip",state,elapsed))
            selected=next(v for v in values if v["active"])
            assert selected["state"]==state_names[state]
            assert all(abs(a-b)<1e-5 for a,b in zip(selected["durations"],durations))
            local=elapsed%total;expected=0
            while expected<len(durations)-1 and local>=durations[expected]:local-=durations[expected];expected+=1
            assert selected["sprite"].endswith(frame_data[expected]["output"]),(selected,expected)
            clip_samples.append({"state":state_names[state],"elapsed":elapsed,"expectedFrame":expected,"actual":selected})
    r.save("independent-clip-timing",clip_samples)
    assert json.loads(r.call("IndependentMapExplorerV2","Snapshot"))["durableHash"]==detached_baseline["durableHash"]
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
