"""Load identical old-save bytes in two independently protected Play rounds after authorized handoff."""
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
parser.add_argument("--manifest-sha", required=True)
args = parser.parse_args()
BASE = Path(__file__).resolve().parent
sys.argv = [__file__, "legacy-load"]
spec = importlib.util.spec_from_file_location("protected", BASE.parent / "independent-final2/run.py")
r = importlib.util.module_from_spec(spec)
spec.loader.exec_module(r)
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
    result = subprocess.run([sys.executable, str(r.ROOT / "tools/first-battle/fidelity/exact/native_prefs_guard.py"), "verify",
        str(r.CLIENT / "Library/MW024Guard/native-d4b-final4-20261201.json"),
        str(r.ROOT / "tools/first-battle/fidelity/exact/guard/native-d4b-final4-20261201.json"),
        "--expected-sha", "53322bb25d81684f2500ad55692834724f3941ca84f58793d1dc601923cc0635"], capture_output=True, encoding="utf8")
    r.save(label, {"exit": result.returncode, "stdout": result.stdout, "stderr": result.stderr})
    assert result.returncode == 0

archive = None
initial = None
for index in (1, 2):
    stage = "legacy-load-" + str(index)
    HERE = BASE / stage
    assert not HERE.exists(), "Preserve prior attempts and choose new explicit attempt paths."
    HERE.mkdir()
    r.HERE = HERE
    r.stage = stage
    checkpoint = capture = None
    started = False
    guard("native-before")
    frozen("frozen-before")
    assert safe.quiescent(r)
    try:
        started = True
        r.start_play()
        r.call("MiniwowHomeProbe", "SetResolution", 1080, 2400)
        checkpoint = json.loads(r.probe("Backup"))
        r.save("backup", checkpoint)
        r.call("System.Reflection.Assembly", "LoadFrom", str(BASE / "IndependentLegacyLoad19.dll"))
        if index == 1:
            installed = json.loads(r.call("IndependentLegacyLoad19", "Install", str(BASE / "fixtures/legacy-actions.json")))
            initial = installed
            archive = HERE / (stage + "-installed.json")
        else:
            installed = json.loads(r.call("IndependentLegacyLoad19", "InstallRaw", str(archive)))
            assert installed == initial, "Second protected round must load identical old archive bytes."
        r.save("installed", installed)
        assert "fightReceipts" not in installed["village"]
        assert "dispatches" not in installed["village"]["explore"]
        original_report = installed["village"]["lastFight"]
        assert len(original_report["actions"]) == 51 and not original_report.get("formation")
        constructor = json.loads(r.call("IndependentLegacyLoad19", "ConstructorReadOnly"))
        r.save("constructor-read-only", constructor)
        assert all(constructor.values()), constructor
        capture = r.CLIENT / r.call("MiniwowBattleVisualCapture", "Begin")
        r.recording_ended = False
        (HERE / "capture-source.txt").write_text(str(capture), encoding="utf8")
        r.call("MiniwowTaskProbe", "EnterGame")
        time.sleep(2)
        loaded = r.observe("legacy-loaded")
        full = json.loads(r.call("IndependentLegacyLoad19", "Current"))
        r.save("legacy-loaded-full", full)
        assert loaded["attempt"] == original_report["attemptId"] and loaded["gold"] == 19400
        assert loaded["claimed"] and 101001 in loaded["passed"] and loaded["actions"] == 51
        assert full["task"]["status"] == "Claimed" and full["task"]["progress"] == 1
        loaded_actions = full["saved"]["lastFight"]["actions"]
        assert len(loaded_actions) == len(original_report["actions"])
        for before_action, after_action in zip(original_report["actions"], loaded_actions):
            assert all(after_action[key] == value for key, value in before_action.items())
        r.probe("RepeatClaim")
        time.sleep(.15)
        after = r.observe("legacy-repeat-claim")
        assert after["gold"] == 19400 and after["attempt"] == original_report["attemptId"]
        r.save("legacy-repeat-full", json.loads(r.call("IndependentLegacyLoad19", "Current")))
        image_key = stage + "-town-" + str(time.monotonic_ns())
        r.independent("Capture", image_key)
        image = r.CLIENT / "Library/MW024" / (image_key + ".png")
        deadline = time.monotonic() + 8
        while (not image.exists() or image.stat().st_size == 0) and time.monotonic() < deadline:
            time.sleep(.05)
        assert image.exists() and image.stat().st_size
        shutil.copyfile(image, HERE / image.name)
        console = r.cli("console", "--type", "error", "--count", "12")
        r.save("console", console)
        assert console["totalCount"] == 0
        r.save("result-status", {"passed": True, "scope": "old flat-actions archive load and duplicate claimed receipt",
                                 "protectedRound": index, "identicalInstalledArchive": True,
                                 "notOriginalPlayerArchive": True})
    except BaseException:
        (HERE / "FAILURE.txt").write_text(traceback.format_exc(), encoding="utf8")
        raise
    finally:
        try:
            if capture:
                r.end_capture()
                assert r.call("MiniwowBattleVisualCapture", "Ready").lower() == "true"
                shutil.copyfile(capture / "frames.tsv", HERE / "timestamps.tsv")
                with zipfile.ZipFile(HERE / "original-frames.zip", "w", zipfile.ZIP_STORED) as output:
                    for path in sorted(capture.iterdir()):
                        output.write(path, path.name)
        finally:
            if checkpoint:
                r.restore(checkpoint)
            elif started:
                r.cli("run", "stop")
            r.save("final-stop-status", safe.wait_stopped(r))
            guard("native-after")
            frozen("frozen-after")
print("Independent identical old archive loaded in two protected Play rounds; claimed19400 unchanged.")
