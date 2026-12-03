"""Audit frozen bytes and exact prior-candidate differences without operating Unity."""
from pathlib import Path
import argparse
import datetime
import hashlib
import json


ROOT = Path(__file__).resolve().parents[3]


def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--manifest", type=Path, required=True)
    parser.add_argument("--manifest-sha", required=True)
    parser.add_argument("--previous", type=Path, action="append", default=[])
    parser.add_argument("--output", type=Path, required=True)
    args = parser.parse_args()
    assert sha(args.manifest) == args.manifest_sha
    current = json.loads(args.manifest.read_text(encoding="utf-8"))
    new = {row["path"]: row["sha256"] for row in current["files"]}
    drift = [path for path, expected in new.items() if not (ROOT / path).is_file() or sha(ROOT / path) != expected]
    differences = []
    for previous in args.previous:
        old = {row["path"]: row["sha256"] for row in json.loads(previous.read_text(encoding="utf-8"))["files"]}
        changed = sorted(path for path in old.keys() & new.keys() if old[path] != new[path])
        differences.append({"manifest": str(previous.resolve()), "sha256": sha(previous),
                            "changed": changed, "added": sorted(new.keys()-old.keys()), "removed": sorted(old.keys()-new.keys()),
                            "runtimeCSharpChanged": [path for path in changed if path.startswith("client/Assets/Scripts/") and path.endswith(".cs")],
                            "configurationChanged": [path for path in changed if path.startswith("config/") or path.startswith("client/Assets/Data/Config/")],
                            "frameworkChanged": [path for path in changed if path.startswith("client/LocalPackages/")]})
    value = {"atUtc": datetime.datetime.now(datetime.timezone.utc).isoformat(), "manifest": str(args.manifest.resolve()),
             "candidateSha256": args.manifest_sha, "files": len(new), "drift": drift,
             "differences": differences, "unityOperated": False, "productModified": False}
    args.output.parent.mkdir(parents=True, exist_ok=True)
    with args.output.open("x", encoding="utf-8") as destination:
        destination.write(json.dumps(value, ensure_ascii=False, indent=2)+"\n")
    assert not drift, drift
    print(json.dumps({"files": len(new), "drift": drift, "differences": differences}, ensure_ascii=False))


if __name__ == "__main__":
    main()
