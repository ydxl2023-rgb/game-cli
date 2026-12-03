"""Independent final13 actual1080 strong, UI-clock, pool, weak/retry and old-callback cases."""
from pathlib import Path
import hashlib
import importlib.util
import json
import shutil
import subprocess
import sys
import time
import traceback
import zipfile

from PIL import Image

BASE = Path(__file__).resolve().parent
stage = sys.argv[1]
HERE = BASE / stage
HERE.mkdir(exist_ok=True)
spec = importlib.util.spec_from_file_location("protected_route", BASE.parent / "independent-final2/run.py")
r = importlib.util.module_from_spec(spec)
spec.loader.exec_module(r)
r.HERE = HERE
derived = []


def guard(name):
    command = [sys.executable, str(r.ROOT / "tools/first-battle/fidelity/exact/native_prefs_guard.py"), "verify", str(r.CLIENT / "Library/MW024Guard/native-d4b-final4-20261201.json"), str(r.ROOT / "tools/first-battle/fidelity/exact/guard/native-d4b-final4-20261201.json"), "--expected-sha", "53322bb25d81684f2500ad55692834724f3941ca84f58793d1dc601923cc0635"]
    value = subprocess.run(command, capture_output=True, encoding="utf8")
    r.save(name, {"exit": value.returncode, "stdout": value.stdout, "stderr": value.stderr})
    assert value.returncode == 0, value.stderr


def shot(label):
    name = "independent-final13-" + str(time.monotonic_ns())
    r.independent("Capture", name)
    source = r.CLIENT / "Library/MW024" / (name + ".png")
    deadline = time.monotonic() + 8
    while not source.exists() and time.monotonic() < deadline:
        time.sleep(.05)
    target = HERE / (label + "-native1080.png")
    shutil.copyfile(source, target)
    with Image.open(target) as image:
        assert image.size == (1080, 2400), image.size
        image.resize((720, 1600), Image.Resampling.BILINEAR).save(HERE / (label + "-derived720.png"))
    derived.append({"native": target.name, "nativeSha256": hashlib.sha256(target.read_bytes()).hexdigest(), "derived": label + "-derived720.png", "derivation": "Pillow bilinear1080x2400->720x1600"})
    (HERE / "derived-images.json").write_text(json.dumps(derived, indent=2) + "\n", encoding="utf8")


def inspect(label):
    value = json.loads(r.call("IndependentNumberAudit", "Snapshot"))
    r.save(label, value)
    return value


def actual_numbers(label):
    deadline = time.monotonic() + 10
    while time.monotonic() < deadline:
        value = inspect(label)
        live = [item for item in value["items"] if item["active"] and item["style"] == "BattleText_Damage" and item["meshVertices"] > 0]
        if live:
            assert all(item["canvasRenderer"] and item["textureSize"] == [2048, 2048] and not item["raycastTarget"] for item in live)
            assert all(item["meshVertices"] == len(item["value"]) * 4 and item["value"].startswith("-") for item in live)
            return value
        time.sleep(.1)
    raise RuntimeError("No independently observed actual damage mesh")


