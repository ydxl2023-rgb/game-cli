"""Declare only task-boundary prerequisites; retained actual battle pass/assembly data stays untouched."""
import argparse
import copy
import hashlib
import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument("--source", type=Path, required=True)
parser.add_argument("--source-sha", required=True)
parser.add_argument("--last-claim", type=int, choices=[60435, 60644], required=True)
parser.add_argument("--output", type=Path, required=True)
args = parser.parse_args()
assert hashlib.sha256(args.source.read_bytes()).hexdigest() == args.source_sha
assert args.output.resolve().is_relative_to((ROOT / "client/Library").resolve())
typed = json.loads(args.source.read_text(encoding="utf-8"))
village = json.loads(typed["home.homeentity.village"])
tasks = json.loads(typed["task.taskcollectionentity.chapterid"])
before = {"tasks": copy.deepcopy(tasks), "receipts": copy.deepcopy(village["receipts"])}
chapters = json.loads((ROOT / "client/Assets/Data/Jsons/Excels/TaskChapterConfig.bytes").read_text(encoding="utf-8"))["data"]
definitions = json.loads((ROOT / "client/Assets/Data/Jsons/Excels/TaskConfig.bytes").read_text(encoding="utf-8"))["data"]
chapter = next(row for row in chapters.values() if args.last_claim in row["TaskIDs"])
assert chapter["TaskIDs"][-1] == args.last_claim
target = 60543 if args.last_claim == 60435 else 60756
if target == 60543:
    assert len(village["assemblies"]["101003"]) >= definitions["60543"]["FinishValue"]
else:
    assert 101004 in village["passedStages"] and village["lastFight"]["stageId"] == 101004
rows = {row["id"]: row for row in tasks["tasks"]}
for definition in chapters.values():
    if definition["ID"] > chapter["ID"]:
        for identity in definition["TaskIDs"]:
            rows.pop(identity, None)
        continue
    for identity in definition["TaskIDs"]:
        rows[identity] = {"id": identity, "status": 1 if identity == args.last_claim else 2,
            "progress": definitions[str(identity)]["FinishValue"]}
        if identity != args.last_claim and identity not in village["receipts"]:
            village["receipts"].append(identity)
village["receipts"] = [identity for identity in village["receipts"] if identity != args.last_claim]
tasks["chapterId"] = chapter["ID"]
tasks["tasks"] = list(rows.values())
typed["home.homeentity.village"] = json.dumps(village, ensure_ascii=False)
typed["task.taskcollectionentity.chapterid"] = json.dumps(tasks, ensure_ascii=False)
raw = (json.dumps(typed, ensure_ascii=False, indent=2) + "\n").encode("utf-8")
args.output.parent.mkdir(parents=True, exist_ok=True)
with args.output.open("xb") as stream:
    stream.write(raw)
origin = {"kind": "declared-boundary-fixture", "fixture": "same-play-dispatch-" + str(target),
    "source": str(args.source.resolve()), "sourceSha256": args.source_sha,
    "fixtureSha256": hashlib.sha256(raw).hexdigest(), "lastClaim": args.last_claim, "targetTask": target,
    "before": before, "after": {"tasks": tasks, "receipts": village["receipts"]},
    "actualPassedStagesUnchanged": village["passedStages"], "actualAssembliesUnchanged": village["assemblies"],
    "naturalChapterEvidence": False,
    "declaration": "Only chapter-boundary task/receipt prerequisites are declared. No C discovery, tax, horn cost, randomized battle policy, inventory or saved pass/assembly result is invented. Prior fixture claims do not prove their natural economics; only actual final manual claim, normal chapter dispatch and saved-observation projection are tested."}
with args.output.with_suffix(".origin.json").open("x", encoding="utf-8") as stream:
    json.dump(origin, stream, ensure_ascii=False, indent=2)
print(json.dumps({"fixtureSha256": origin["fixtureSha256"], "targetTask": target, "naturalChapterEvidence": False}))
