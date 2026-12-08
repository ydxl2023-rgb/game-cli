"""Serialize an observed historical natural task checkpoint without economic edits.

This is a reconstructed checkpoint from retained actual entity evidence, not a
byte-preserved PlayerPrefs archive or a newly executed fresh-player claim.
"""
import argparse
import hashlib
import json
from pathlib import Path


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--source", type=Path, required=True)
    parser.add_argument("--output", type=Path, required=True)
    args = parser.parse_args()
    source_bytes = args.source.read_bytes()
    source = json.loads(source_bytes.decode("utf-8-sig"))
    assert source["chapter"] == 1 and source["tracked"] in [60107, 60110]
    assert source["phase"] == "AwaitRecruit" and source["water"] == 0
    assert source["save"]["heroId"] == 125 and source["save"]["recruitmentAcknowledged"]
    assert 60114 in source["save"]["receipts"]
    statuses = {"Active": 0, "Completed": 1, "Claimed": 2, "Claiming": 3}
    tasks = {"chapterId": source["chapter"], "tasks": [{"id": row["id"],
        "progress": row["progress"], "status": statuses[row["status"]]} for row in source["tasks"]]}
    preferences = {"home.homeentity.village": json.dumps(source["save"], ensure_ascii=False, separators=(",", ":")),
        "task.taskcollectionentity.chapterid": json.dumps(tasks, ensure_ascii=False, separators=(",", ":")),
        "home.homeentity.opening": 15}
    args.output.parent.mkdir(parents=True, exist_ok=True)
    assert not args.output.exists(), "Never overwrite an existing recorded checkpoint."
    args.output.write_text(json.dumps(preferences, ensure_ascii=False, indent=2), encoding="utf-8")
    reconstructed = json.loads(preferences["home.homeentity.village"])
    assert reconstructed == source["save"]
    provenance = {"source": str(args.source.resolve()), "sourceSha256": hashlib.sha256(source_bytes).hexdigest(),
        "sourceKind": "retained entity observation from independent natural fresh-player route",
        "output": str(args.output.resolve()), "sha256": hashlib.sha256(args.output.read_bytes()).hexdigest(),
        "tracked": source["tracked"], "economicAndProgressEdits": [],
        "conversion": "Serialize exact observed village and task receipts; TaskStatus enum strings to native 0..3; observed AwaitRecruit native enum15.",
        "limits": "Reconstructed actual snapshot, not byte-original PlayerPrefs. No claim of replaying the preceding18 tasks this run."}
    args.output.with_name(args.output.stem + "-origin.json").write_text(json.dumps(provenance,
        ensure_ascii=False, indent=2), encoding="utf-8")
    print(json.dumps(provenance, ensure_ascii=False))


if __name__ == "__main__":
    main()