def strong():
    r.call("MiniwowExploreDispatchProbe", "Prepare")
    r.call("MiniwowTaskProbe", "EnterGame")
    time.sleep(2)
    deadline = time.monotonic() + 65
    while time.monotonic() < deadline:
        dispatched = json.loads(r.call("MiniwowExploreDispatchProbe", "Snapshot"))
        if len(dispatched["actual"]) == 3:
            break
        time.sleep(.35)
    else:
        raise RuntimeError("Three real dispatch owners did not arrive")
    r.save("actual-dispatches", dispatched)
    baseline = r.observe("town-baseline")
    r.click("TaskClick")
    time.sleep(.3)
    assert r.call("MiniwowTaskGuideProbe", "ClickGuide", "Main/MainPage/ExploreBtn").lower() == "true"
    time.sleep(1.5)
    shot("map")
    r.save("map-items", json.loads(r.call("MiniwowBattleMapRewardSetup", "RuntimeAudit")))
    r.click("StageClick", retry=True)
    time.sleep(.5)
    r.click("SelectClick", retry=True)
    time.sleep(.4)
    shot("stage")
    r.click("GatherClick", retry=True)
    r.wait_depart()
    time.sleep(1.5)
    gathering = json.loads(r.call("MiniwowBattleDeploymentProbe", "Inspect"))
    r.save("gathering", gathering)
    assert gathering["render"] == {"width": 1080, "height": 2400}
    party = [item for item in gathering["world"] if item["renderer"] and any(key in item["source"] for key in ["20025", "20029", "20033"])]
    assert len(party) == 3 and all("NativeGathering" in item["path"].split("/") for item in party)
    shot("gathering")
    entered = r.depart()
    r.save("entered-uncommitted", entered)
    assert not entered["attempt"] and not entered["receipts"] and entered["gold"] == 19000
    time.sleep(1.6)
    actual_numbers("actual-damage-1x")
    shot("actual-damage-1x")
    assert inspect("speed-1x")["speed"] == 1
    r.save("pool-start", json.loads(r.call("IndependentNumberAudit", "BeginPool")))
    deadline = time.monotonic() + 6
    while time.monotonic() < deadline:
        pool = json.loads(r.call("IndependentNumberAudit", "PoolStatus"))
        if pool["status"] != "watching":
            break
        time.sleep(.15)
    assert pool["status"] == "complete", pool
    r.save("synthetic-pool-exercise", pool)
    time.sleep(1.5)
    r.save("synthetic-showcase", {"result": r.call("MiniwowBattleNumberProbe", "Showcase"), "classification": "display-only synthetic Damage(-888),Heal(+42),Dodge"})
    time.sleep(.3)
    inspect("synthetic-before-speed-toggle")
    shot("synthetic-1x-to2x")
    r.click("ContinueClick", retry=True)
    assert inspect("speed-2x")["speed"] == 2
    time.sleep(1.6)
    actual_numbers("actual-damage-2x")
    shot("actual-damage-2x")
    r.call("MiniwowBattleNumberProbe", "Showcase")
    time.sleep(.4)
    inspect("synthetic-at2x")
    shot("synthetic-at2x")
    time.sleep(1.4)
    result = r.settle()
    r.save("result", result)
    report = json.loads(r.probe("Report"))["battle"]
    r.save("report", report)
    hp = [lane["encounters"][-1]["rounds"][-1]["actions"][-1]["heroHp"] for lane in report["formation"]]
    assert report["ruleVersion"] == 2 and hp == [65, 58, 44]
    assert result["wins"] == 3 and result["gold"] == 19000 and not result["claimed"] and result["passed"] == [101001]
    time.sleep(1)
    shot("settlement")
    r.click("ContinueClick", retry=True)
    returned = r.town(baseline)
    r.save("returned-unclaimed", returned)
    assert returned["gold"] == 19000
    clean = inspect("returned-cleanup")
    assert clean["items"] == [] and clean["presenters"] == []
    shot("returned-unclaimed")
    r.click("TaskClick", retry=True)
    time.sleep(.4)
    assert r.observe("manual-claim")["gold"] == 19400
    r.probe("RepeatClaim")
    assert r.observe("duplicate-claim")["gold"] == 19400
    print("current strong v2, return/manual400/duplicate passed", flush=True)


