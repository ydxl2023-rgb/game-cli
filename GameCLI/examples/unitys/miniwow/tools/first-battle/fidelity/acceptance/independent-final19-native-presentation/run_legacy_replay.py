"""Fresh protected historical FightLane replay. Run only after explicit final19 handoff."""
from pathlib import Path
import argparse
import hashlib
import importlib.util
import json
import shutil
import subprocess
import sys
import time
import traceback
import zipfile
import protected19_helpers as safe

parser = argparse.ArgumentParser()
parser.add_argument("fixture", choices=("pre19-strong", "pre19-weak", "pre19-strong-all-optional-absent", "pre19-weak-all-optional-absent"))
parser.add_argument("speed", type=int, choices=(1, 2))
parser.add_argument("--mutate-current-config", action="store_true")
parser.add_argument("--synthetic-multi-target", action="store_true")
parser.add_argument("--manifest-sha", required=True)
parser.add_argument("--attempt-tag", default="")
parser.add_argument("--aba", action="store_true")
parser.add_argument("--swapped", action="store_true")
args = parser.parse_args()
LEGACY = "IndependentLegacySwap19" if args.swapped else "IndependentLegacy19"
BASE = Path(__file__).resolve().parent
short_names = {"pre19-strong": "old-s", "pre19-weak": "old-w",
               "pre19-strong-all-optional-absent": "old-s-abs", "pre19-weak-all-optional-absent": "old-w-abs"}
stage = short_names[args.fixture] + "-" + str(args.speed) + "x" + ("-cfg" if args.mutate_current_config else "")
if args.synthetic_multi_target:
    stage += "-multi"
if args.attempt_tag:
    assert len(args.attempt_tag) <= 12 and args.attempt_tag.replace("-", "").isalnum()
    stage += "-" + args.attempt_tag
if args.aba:
    stage += "-aba"
if args.swapped:
    assert not args.synthetic_multi_target
    stage += "-swap"
HERE = BASE / stage
assert not HERE.exists(), "Preserve prior attempt and use a fresh attempt directory."
HERE.mkdir()
sys.argv = [__file__, stage]
spec = importlib.util.spec_from_file_location("protected", BASE.parent / "independent-final2/run.py")
r = importlib.util.module_from_spec(spec)
spec.loader.exec_module(r)
r.HERE = HERE
safe.install_token_refresh(r)
manifest = r.ROOT / "tools/first-battle/fidelity/exact/CANDIDATE-native-final19.json"
assert hashlib.sha256(manifest.read_bytes()).hexdigest() == args.manifest_sha
candidate = json.loads(manifest.read_text(encoding="utf8"))

def frozen(label):
    changed = [row["path"] for row in candidate["files"] if not (r.ROOT / row["path"]).is_file()
               or hashlib.sha256((r.ROOT / row["path"]).read_bytes()).hexdigest() != row["sha256"]]
    r.save(label, {"manifestSha256": args.manifest_sha, "files": len(candidate["files"]), "changed": changed})
    assert not changed, changed

def guard(label):
    command = [sys.executable, str(r.ROOT / "tools/first-battle/fidelity/exact/native_prefs_guard.py"), "verify",
               str(r.CLIENT / "Library/MW024Guard/native-d4b-final4-20261201.json"),
               str(r.ROOT / "tools/first-battle/fidelity/exact/guard/native-d4b-final4-20261201.json"),
               "--expected-sha", "53322bb25d81684f2500ad55692834724f3941ca84f58793d1dc601923cc0635"]
    value = subprocess.run(command, capture_output=True, encoding="utf8")
    r.save(label, {"exit": value.returncode, "stdout": value.stdout, "stderr": value.stderr})
    assert value.returncode == 0

