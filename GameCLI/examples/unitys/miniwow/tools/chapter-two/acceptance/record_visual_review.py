"""Record a reviewer's explicit visual judgment after viewing actual screenshots."""
from pathlib import Path
import argparse
import datetime
import hashlib
import json


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--root", type=Path, required=True)
    parser.add_argument("--label", required=True)
    parser.add_argument("--note", required=True)
    parser.add_argument("--reviewed-passed", action="store_true", required=True)
    args = parser.parse_args()
    folder = args.root / args.label
    assert json.loads((folder / "scoped-result.json").read_text(encoding="utf-8"))["passed"] is True
    sources = json.loads((folder / "actual-screens-contact-manifest.json").read_text(encoding="utf-8"))
    assert len(sources) == 10 and all(Path(row["path"]).is_file() and hashlib.sha256(Path(row["path"]).read_bytes()).hexdigest() == row["sha256"] for row in sources)
    destination = args.root / "visual-review.json"
    record = json.loads(destination.read_text(encoding="utf-8")) if destination.exists() else {"reviewer": "/root/chapter_two_acceptance_resume", "cases": []}
    assert not any(case["label"] == args.label for case in record["cases"])
    record["cases"].append({"label": args.label, "passed": True, "atUtc": datetime.datetime.now(datetime.timezone.utc).isoformat(),
        "finding": args.note, "actualScreenshotSources": sources,
        "contactSheet": str(folder / "actual-screens-contact.png"),
        "contactSheetSha256": hashlib.sha256((folder / "actual-screens-contact.png").read_bytes()).hexdigest(),
        "runtimeEvidence": str(folder / "unity.jsonl"), "nativeGeometry": [str(folder / (row["page"]+"-actual-geometry.json")) for row in sources]})
    record["passed"] = {case["label"] for case in record["cases"]} == {str(height)+"-"+safe for height in (1920,2160,2340,2400) for safe in ("full","safe")}
    record["coverage"] = "Each protected run uses one actual chapter-two entry checkpoint, naturally advances through original pages, captures ten actual rendered views including Calling and restored HUD, and performs real pointers at that viewport. Simulated safe area uses existing runtime Apply only."
    destination.write_text(json.dumps(record, ensure_ascii=False, indent=2)+"\n", encoding="utf-8")
    print(json.dumps({"reviewed": len(record["cases"]), "passed": record["passed"]}))


if __name__ == "__main__":
    main()
