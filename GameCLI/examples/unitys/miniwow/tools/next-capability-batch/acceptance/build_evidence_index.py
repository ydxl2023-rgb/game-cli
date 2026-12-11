"""Index independent raw evidence without opening Unity or modifying a candidate or player data."""
import argparse
import datetime
import hashlib
import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument("--final", action="store_true")
args = parser.parse_args()
runs = ROOT / "client/Library/GameCLI/MultiPartyBattle/acceptance"
index = {"updatedUtc": datetime.datetime.now(datetime.timezone.utc).isoformat(), "draft": not args.final,
    "candidate": "next-capability-candidate-05", "naturalChapterPassed": False, "MW061Passed": False,
    "MW028Passed": False, "MW029Passed": False, "MW031Passed": False,
    "limits": "Independent scoped passes remain distinct from complete natural chapters. Original failures, partial valid slices and test-tool failures are retained by filename, never collapsed into an aggregate all-pass count.",
    "runs": [], "media": []}
tool_failures = {"20261206-102310-party-activation-ui", "20261206-102541-party-activation-ui",
    "20261206-124003-party-fixed-boundaries", "20261206-124209-party-fixed-boundaries",
    "20261206-124523-party-fixed-boundaries", "20261206-125838-party-reward-lifecycle",
    "20261206-130241-party-reward-lifecycle"}
for directory in sorted(runs.glob("20261206-*-party-*")):
    if directory.name < "20261206-091900":
        continue
    row = {"run": directory.name, "path": str(directory), "files": [], "results": {},
        "failureClassification": "test-tool-failure-with-any-valid-scoped-slices-separated" if directory.name in tool_failures else "see-original-evidence"}
    for path in sorted(directory.glob("*.json")):
        if path.name.endswith("-image.json") or path.stat().st_size > 4000000:
            continue
        raw = path.read_bytes()
        row["files"].append({"name": path.name, "bytes": len(raw), "sha256": hashlib.sha256(raw).hexdigest()})
        if path.name.endswith("-scoped-result.json") or path.name in ["restoration-summary.json", "candidate-after.json", "failure.json", "natural-prefix-result.json", "console-after-stop.json"]:
            row["results"][path.name] = json.loads(raw)
    for name in ["unity.jsonl", "party-observations.jsonl"]:
        path = directory / name
        if path.exists():
            row["files"].append({"name": name, "bytes": path.stat().st_size,
                "sha256": hashlib.sha256(path.read_bytes()).hexdigest()})
    index["runs"].append(row)
media = ROOT / "client/Library/GameCLI/NextCapabilityBatch/acceptance"
for path in sorted(media.glob("media-*/**/scan.json")):
    value = json.loads(path.read_text(encoding="utf-8-sig"))
    entry = {"scan": str(path), "scanSha256": hashlib.sha256(path.read_bytes()).hexdigest(),
        "video": value["video"], "atlases": value.get("timeline_atlases"), "inspection": []}
    for inspected in path.parent.glob("inspect*.json"):
        entry["inspection"].append({"path": str(inspected), "sha256": hashlib.sha256(inspected.read_bytes()).hexdigest()})
    index["media"].append(entry)
target = Path(__file__).with_name("RUN-INDEX.json")
target.write_text(json.dumps(index, ensure_ascii=False, indent=2), encoding="utf-8")
print(json.dumps({"path": str(target), "runs": len(index["runs"]), "media": len(index["media"]), "draft": index["draft"]}))
