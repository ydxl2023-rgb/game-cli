"""Protected real reload of the archive captured after actual A,B,late-A commits."""
from pathlib import Path
import importlib.util
import json
import shutil
import sys
import time
import traceback
import zipfile
import protected19_helpers as safe

BASE = Path(__file__).resolve().parent
stage = "aba-reload"
HERE = BASE / stage
assert not HERE.exists()
HERE.mkdir()
sys.argv = [__file__, stage]
spec = importlib.util.spec_from_file_location("protected", BASE.parent / "independent-final2/run.py")
r = importlib.util.module_from_spec(spec)
spec.loader.exec_module(r)
r.HERE = HERE
safe.install_token_refresh(r)

def guard(label):
    import subprocess
    result = subprocess.run([sys.executable, str(r.ROOT / "tools/first-battle/fidelity/exact/native_prefs_guard.py"), "verify",
        str(r.CLIENT / "Library/MW024Guard/native-d4b-final4-20261201.json"),
        str(r.ROOT / "tools/first-battle/fidelity/exact/guard/native-d4b-final4-20261201.json"),
        "--expected-sha", "53322bb25d81684f2500ad55692834724f3941ca84f58793d1dc601923cc0635"], capture_output=True, encoding="utf8")
    r.save(label, {"exit": result.returncode, "stdout": result.stdout, "stderr": result.stderr})
    assert result.returncode == 0

archive = BASE / "old-w-1x-aba/old-w-1x-aba-ABA-persisted.json"
old_report = BASE / "old-w-1x-aba/old-w-1x-aba-persisted-historical-report.json"
expected = json.loads(archive.read_text(encoding="utf8"))
expected_id = expected["village"]["lastFight"]["attemptId"]
checkpoint = capture = None
started = False
guard("native-before")
safe.verify_frozen(r, "frozen-before")
assert safe.quiescent(r)
try:
    started = True
    r.start_play()
    r.call("MiniwowHomeProbe", "SetResolution", 1080, 2400)
    checkpoint = json.loads(r.probe("Backup"))
    r.save("backup", checkpoint)
    r.call("System.Reflection.Assembly", "LoadFrom", str(BASE / "IndependentLegacyLoad19.dll"))
    installed = json.loads(r.call("IndependentLegacyLoad19", "InstallRaw", str(archive)))
    r.save("installed", installed)
    assert installed == expected
    capture = r.CLIENT / r.call("MiniwowBattleVisualCapture", "Begin")
    (HERE / "source.txt").write_text(str(capture), encoding="utf8")
    r.call("MiniwowTaskProbe", "EnterGame")
    time.sleep(3)
    loaded = r.observe("loaded-B")
    r.save("loaded-full", json.loads(r.call("IndependentLegacyLoad19", "Current")))
    assert loaded["attempt"] == expected_id and len(loaded["receipts"]) == 2
    assert loaded["gold"] == 19000 and loaded["passed"] == [101001] and not loaded["claimed"]
    late = json.loads(r.call("IndependentLegacyLoad19", "LateFromFile", str(old_report)))
    r.save("late-A-after-reload", late)
    assert not late["accepted"] and late["state"]["saved"]["lastFight"]["attemptId"] == expected_id
    assert r.observe("after-late-A")["gold"] == 19000
    r.click("TaskClick", retry=True)
    time.sleep(.3)
    assert r.observe("manual400-after-reload")["gold"] == 19400
    r.probe("RepeatClaim")
    assert r.observe("repeat-after-reload")["gold"] == 19400
    r.save("final-full", json.loads(r.call("IndependentLegacyLoad19", "Current")))
    console = r.cli("console", "--type", "error", "--count", "12")
    r.save("console", console)
    assert console["totalCount"] == 0
    r.save("result-status", {"passed": True, "B": expected_id, "scope": "protected actual reload of committed A/B archive; lateA/manual400/repeat"})
except BaseException:
    (HERE / "FAILURE.txt").write_text(traceback.format_exc(), encoding="utf8")
    raise
finally:
    try:
        if capture:
            r.end_capture()
            shutil.copyfile(capture / "frames.tsv", HERE / "timestamps.tsv")
            with zipfile.ZipFile(HERE / "original-frames.zip", "w", zipfile.ZIP_STORED) as output:
                for path in sorted(capture.iterdir()): output.write(path, path.name)
    finally:
        if checkpoint: r.restore(checkpoint)
        elif started: r.cli("run", "stop")
        r.save("stop-status", safe.wait_stopped(r))
        guard("native-after")
        safe.verify_frozen(r, "frozen-after")
print("Independent actual A/B archive reload, lateA rejection and manual400/repeat passed")
