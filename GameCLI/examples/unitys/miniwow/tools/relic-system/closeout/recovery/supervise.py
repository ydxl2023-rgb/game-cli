"""Terminate only the newly launched, isolated Mono child waiting after settlement."""
import hashlib
import json
import os
from pathlib import Path
import subprocess
import sys
import time

runtime, root, assembly, source = map(Path, sys.argv[1:])
tools = Path(__file__).resolve().parents[3]
client = tools.parent / "client"


def read(name):
    return json.loads((root / (name + ".json")).read_bytes())


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def require(valid, message):
    if not valid:
        raise RuntimeError(message)


require(root.parent == client / "Library/GameCLI/RelicSystem" and root.name.startswith("recovery-")
        and Path(os.environ["MINIWOW_SAVE_DIR"]) == root / "checkpoint"
        and not (root / "checkpoint/miniwow.db").exists(), "expected a fresh target")
require(digest(source) == read("provenance")["source_sha256"], "unexpected source")
dll = assembly / "Assembly-CSharp.dll"
report = {"assembly": str(dll), "assembly_sha256": digest(dll), "source": str(source),
          "source_sha256": digest(source), "processes": []}
for phase in ("draw", "resume", "verify"):
    cmd = [sys.executable, "-B", tools / "save-db/mono64.py", runtime, root / "recovery.exe",
           client / "Assets/Data/Jsons/Excels", root, phase]
    log = root / (phase + ".log")
    with log.open("xb") as stream, subprocess.Popen(cmd, stdout=stream, stderr=subprocess.STDOUT, cwd=root) as child:
        killed = False
        if phase == "draw":
            deadline = time.monotonic() + 45
            while child.poll() is None and time.monotonic() < deadline:
                if b"READY_TO_INTERRUPT" in log.read_bytes().splitlines():
                    child.kill()
                    killed = True
                    break
                time.sleep(.02)
        code = child.wait(timeout=65)
    print(log.read_text(errors="replace"))
    closed = (root / (phase + ".closed")).exists()
    report["processes"].append(dict(phase=phase, pid=child.pid, exit_code=code,
                                    terminated_by_supervisor=killed, normal_close=closed))
    (root / "processes.json").write_text(json.dumps(report, indent=2))
    if phase == "draw":
        require(killed and code != 0 and not closed, "forced exit missing")
    else:
        require(code == 0 and closed, phase + " failed")

before, committed = read("before"), read("committed")
draw = committed["relicDraw"]
batch = draw["pending"]
require(before["relicDraw"] is None and draw["revision"] == 1 and draw["totalDraws"] == 10
        and batch["cost"] == len(batch["results"]) == 10 and batch["poolId"] == 1, "bad settlement")
expected = before["items"].copy()
expected["190004"] -= 10
acquired = set()
for grant in batch["results"]:
    if grant.get("relicId"):
        key = str(grant["relicId"])
        require(key not in acquired and grant["amount"] == 1, "duplicate whole")
        acquired.add(key)
    else:
        key = str(grant["itemId"])
        expected[key] = expected.get(key, 0) + grant["amount"]
require(expected == committed["items"] and acquired == set(draw["owned"]), "award mismatch")
require(read("restored") == read("blocked") == committed, "different state on resume")
ack = read("acknowledged")
require(ack["relicDraw"].get("pending") is None and ack == read("final"), "receipt replayed")
require(ack == dict(committed, relicDraw=dict(draw, pending=None)), "unexpected state change on ack")
require(digest(source) == report["source_sha256"] and digest(dll) == report["assembly_sha256"], "input changed")
report.update(result="PASS", tickets=[before["items"]["190004"], committed["items"]["190004"],
              ack["items"]["190004"]], paid=10, results=len(batch["results"]), acquired=len(acquired),
              inventory_keys=len(expected), snapshots={name:digest(root / (name + ".json"))
              for name in ("before", "committed", "restored", "blocked", "acknowledged", "final")})
(root / "result.json").write_text(json.dumps(report, indent=2))
print(json.dumps(report, indent=2))
