"""Independently close each real native phase, reenter through controls, then replay retired events."""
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
import protected19_helpers as safe

BASE = Path(__file__).resolve().parent
stage = "five-boundaries"
HERE = BASE / stage
HERE.mkdir(exist_ok=True)
sys.argv = [__file__, stage]
spec = importlib.util.spec_from_file_location("protected", BASE.parent / "independent-final2/run.py")
r = importlib.util.module_from_spec(spec)
spec.loader.exec_module(r)
r.HERE = HERE
original_cli = r.cli


def cli_with_token_refresh(*args):
    for attempt in range(2):
        try:
            return original_cli(*args)
        except RuntimeError as error:
            if attempt or "unauthorized" not in str(error) or "Missing or invalid token" not in str(error):
                raise
            time.sleep(.3)
    raise RuntimeError("Unexpected token-refresh loop exit")


r.cli = cli_with_token_refresh


def guard(label):
    command = [sys.executable, str(r.ROOT / "tools/first-battle/fidelity/exact/native_prefs_guard.py"),
               "verify", str(r.CLIENT / "Library/MW024Guard/native-d4b-final4-20261201.json"),
               str(r.ROOT / "tools/first-battle/fidelity/exact/guard/native-d4b-final4-20261201.json"),
               "--expected-sha", "53322bb25d81684f2500ad55692834724f3941ca84f58793d1dc601923cc0635"]
    run = subprocess.run(command, capture_output=True, encoding="utf8")
    r.save(label, {"exit": run.returncode, "stdout": run.stdout, "stderr": run.stderr})
    assert run.returncode == 0


capture = None
checkpoint = None
observing = False
safe.verify_frozen(r, "frozen-before")
guard("native-before")
assert safe.quiescent(r)
try:
    r.start_play()
    r.call("MiniwowHomeProbe", "SetResolution", 1080, 2400)
    checkpoint = json.loads(r.probe("Backup"))
    r.save("backup", checkpoint)
    for name in ("IndependentRoomFlow19", "IndependentHitAudit19", "IndependentEffectOwner19"):
        r.call("System.Reflection.Assembly", "LoadFrom", str(BASE / (name + ".dll")))
    capture = r.CLIENT / r.call("MiniwowBattleVisualCapture", "Begin")
    (HERE / "source.txt").write_text(str(capture), encoding="utf8")
    r.call("IndependentRoomFlow19", "Begin", "independent-room17-boundaries")
    r.call("IndependentHitAudit19", "Begin")
    observing = True
    r.probe("Prepare", True)
    r.call("MiniwowTaskProbe", "EnterGame")
    time.sleep(3)
    baseline = r.observe("town-baseline")
    retired_ids = set()
    for phase in ("clear", "jump", "exit", "hidden", "birth"):
        r.select()
        entered = r.depart()
        r.save(phase + "-entered-uncommitted", entered)
        r.call("IndependentRoomFlow19", "ArmClose", phase)
        r.click("ContinueClick", retry=True)
        deadline = time.monotonic() + 110
        while time.monotonic() < deadline:
            closed = json.loads(r.call("IndependentRoomFlow19", "Closed"))
            if closed["status"] == "closed":
                break
            time.sleep(.1)
        else:
            raise RuntimeError("Real phase was not observed/closed: " + phase)
        r.save(phase + "-synchronous-close", closed)
        native = closed["nativeClose"]
        assert closed["phase"] == phase
        assert any(tween["active"] for tween in native["before"]["oldTweens"])
        assert all(not tween["active"] for tween in native["after"]["oldTweens"])
        assert all(room["closed"] for room in native["after"]["oldRooms"])
        retired_ids.update(room["id"] for room in closed["before"]["rooms"])
        r.town(baseline)
        r.save(phase + "-retired-native", json.loads(r.call("MiniwowBattleRoomFlowProbe", "RetiredState")))
        r.select()
        fresh = r.depart()
        assert fresh["active"] != entered["active"]
        r.save(phase + "-late-notifications-twice", json.loads(r.call("MiniwowBattleRoomFlowProbe", "LateNotifications")))
        time.sleep(1.5)
        state = json.loads(r.call("IndependentRoomFlow19", "Snapshot"))
        now = r.observe(phase + "-fresh-after-retired-callbacks")
        r.save(phase + "-fresh-native-state", state)
        assert len(state["rooms"]) == 3 and not retired_ids.intersection(room["id"] for room in state["rooms"])
        assert now["active"] == fresh["active"] and now["current"] and now["rooms"] == 3
        assert now["gold"] == 19000 and not now["attempt"] and not now["receipts"] and not now["passed"]
        assert not now["claimed"]
        owners = json.loads(r.call("IndependentEffectOwner19", "Snapshot"))
        current_ids = {room["id"] for room in state["rooms"]}
        r.save(phase + "-fresh-effect-owners", owners)
        assert all(effect["ownerLaneId"] in current_ids and effect["ownerLaneId"] not in retired_ids for effect in owners)
        r.independent("Close")
        r.town(baseline)
        print(json.dumps({"phase": phase, "sameFrameKill": True, "freshAttemptRetained": True}), flush=True)
    r.save("final-town", r.observe())
    errors = r.cli("console", "--type", "error", "--count", "12")
    r.save("console", errors)
    assert errors["totalCount"] == 0, errors
    r.save("result-status", {"passed": True, "phases": 5})
except BaseException:
    (HERE / "FAILURE.txt").write_text(traceback.format_exc(), encoding="utf8")
    raise
finally:
    try:
        if observing:
            ended = json.loads(r.call("IndependentRoomFlow19", "End", str(HERE)))
            r.save("observer-end", ended)
            r.save("hit-observer-end", json.loads(r.call("IndependentHitAudit19", "End", str(HERE / "independent-hit-frames.json"))))
            assert ended["errors"] == 0, ended
        if capture:
            r.end_capture()
            shutil.copyfile(capture / "frames.tsv", HERE / "timestamps.tsv")
            with zipfile.ZipFile(HERE / "original-frames.zip", "w", zipfile.ZIP_STORED) as archive:
                for path in sorted(capture.iterdir()):
                    archive.write(path, path.name)
    finally:
        if checkpoint:
            r.restore(checkpoint)
        else:
            r.cli("run", "stop")
        assert safe.quiescent(r)
        safe.wait_stopped(r)
        guard("native-after")
        safe.verify_frozen(r, "frozen-after")
if capture:
    stamps = (HERE / "timestamps.tsv").read_text(encoding="utf8").splitlines()
    (HERE / "summary.json").write_text(json.dumps({"rawFrames": len(stamps),
        "duration": float(stamps[-1].split("\t")[0]),
        "rawZipSha256": hashlib.sha256((HERE / "original-frames.zip").read_bytes()).hexdigest()}, indent=2), encoding="utf8")
print("Independent exact final19 five phase ownership passed", flush=True)
