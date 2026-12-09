"""Independent final8 real route, reuses reviewed safe final7 fixture and read-only diagnostics."""
from pathlib import Path
import importlib.util
import json
import shutil
import sys
import time

sys.argv = [__file__, "route"]
path = Path(__file__).resolve().parent.parent / "independent-final2/run.py"
spec = importlib.util.spec_from_file_location("final7_route", path)
r = importlib.util.module_from_spec(spec)
spec.loader.exec_module(r)
r.HERE = Path(__file__).resolve().parent
events = []


def event(label):
    value = json.loads(r.call("IndependentFinal7Route", "Snapshot"))
    events.append({"label":label,"wallTime":time.time(),"state":value})
    (r.HERE/"events.json").write_text(json.dumps(events,indent=2),encoding="utf8")
    return value


r.start_play()
checkpoint = json.loads(r.probe("Backup"))
r.save("backup",checkpoint)
capture = None
try:
    r.probe("Prepare",True)
    r.call("MiniwowTaskProbe","EnterGame")
    time.sleep(5)
    r.call("System.Reflection.Assembly","LoadFrom",str(r.HERE/"IndependentFinal7Route.dll"))
    capture = r.CLIENT/r.call("MiniwowBattleVisualCapture","Begin")
    (r.HERE/"source.txt").write_text(str(capture),encoding="utf8")
    event("capture-begun")
    baseline = r.observe("town-baseline")
    time.sleep(.5)
    r.click("TaskClick")
    time.sleep(.3)
    assert r.call("MiniwowTaskGuideProbe","ClickGuide","Main/MainPage/ExploreBtn").lower()=="true"
    event("map-open")
    time.sleep(1.4)
    event("map-resting")
    r.shot("map-resting")
    r.click("StageClick",retry=True)
    time.sleep(.6)
    r.shot("stage-detail")
    r.click("SelectClick",retry=True)
    time.sleep(.3)
    r.click("GatherClick",retry=True)
    event("gather-open")
    limit = time.monotonic()+3
    while time.monotonic()<limit:
        event("gather-moving")
        time.sleep(.1)
    r.wait_depart()
    r.inspect("gather-owner")
    event("gather-ready")
    r.shot("gather-ready")
    r.click("DepartClick",retry=True)
    event("depart-click")
    limit = time.monotonic()+3
    while time.monotonic()<limit:
        event("march-iris-lanes")
        time.sleep(.1)
    bosses = []
    limit = time.monotonic()+130
    while time.monotonic()<limit:
        data = r.observe()
        bars = json.loads(r.independent("BossBars"))
        bosses.append({"wallTime":time.time(),"bars":bars})
        assert all(not b["bossPresent"] or b["enemySmallBarInstances"]==0 for b in bars),bars
        event("battle-poll")
        if data["attempt"]:
            break
        time.sleep(.6)
    else:
        raise RuntimeError("Current battle did not settle")
    r.save("boss-bars",bosses)
    r.save("result",data)
    assert data["wins"]==3 and data["gold"]==19000 and not data["claimed"]
    report = json.loads(r.probe("Report"))["battle"]
    r.save("report",report)
    assert [lane["encounters"][-1]["rounds"][-1]["actions"][-1]["heroHp"] for lane in report["formation"]]==[65,58,44]
    event("result-committed")
    limit = time.monotonic()+2.2
    while time.monotonic()<limit:
        event("result-animation")
        time.sleep(.08)
    r.shot("result-stable")
    r.save("result-formatting", json.loads(r.call("MiniwowBattleResultSetup", "RuntimeAudit")))
    r.click("ContinueClick",retry=True)
    event("return-click")
    limit = time.monotonic()+2
    inspected_loading = False
    while time.monotonic()<limit:
        state = event("return-loading")
        if not inspected_loading and limit-time.monotonic()<1.5:
            r.save("loading-formatting", json.loads(r.call("MiniwowBattleResultSetup", "RuntimeAudit")))
            r.shot("loading-current")
            inspected_loading = True
        time.sleep(.1)
    returned = r.town(baseline)
    r.save("returned",returned)
    assert returned["gold"]==19000
    r.shot("returned-pending")
    r.click("TaskClick",retry=True)
    time.sleep(.4)
    claimed = r.observe("claimed")
    assert claimed["gold"]==19400 and claimed["claimed"]
    r.probe("RepeatClaim")
    assert r.observe("duplicate-claim")["gold"]==19400
    event("manual-claim-complete")
    time.sleep(.5)
    errors = r.cli("console","--type","error","--count","12")
    r.save("console",errors)
    assert errors["totalCount"]==0,errors
finally:
    try:
        if capture:
            r.end_capture()
            shutil.copyfile(capture/"frames.tsv",r.HERE/"frames.tsv")
    finally:
        r.restore(checkpoint)
if capture:
    spec = importlib.util.spec_from_file_location("encode",r.HERE.parent/"record.py")
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    module.encode(capture,r.HERE)
r.save("result-status",{"passed":True,"wins":3,"manualClaim":400,"duplicateClaimChangedGold":False})
print("independent final8 result/loading UI route passed")
