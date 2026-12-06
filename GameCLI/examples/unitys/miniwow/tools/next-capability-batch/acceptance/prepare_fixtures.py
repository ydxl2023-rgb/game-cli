"""Create explicitly synthetic isolated capability inputs; no Unity or player data access.

Never use these files as user restoration sources or natural chapter evidence.
"""
import argparse
import copy
import hashlib
import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
NATURAL_SHA = "47a499cdfcbfc056a7073ff69b1e19c22792703a2123bbc91f15ad227dedf4b6"


def build(source, kind):
    assert hashlib.sha256(source.read_bytes()).hexdigest() == NATURAL_SHA
    typed = json.loads(source.read_text(encoding="utf-8"))
    village = json.loads(typed["home.homeentity.village"])
    tasks = json.loads(typed["task.taskcollectionentity.chapterid"])
    before = {"village": copy.deepcopy(village), "tasks": copy.deepcopy(tasks)}
    if kind in ["party5", "party6", "weak-party5"]:
        ids = [125, 129, 133, 139, 143] + ([127] if kind == "party6" else [])
        village["recruit"]["heroes"] = ids[1:]
        percent = 1 if kind == "weak-party5" else 100
        village["healthPercent"] = percent
        village["recovery"] = 0
        village["healingEndTicks"] = 0
        village["innRestEndTicks"] = 0
        village["recruit"]["health"] = {str(identity): percent for identity in ids[1:]}
        village["deployment"] = {"version": 1, "slots": [
            {"ownedHeroId": identity, "lane": index % 3 + 1, "slot": index // 3}
            for index, identity in enumerate(ids)]}
    elif kind == "dialogue60644":
        data = json.loads((ROOT / "client/Assets/Data/Jsons/Excels/TaskChapterConfig.bytes")
            .read_text(encoding="utf-8"))["data"]
        chapter = next(row for row in data.values() if 60644 in row["TaskIDs"])
        definitions = json.loads((ROOT / "client/Assets/Data/Jsons/Excels/TaskConfig.bytes")
            .read_text(encoding="utf-8"))["data"]
        steps = json.loads((ROOT / "client/Assets/Data/Jsons/Excels/RecruitStepConfig.bytes")
            .read_text(encoding="utf-8"))["data"]
        step = steps["60644"]
        assert step["DialogueGroupID"] == 3041 and step["BuildingID"] == 60004
        for row in tasks["tasks"]:
            row["status"] = 2
            row["progress"] = definitions[str(row["id"])]["FinishValue"]
        tasks["chapterId"] = chapter["ID"]
        ordered = chapter["TaskIDs"]
        for identity in ordered:
            claimed = ordered.index(identity) < ordered.index(60644)
            tasks["tasks"].append({"id": identity,
                "progress": definitions[str(identity)]["FinishValue"] if claimed else 0,
                "status": 2 if claimed else 0})
        village["settlementLevel"] = 3
        village["recruit"]["completed"] = [identity for identity in village["recruit"]["completed"] if identity != 60644]
    typed["home.homeentity.village"] = json.dumps(village, ensure_ascii=False)
    typed["task.taskcollectionentity.chapterid"] = json.dumps(tasks, ensure_ascii=False)
    return typed, {"kind": "declared-boundary-fixture", "fixture": kind,
        "source": str(source.resolve()), "sourceSha256": NATURAL_SHA,
        "before": before, "after": {"village": village, "tasks": tasks},
        "naturalChapterEvidence": False, "userRestorationSource": False,
        "declaration": "Explicit ownership/deployment/qualification or later dialogue prerequisite fixture only. Does not prove legal acquisition, chapter progression, rewards or original-server rules."}


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--source", type=Path, required=True)
    parser.add_argument("--kind", choices=["party5", "party6", "weak-party5", "dialogue60644"], required=True)
    parser.add_argument("--output", type=Path, required=True)
    args = parser.parse_args()
    if not args.output.resolve().is_relative_to((ROOT / "client/Library").resolve()):
        parser.error("Fixture output belongs only under this client's ignored Library directory.")
    typed, declaration = build(args.source, args.kind)
    args.output.parent.mkdir(parents=True, exist_ok=True)
    raw = (json.dumps(typed, ensure_ascii=False, indent=2) + "\n").encode("utf-8")
    with args.output.open("xb") as stream:
        stream.write(raw)
    declaration["fixtureSha256"] = hashlib.sha256(raw).hexdigest()
    with args.output.with_suffix(".origin.json").open("x", encoding="utf-8") as stream:
        json.dump(declaration, stream, ensure_ascii=False, indent=2)
    print(json.dumps({"fixture": str(args.output), "sha256": declaration["fixtureSha256"],
                      "naturalChapterEvidence": False, "unityAccessed": False}))
