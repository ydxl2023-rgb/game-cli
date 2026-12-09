"""Read-only typed checkpoint capture alongside the sole natural route; never clicks or changes state."""
import argparse
import datetime
import hashlib
import json
from pathlib import Path
import subprocess
import time

ROOT = Path(__file__).resolve().parents[3]
parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument("--run", type=Path, required=True)
parser.add_argument("--output", type=Path, required=True)
parser.add_argument("--execute-read-only", action="store_true")
args = parser.parse_args()
contract = json.loads((args.run / "execution-contract.json").read_text(encoding="utf-8"))
if not args.execute_read_only:
    print(json.dumps({"offlineOnly": True, "unityOperated": False}))
    raise SystemExit(0)
assert args.output.resolve().is_relative_to((ROOT / "client/Library").resolve())
args.output.mkdir(parents=True, exist_ok=False)
seen = set()
targets = [60432, 60330, 60431, 60434, 60435, 60437, 60540, 60543, 60651, 60644, 60753, 60754, 60755, 60756]
while not any((args.run / name).exists() for name in ["natural-result.json", "failure.json"]):
    files = [path for path in args.run.glob("*.json") if path not in seen and any(
        (str(task) + "-before-hand-claim") in path.name or (str(task) + "-actual-hand-claim") in path.name
        for task in targets)]
    for path in files:
        seen.add(path)
        process = subprocess.run([str(ROOT / "client/Library/UnityCLI/UnityCLI.exe"), "--project", str(ROOT / "client"),
            "--format", "json", "call", "--invoke-type", "MiniwowChapterProbe", "--invoke-member", "CapturePreferences",
            "--args-json", "[]"], capture_output=True, encoding="utf-8", timeout=60)
        entry = {"utc": datetime.datetime.now(datetime.timezone.utc).isoformat(), "trigger": str(path),
            "triggerSha256": hashlib.sha256(path.read_bytes()).hexdigest(), "stdout": process.stdout,
            "stderr": process.stderr, "exit": process.returncode, "readOnly": True}
        try:
            response = json.loads(process.stdout)
            assert response.get("ok")
            raw = response["data"]["returnSummary"].encode("utf-8")
            checkpoint = args.output / path.name
            checkpoint.write_bytes(raw)
            typed = json.loads(raw)
            tasks = json.loads(typed.get("task.taskcollectionentity.chapterid", "{}"))
            task = next(task for task in targets if str(task) in path.name)
            status = next((row["status"] for row in tasks.get("tasks", []) if row["id"] == task), None)
            entry.update({"checkpoint": str(checkpoint), "sha256": hashlib.sha256(raw).hexdigest(),
                "taskId": task, "actualTaskReceiptStatus": status, "actualChapter": tasks.get("chapterId"),
                "naturalSourceRun": str(args.run.resolve()), "candidate": contract["manifestSha256"],
                "modifiedGameplayFields": []})
        except BaseException as error:
            entry["captureError"] = repr(error)
        with (args.output / "captures.jsonl").open("a", encoding="utf-8") as stream:
            stream.write(json.dumps(entry, ensure_ascii=False) + "\n")
    time.sleep(.2)
print(json.dumps({"readOnly": True, "captures": len(seen), "sourceRun": str(args.run)}))
