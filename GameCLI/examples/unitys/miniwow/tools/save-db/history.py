"""Run StoreChecks.compare twice on each verified local Continuous source. No editor access."""
from pathlib import Path
import json
import os
import subprocess
import sys
from save_db import VILLAGE, TASK, OPENING, stage, digest, describe

ROOT = Path(__file__).resolve().parents[2]
CONTINUOUS = ROOT / "client/Library/GameCLI/Continuous"
WORK = ROOT / "client/Library/MW-DB-20261222"
TARGETS = (1, 10, 27, 40, 112, 113)


def records():
    for journal in CONTINUOUS.glob("*/*/transactions.jsonl"):
        previous = None
        for line in journal.read_bytes().splitlines():
            row = json.loads(line)
            path = Path(row["path"]).resolve()
            if path.parent != journal.parent / "checkpoints":
                continue
            if previous and row["parent"] != previous:
                break
            previous = row["sha256"]
            yield dict(journal=str(journal.relative_to(ROOT)), label=row["label"], sha256=previous,
                       parent=row["parent"], chapter=row["chapter"], time=row["unix"], source=str(path.relative_to(ROOT)))


def read(record):
    path = ROOT / record["source"]
    if digest(path) != record["sha256"]:
        raise ValueError("Checkpoint digest mismatch")
    raw = json.loads(path.read_bytes())
    if json.loads(raw[TASK])["chapterId"] != record["chapter"] or type(raw[OPENING]) is not int:
        raise ValueError("Inconsistent input")
    return json.loads(raw[VILLAGE])


def select(rows, states):
    if not states:
        for chapter in TARGETS:
            yield "chapter-" + str(chapter), next(row for row in rows if row["chapter"] == chapter)
        return
    pending = {"healing", "dispatch", "paid-call", "paid-horn", "accepted-event"}
    seen = set()
    for row in rows:
        if row["sha256"] in seen:
            continue
        seen.add(row["sha256"])
        village = read(row)
        recruits = village["recruit"]
        explore = village["explore"]
        tests = {
            "healing": any(x["phase"] == 3 and x["paidGold"] > 0 for x in village["hospital"]["visits"].values()),
            "dispatch": any(x["phase"] == 3 and x["dispatchId"] for x in explore["dispatches"].values()),
            "paid-call": recruits["pendingCall"] and recruits["pendingCallReceipt"] in recruits["callReceipts"],
            "paid-horn": recruits["pendingHorn"],
            "accepted-event": any(x["status"] == 1 and x.get("attemptId") for x in explore["randomEvents"].values()),
        }
        for name in sorted(pending):
            if tests[name]:
                pending.remove(name)
                yield name, row
        if not pending:
            break
    print("Missing states", sorted(pending), "unique records inspected", len(seen), flush=True)


def run():
    exe, label = Path(sys.argv[1]).resolve(strict=True), sys.argv[2]
    if not label.isalnum():
        raise ValueError(label)
    editor = Path(os.environ.get("UNITY_EDITOR_DATA", "D:/Program Files/Unity 2022.3.61f1/Editor/Data"))
    runtime = editor / "MonoBleedingEdge"
    assembly = WORK / "after"
    package = next((ROOT / "client/Library/PackageCache").glob("com.unity.nuget.newtonsoft-json@*/Runtime"))
    env = os.environ.copy()
    env["MONO_PATH"] = os.pathsep.join(map(str, (assembly, package, editor/"Managed/UnityEngine", editor/"Managed")))
    env["PATH"] = str(assembly) + os.pathsep + env["PATH"]
    output = ROOT / "outputs/save-db-20261222" / label
    output.mkdir(parents=True)
    rows = sorted(records(), key=lambda row: row["time"], reverse=True)
    print("journal rows", len(rows), flush=True)
    failed = False
    for name, row in select(rows, "--states" in sys.argv):
        source = ROOT / row["source"]
        read(row)
        sandbox = WORK / label / name
        stage(source, sandbox, row["sha256"])
        env["MINIWOW_SAVE_DIR"] = str(sandbox)
        item = dict(row, case=name, executable=digest(exe), assembly=digest(assembly/"Assembly-CSharp.dll"), runs=[])
        for attempt in ("import", "restart"):
            call = subprocess.run([sys.executable, "-B", str(Path(__file__).with_name("mono64.py")),
                                   runtime, exe, "compare"], env=env, stdout=subprocess.PIPE,
                                  stderr=subprocess.STDOUT, timeout=45)
            log = output / f"{name}-{attempt}.log"
            log.write_bytes(call.stdout)
            item["runs"].append(dict(name=attempt, code=call.returncode, sha256=digest(log)))
            if call.returncode:
                break
        if (sandbox / "miniwow.db").exists():
            item["database"] = describe(sandbox / "miniwow.db")
        item["sourceUnchanged"] = digest(source) == row["sha256"]
        if not item["sourceUnchanged"] or "database" not in item or any(test["code"] for test in item["runs"]):
            failed = True
        print(name, row["chapter"], [test["code"] for test in item["runs"]], flush=True)
        with (output / "manifest.jsonl").open("a", encoding="utf-8") as stream:
            print(json.dumps(item), file=stream)
    if failed:
        raise SystemExit("Strict comparison failed, inspect manifest and logs")


if __name__ == "__main__":
    run()
