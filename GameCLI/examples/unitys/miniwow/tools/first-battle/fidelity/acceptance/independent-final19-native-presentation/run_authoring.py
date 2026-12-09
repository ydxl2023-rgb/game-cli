"""Exercise official native authoring entrypoints, preserving raw results and frozen hash checks."""
from pathlib import Path
import hashlib
import json
import shutil
import subprocess
import sys
import time
import zipfile

BASE = Path(__file__).resolve().parent
ROOT = BASE.parents[4]
CLIENT = ROOT / "client"
CLI = CLIENT / "Library/UnityCLI/UnityCLI.exe"
manifest = ROOT / "tools/first-battle/fidelity/exact/CANDIDATE-native-final19.json"
expected = "21a86c46ee8bac0946c2845c84342f8364b1ffdb19104f2710f8fdeb02daa386"
assert hashlib.sha256(manifest.read_bytes()).hexdigest() == expected
candidate = json.loads(manifest.read_text(encoding="utf8"))
request = CLIENT / "Library/MW024/rebuild.request"
result = CLIENT / "Library/MW024/rebuild.result"
assert not request.exists(), "A different authoring operation is still pending."


def state():
    command = [str(CLI), "--project", str(CLIENT), "--format", "json", "run", "status"]
    run = subprocess.run(command, capture_output=True, encoding="utf8")
    value = json.loads(run.stdout)
    assert run.returncode == 0 and value["ok"] and not value["data"]["isPlaying"]
    return {"command": command, "exit": run.returncode, "stdout": run.stdout, "stderr": run.stderr}


def guard(name):
    command = [sys.executable, str(ROOT / "tools/first-battle/fidelity/exact/native_prefs_guard.py"),
               "verify", str(CLIENT / "Library/MW024Guard/native-d4b-final4-20261201.json"),
               str(ROOT / "tools/first-battle/fidelity/exact/guard/native-d4b-final4-20261201.json"),
               "--expected-sha", "53322bb25d81684f2500ad55692834724f3941ca84f58793d1dc601923cc0635"]
    run = subprocess.run(command, capture_output=True, encoding="utf8")
    (BASE / (name + ".json")).write_text(json.dumps({"command": command, "exit": run.returncode,
        "stdout": run.stdout, "stderr": run.stderr}, indent=2), encoding="utf8")
    assert run.returncode == 0


def changed():
    return [row["path"] for row in candidate["files"] if not (ROOT / row["path"]).is_file()
            or hashlib.sha256((ROOT / row["path"]).read_bytes()).hexdigest() != row["sha256"]]


guard("author-native-before")
jobs = []
for number, operation in enumerate(("presentation-plan", "presentation-native", "presentation-native", "hud-plan", "hud", "hud", "full-plan", "full", "full"), 1):
    before = state()
    assert not changed(), "Candidate changed before authoring."
    if result.exists():
        shutil.move(str(result), str(BASE / ("author-prior-result-" + str(number) + ".txt")))
    started = time.time()
    request.write_text(operation, encoding="utf8")
    deadline = time.monotonic() + 120
    while time.monotonic() < deadline:
        if not request.exists() and result.exists():
            break
        time.sleep(.1)
    else:
        raise RuntimeError("Native authoring did not return: " + operation)
    raw = result.read_text(encoding="utf8")
    (BASE / ("author-" + str(number) + "-" + operation + ".txt")).write_text(raw, encoding="utf8")
    if operation.startswith("presentation-"):
        assert json.loads(raw)["dryRun"] == operation.endswith("-plan")
    elif operation.endswith("-plan"):
        assert json.loads(raw)["operation"] == operation
    else:
        assert raw.strip() == "ok", raw
    changes = changed()
    job = {"operation": operation, "number": number, "started": started, "ended": time.time(),
           "before": before, "after": state(), "changedFrozenFiles": changes}
    jobs.append(job)
    (BASE / "independent-authoring-comparison.json").write_text(json.dumps({
        "manifestSha256": expected, "files": len(candidate["files"]),
        "passed": all(not job["changedFrozenFiles"] for job in jobs), "jobs": jobs}, indent=2), encoding="utf8")
    print(json.dumps({"operation": operation, "changed": changes}), flush=True)
    assert not changes, changes
guard("author-native-after")
print("Independent official HUD/full generation and repeated frozen identity passed", flush=True)