checkpoint = capture = None
started = observing = loaded = False
frozen("frozen-before")
guard("native-before")
assert safe.quiescent(r)
try:
    started = True
    r.start_play()
    r.call("MiniwowHomeProbe", "SetResolution", 1080, 2400)
    checkpoint = json.loads(r.probe("Backup"))
    r.save("backup", checkpoint)
    for name in ("IndependentRoomFlow19", LEGACY, "IndependentHitAudit19", "IndependentSpeedAudit19", "IndependentBossHud19", "IndependentWorldBubbles19", "IndependentLegacyLoad19"):
        r.call("System.Reflection.Assembly", "LoadFrom", str(BASE / (name + ".dll")))
    loaded = True
    capture = r.CLIENT / r.call("MiniwowBattleVisualCapture", "Begin")
    (HERE / "capture-source.txt").write_text(str(capture), encoding="utf8")
    r.call("IndependentRoomFlow19", "Begin", stage)
    r.call("IndependentHitAudit19", "Begin")
    r.call("IndependentSpeedAudit19", "Begin")
    r.call("IndependentBossHud19", "Begin")
    observing = True
    r.probe("Prepare", True)
    r.call("MiniwowTaskProbe", "EnterGame")
    time.sleep(3)
    baseline = r.observe("town-baseline")
    if args.swapped:
        rosters = json.loads(r.independent("Rosters"))
        r.save("detached-rosters", rosters)
        assert all(rosters[key] for key in ("missing", "unowned", "duplicate", "healing", "identical"))
        freeze = json.loads(r.independent("DeploymentFreeze"))
        r.save("detached-deployment-freeze", freeze)
        assert freeze["unchanged"] and freeze["originalUnchanged"]
    r.save("world-labels-town", json.loads(r.call("IndependentWorldBubbles19", "Snapshot")))
    r.select(gather=False)
    fixture = BASE / "fixtures" / (args.fixture + ".json")
    raw_input = json.loads(fixture.read_text(encoding="utf8"))
    r.save("historical-input", raw_input)
    start_method = "StartSwapped" if args.swapped else ("StartMultiTarget" if args.synthetic_multi_target else "Start")
    started_input = json.loads(r.call(LEGACY, start_method, str(fixture), args.mutate_current_config))
    r.save("historical-start", started_input)
    assert started_input["syntheticOnly"] == args.synthetic_multi_target
    raw_input = started_input["input"]
    r.wait_depart()
    r.save("world-labels-gathering", json.loads(r.call("IndependentWorldBubbles19", "Snapshot")))
    entered = r.depart()
    r.save("historical-entered", entered)
    if args.swapped:
        assert [lane["hero"]["modelId"] for lane in raw_input["formation"]] == [129, 125, 133]
        assert [lane["hero"]["health"] for lane in raw_input["formation"]] == [89, 71, 100]
        source_names = {125: "hero_20025", 129: "hero_20029", 133: "hero_20033"}
        expected_by_id = {lane["hero"]["instanceId"]: lane["hero"] for lane in raw_input["formation"]}
        for row in entered["liveRoster"]:
            hero = expected_by_id[row["participant"]["instanceId"]]
            assert row["participant"] == hero
            assert source_names[hero["modelId"]] in row["skeleton"]
    state = json.loads(r.call(LEGACY, "Snapshot"))
    r.save("historical-initial", state)
    assert state["reportUnchanged"]
    rooms = state["roomState"]["rooms"]
    assert len(rooms) == 3
    for lane in raw_input["formation"]:
        bars = [bar for room in rooms for bar in room["healthComponents"]
                if bar["participant"] == lane["hero"]["instanceId"] and bar["instance"] is not None]
        assert len(bars) == 1, bars
        assert bars[0]["maximum"] == 100
        assert abs(bars[0]["fill"] - lane["hero"]["health"] / 100) < 1e-6, bars[0]
    if args.speed == 2:
        deadline = time.monotonic() + 12
        while True:
            try:
                click = json.loads(r.call("IndependentSpeedAudit19", "ClickAndRead", "historical2x"))
                break
            except RuntimeError as error:
                if "button is obscured: ContinueClick" not in str(error) or time.monotonic() >= deadline:
                    raise
                time.sleep(.15)
        r.save("real-speed-control", click)
        assert click["clicked"] and click["after"]["runtimeSpeed"] == 2
    deadline = time.monotonic() + 140
    while time.monotonic() < deadline:
        result = r.observe()
        if result["attempt"] == raw_input["attemptId"]:
            break
        time.sleep(.25)
    else:
        raise RuntimeError("Historical report did not finish through real room playback")
    r.save("historical-result", result)
    state = json.loads(r.call(LEGACY, "Snapshot"))
    r.save("historical-finished", state)
    assert state["reportUnchanged"]
    assert result["gold"] == 19000 and not result["claimed"]
    assert result["wins"] == raw_input["wins"]
    assert bool(result["passed"]) == raw_input["won"]
    report = json.loads(r.probe("Report"))["battle"]
    r.save("persisted-historical-report", report)
    assert report["formation"] == state["normalizedInput"]["formation"]
    if args.aba:
        assert r.independent("KeepFirst") == raw_input["attemptId"]
    r.save("restored-current-config", json.loads(r.call(LEGACY, "Restore")))
    r.click("ContinueClick", retry=True)
    r.town(baseline)
    assert r.observe("returned")["gold"] == 19000
    if raw_input["won"]:
        r.click("TaskClick", retry=True)
        time.sleep(.4)
        assert r.observe("manual-claim")["gold"] == 19400
    r.probe("RepeatClaim")
    assert r.observe("repeat-claim")["gold"] == (19400 if raw_input["won"] else 19000)
    if args.aba:
        r.select()
        next_entered = r.depart()
        r.save("B-entered", next_entered)
        r.click("ContinueClick", retry=True)
        deadline = time.monotonic() + 140
        while time.monotonic() < deadline:
            next_result = r.observe()
            if next_result["attempt"] and next_result["attempt"] != raw_input["attemptId"]:
                break
            time.sleep(.25)
        else:
            raise RuntimeError("Second actual committed match B did not finish")
        r.save("B-result", next_result)
        r.save("B-report", json.loads(r.probe("Report"))["battle"])
        assert len(next_result["receipts"]) == 2
        late = json.loads(r.independent("LateFirst"))
        r.save("A-after-B-late", late)
        assert not late["accepted"]
        assert json.loads(late["observed"])["attempt"] == next_result["attempt"]
        r.click("ContinueClick", retry=True)
        r.town(baseline)
        r.save("ABA-persisted", json.loads(r.call("IndependentLegacyLoad19", "Persisted")))
    console = r.cli("console", "--type", "error", "--count", "12")
    r.save("console", console)
    assert console["totalCount"] == 0
    r.save("result-status", {"passed": True, "scope": "explicit synthetic two-effect FightLane sample" if args.synthetic_multi_target
                             else "actual historical FightLane playback", "stage": stage, "fixture": args.fixture})