def boundary():
    r.probe("Prepare", False)
    r.call("MiniwowTaskProbe", "EnterGame")
    time.sleep(3)
    baseline = r.observe("town-baseline")
    previous = None
    for attempt in range(2):
        r.select()
        r.depart()
        time.sleep(1.7)
        actual_numbers("weak-" + str(attempt) + "-actual-damage")
        r.click("ContinueClick", retry=True)
        assert inspect("weak-" + str(attempt) + "-2x")["speed"] == 2
        result = r.settle(previous)
        report = json.loads(r.probe("Report"))["battle"]
        r.save("weak-" + str(attempt) + "-result", result)
        r.save("weak-" + str(attempt) + "-report", report)
        assert result["wins"] == 1 and result["gold"] == 19000 and not result["passed"] and not result["claimed"]
        assert [lane["encounters"][-1]["rounds"][-1]["actions"][-1]["heroHp"] for lane in report["formation"]] == [0, 0, 44]
        assert result["attempt"] != previous and len(result["receipts"]) == attempt + 1
        previous = result["attempt"]
        r.probe("RepeatClaim")
        assert r.observe()["gold"] == 19000
        time.sleep(.6)
        shot("weak-" + str(attempt) + "-settled")
        r.click("ContinueClick", retry=True)
        r.town(baseline)
        clean = inspect("weak-" + str(attempt) + "-clean")
        assert clean["items"] == [] and clean["presenters"] == []
        print("actual weak attempt " + str(attempt + 1) + " passed", flush=True)
    r.select()
    r.depart()
    time.sleep(1.7)
    actual_numbers("retirement-active-actual-damage")
    closed = json.loads(r.call("MiniwowBattleNumberProbe", "RememberAndClose"))
    r.save("active-and-pending-closed", closed)
    assert closed["pendingShowsQueuedBeforeSynchronousClose"] == 3
    r.town(baseline)
    clean = inspect("closed-number-objects")
    assert clean["items"] == [] and clean["presenters"] == []
    r.select()
    fresh = r.depart()
    time.sleep(1.7)
    actual_numbers("fresh-before-retired-completions")
    late = json.loads(r.call("MiniwowBattleNumberProbe", "LateNumbers"))
    r.save("retired-completion-twice", late)
    assert late["oldObjectsAbsent"]
    current = r.observe("new-attempt-after-late")
    assert current["active"] == fresh["active"] and current["attempt"] == previous and current["rooms"] == 3 and current["gold"] == 19000
    assert len(current["receipts"]) == 2
    inspect("fresh-after-retired-completions")
    shot("fresh-retained-after-old-completions")
    time.sleep(1.5)
    stable = r.observe("fresh-stable")
    assert stable["active"] == fresh["active"] and stable["attempt"] == previous and len(stable["receipts"]) == 2
    r.independent("Close")
    r.town(baseline)
    clean = inspect("final-number-cleanup")
    assert clean["items"] == [] and clean["presenters"] == []
    print("active/pending cancellation and twice-retired completion passed", flush=True)


capture = None
checkpoint = None
started = False
root_observer = False
own_observer = False
guard("native-before")
assert r.cli("run", "status")["isPlaying"] is False
try:
    r.start_play()
    started = True
    r.call("MiniwowHomeProbe", "SetResolution", 1080, 2400)
    checkpoint = json.loads(r.probe("Backup"))
    r.save("backup", checkpoint)
    r.call("System.Reflection.Assembly", "LoadFrom", str(BASE / "IndependentNumberAudit.dll"))
    capture = r.CLIENT / r.call("MiniwowBattleVisualCapture", "Begin")
    (HERE / "source.txt").write_text(str(capture), encoding="utf8")
    r.call("MiniwowBattleNumberProbe", "Begin")
    root_observer = True
    r.call("IndependentNumberAudit", "Begin")
    own_observer = True
    {"strong": strong, "boundary": boundary}[stage]()
    errors = r.cli("console", "--type", "error", "--count", "12")
    r.save("console", errors)
    assert errors["totalCount"] == 0, errors
    r.save("result-status", {"passed": True, "stage": stage})
except BaseException:
    (HERE / "FAILURE.txt").write_text(traceback.format_exc(), encoding="utf8")
    raise
finally:
    try:
        try:
            if own_observer:
                r.save("own-observer-end", json.loads(r.call("IndependentNumberAudit", "End", str(HERE / "independent-number-frames.json"))))
        finally:
            try:
                if root_observer:
                    ended = json.loads(r.call("MiniwowBattleNumberProbe", "End", "independent-final13-" + stage))
                    shutil.copyfile(r.CLIENT / ended["path"], HERE / "delivered-probe-number-frames.json")
            finally:
                if capture:
                    r.end_capture()
                    assert r.call("MiniwowBattleVisualCapture", "Ready").lower() == "true"
                    shutil.copyfile(capture / "frames.tsv", HERE / "timestamps.tsv")
                    with zipfile.ZipFile(HERE / "original-frames.zip", "w", zipfile.ZIP_STORED) as archive:
                        for file in sorted(capture.iterdir()):
                            archive.write(file, file.name)
    finally:
        if checkpoint:
            r.restore(checkpoint)
        elif started:
            r.cli("run", "stop")
        assert r.cli("run", "status")["isPlaying"] is False
        guard("native-after")

if capture:
    stamps = (HERE / "timestamps.tsv").read_text(encoding="utf8").splitlines()
    summary = {"rawFrames": len(stamps), "duration": float(stamps[-1].split("\t")[0]), "rawZipSha256": hashlib.sha256((HERE / "original-frames.zip").read_bytes()).hexdigest(), "render": [1080, 2400], "capture": [720, 1600]}
    (HERE / "summary.json").write_text(json.dumps(summary, indent=2) + "\n", encoding="utf8")
print("independent final13 " + stage + " passed", flush=True)
