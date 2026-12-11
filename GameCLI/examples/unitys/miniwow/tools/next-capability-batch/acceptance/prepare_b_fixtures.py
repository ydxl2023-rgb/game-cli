"""Prepare declared B capability boundaries from R's real six-hero checkpoint, offline only."""
import argparse
import copy
import hashlib
import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
SOURCE_SHA = "f33769316580d3731c86065ea164a00f255c0355a7cde8be703f708dfd0375d8"


def table(name):
    path = ROOT / "client/Assets/Data/Jsons/Excels" / (name + "Config.bytes")
    return json.loads(path.read_text(encoding="utf-8"))["data"]


def build(source, kind):
    assert hashlib.sha256(source.read_bytes()).hexdigest() == SOURCE_SHA
    typed = json.loads(source.read_text(encoding="utf-8"))
    village = json.loads(typed["home.homeentity.village"])
    tasks = json.loads(typed["task.taskcollectionentity.chapterid"])
    before = {"village": copy.deepcopy(village), "tasks": copy.deepcopy(tasks)}
    target = 60753 if kind == "activation138" else 60540 if kind == "counts6" else 60754
    chapters = table("TaskChapter")
    chapter = next(row for row in chapters.values() if target in row["TaskIDs"])
    definitions = table("Task")
    old = {row["id"]: row for row in tasks["tasks"]}
    for row in old.values():
        row["status"] = 2
        row["progress"] = definitions[str(row["id"])]["FinishValue"]
    for identity in chapter["TaskIDs"]:
        claimed = chapter["TaskIDs"].index(identity) < chapter["TaskIDs"].index(target)
        old[identity] = {"id": identity,
            "status": 1 if identity == 60753 and kind == "activation138" else 2 if claimed else 0,
            "progress": definitions[str(identity)]["FinishValue"]
                if claimed or identity == 60753 and kind == "activation138" else 0}
    tasks["chapterId"] = chapter["ID"]
    tasks["tasks"] = list(old.values())
    village["recruit"]["pendingRewards"] = []
    village["receipts"] = [identity for identity in village["receipts"] if identity != 60753]
    if kind != "activation138":
        ids = [125, 129, 133, 139, 143, 127]
        seven = kind != "counts6"
        if seven:
            ids.append(138)
            village["recruit"]["heroes"] = ids[1:]
            village["heroGoldById"]["138"] = 0 if kind == "counts7-insufficient" else 113
            village["receipts"].append(60753)
        village["settlementLevel"] = 3 if seven else 2
        village["healthPercent"] = 100
        village["recovery"] = 0
        village["healingEndTicks"] = 0
        village["innRestEndTicks"] = 0
        village["recruit"]["health"] = {str(identity): 100 for identity in ids[1:]}
        deployed = ids[:-1] if seven else ids
        village["deployment"] = {"version": 1, "slots": [
            {"ownedHeroId": identity, "lane": index % 3 + 1, "slot": index // 3}
            for index, identity in enumerate(deployed)]}
        heroes = table("BlacksmithHero")
        recipes = table("BlacksmithRecipe")
        equipped = {}
        shelf = []
        for index, identity in enumerate(ids):
            trade = heroes[str(identity)]["Trade"]
            recipe = min((row for row in recipes.values() if row["Trade"] == trade and row["Level"] == 1),
                         key=lambda row: row["ID"])
            item = {"id": 10001 + index, "recipeId": recipe["ID"]}
            if index + 1 == len(ids):
                shelf.append(item)
            else:
                equipped[str(identity)] = item
        village["buildings"]["60002"] = 1
        village["blacksmith"]["equipped"] = equipped
        village["blacksmith"]["shelf"] = shelf
        village["blacksmith"]["nextId"] = 10001 + len(ids)
    typed["home.homeentity.village"] = json.dumps(village, ensure_ascii=False)
    typed["task.taskcollectionentity.chapterid"] = json.dumps(tasks, ensure_ascii=False)
    return typed, {"kind": "declared-boundary-fixture", "fixture": kind,
        "source": str(source.resolve()), "sourceSha256": SOURCE_SHA,
        "before": before, "after": {"village": village, "tasks": tasks},
        "naturalChapterEvidence": False, "userRestorationSource": False,
        "declaration": "Explicit future task receipts and current ownership/equipment/deployment/qualification/wallet boundary. Equipment instances are declared; only subsequent actual native membership/trade/claim is runtime evidence. Does not prove natural chapter progression or item/hero/wallet acquisition."}


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--source", type=Path, required=True)
    parser.add_argument("--kind", choices=["activation138", "counts6", "counts7", "counts7-insufficient"], required=True)
    parser.add_argument("--output", type=Path, required=True)
    args = parser.parse_args()
    if not args.output.resolve().is_relative_to((ROOT / "client/Library").resolve()):
        parser.error("Write fixtures only inside this client's ignored Library directory.")
    typed, origin = build(args.source, args.kind)
    raw = (json.dumps(typed, ensure_ascii=False, indent=2) + "\n").encode("utf-8")
    args.output.parent.mkdir(parents=True, exist_ok=True)
    with args.output.open("xb") as stream:
        stream.write(raw)
    origin["fixtureSha256"] = hashlib.sha256(raw).hexdigest()
    with args.output.with_suffix(".origin.json").open("x", encoding="utf-8") as stream:
        json.dump(origin, stream, ensure_ascii=False, indent=2)
    print(json.dumps({"path": str(args.output), "sha256": origin["fixtureSha256"],
                      "fixture": args.kind, "naturalChapterEvidence": False, "unityAccessed": False}))