except BaseException:
    (HERE / "FAILURE.txt").write_text(traceback.format_exc(), encoding="utf8")
    raise
finally:
    try:
        if loaded:
            r.save("finally-config-restored", json.loads(r.call(LEGACY, "Restore")))
        if observing:
            for name in ("IndependentRoomFlow19", "IndependentSpeedAudit19", "IndependentBossHud19"):
                end = json.loads(r.call(name, "End", str(HERE)))
                r.save(name + "-end", end)
                assert end["errors"] == 0
            r.save("hit-end", json.loads(r.call("IndependentHitAudit19", "End", str(HERE / "independent-hit-frames.json"))))
        if capture:
            r.end_capture()
            assert r.call("MiniwowBattleVisualCapture", "Ready").lower() == "true"
            shutil.copyfile(capture / "frames.tsv", HERE / "timestamps.tsv")
            with zipfile.ZipFile(HERE / "original-frames.zip", "w", zipfile.ZIP_STORED) as archive:
                for path in sorted(capture.iterdir()):
                    archive.write(path, path.name)
    finally:
        if checkpoint:
            r.restore(checkpoint)
        elif started:
            r.cli("run", "stop")
        r.save("final-stop-status", safe.wait_stopped(r))
        guard("native-after")
        frozen("frozen-after")
print("Independent protected old-report replay passed:", stage)
