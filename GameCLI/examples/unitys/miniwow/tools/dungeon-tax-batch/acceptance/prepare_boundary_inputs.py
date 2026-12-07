"""Prepare explicitly synthetic boundary starts outside Assets; never natural chapter evidence.

Requires an exact retained actual discovery checkpoint and hash. Every modified field
is declared in sibling provenance. The original source and recruitment RNG are preserved.
"""
import argparse
import copy
import hashlib
import json
from pathlib import Path
import uuid

ROOT = Path(__file__).resolve().parents[3]
parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument("--source", type=Path, required=True)
parser.add_argument("--source-sha", required=True)
parser.add_argument("--output", type=Path, required=True)
args = parser.parse_args()
raw = args.source.read_bytes()
assert hashlib.sha256(raw).hexdigest() == args.source_sha
if not args.output.resolve().is_relative_to((ROOT / "client/Library").resolve()):
    parser.error("Boundary starts belong in this product's ignored Library only.")
typed = json.loads(raw)
source = json.loads(typed["home.homeentity.village"])
events = list(source.get("explore", {}).get("randomEvents", {}).values())
if not events:
    parser.error("Use an actual retained discovery checkpoint; this tool does not invent an original map location.")
template = events[-1]
args.output.mkdir(parents=True, exist_ok=False)
result = []
for name, heroes, level, weak in [
    ("six-tax21", [125, 127, 129, 133, 139, 143], 2, False),
    ("seven-tax22", [125, 127, 129, 133, 138, 139, 143], 3, False),
    ("three-low-health-real-failure", [139, 143, 138], 3, True),
    ("one-strong-lane-real-failure", [125, 133, 139, 138, 143], 3, False),
    ("six-no-horn", [125, 127, 129, 133, 139, 143], 2, False),
]:
    data = copy.deepcopy(source)
    owned = set(data["recruit"]["heroes"]) | {data["heroId"]}
    for hero in heroes:
        if hero not in owned and hero != data["heroId"]:
            data["recruit"]["heroes"].append(hero)
        if hero != data["heroId"]:
            data["heroGoldById"].setdefault(str(hero), 0)
        if weak:
            if hero == data["heroId"]:
                data["healthPercent"] = 1
            else:
                data["recruit"].setdefault("health", {})[str(hero)] = 1
            data["blacksmith"]["equipped"].pop(str(hero), None)
    data["settlementLevel"] = level
    data["items"]["83008"] = 0 if name.endswith("no-horn") else 6
    data["deployment"] = {"version": 1, "slots": [{"ownedHeroId": hero, "lane": index % 3 + 1, "slot": index // 3}
        for index, hero in enumerate(heroes)]}
    if name == "one-strong-lane-real-failure":
        data["deployment"]["slots"] = [
            {"ownedHeroId": 125, "lane": 1, "slot": 0}, {"ownedHeroId": 133, "lane": 1, "slot": 1},
            {"ownedHeroId": 139, "lane": 1, "slot": 2}, {"ownedHeroId": 138, "lane": 2, "slot": 0},
            {"ownedHeroId": 143, "lane": 3, "slot": 0}]
        for hero in [138, 143]:
            data["recruit"].setdefault("health", {})[str(hero)] = 1
            data["blacksmith"]["equipped"].pop(str(hero), None)
    data["tax"] = {"balance": 0, "collections": 0, "entries": {}, "collectionReceipts": {}}
    event = copy.deepcopy(template)
    event.update({"eventId": uuid.uuid4().hex, "status": 0, "attemptId": None, "assembly": None,
        "assemblies": [], "victories": 0})
    data["explore"]["randomEvents"] = {event["eventId"]: event}
    output = copy.deepcopy(typed)
    output["home.homeentity.village"] = json.dumps(data, ensure_ascii=False, separators=(",", ":"))
    path = args.output / (name + ".json")
    path.write_text(json.dumps(output, ensure_ascii=False, indent=2), encoding="utf-8")
    origin = {"kind": "declared synthetic boundary start, never a natural source or supply rule",
        "source": str(args.source.resolve()), "sourceSha256": args.source_sha,
        "fixtureSha256": hashlib.sha256(path.read_bytes()).hexdigest(),
        "sourceDiscoveryPositionRetained": {key: event.get(key) for key in ["defId", "areaId", "x", "y"]},
        "declaredChanges": ["fixture-only ownership for configured participant parameters", "fixture-only horn balance0/6",
            "fixture-only village level2/3", "fixture-only deployment3/6/7", "reset isolated tax ledger",
            "new available event identity at the retained real discovery position"]
            + (["fixture-only health1% and removal of three owners' equipped weapons for a real resolved loss"] if weak else []),
        "recruitmentRandomStateUnchanged": data["recruit"].get("randomState") == source["recruit"].get("randomState"),
        "recruitmentCountUnchanged": data["recruit"].get("regularCount") == source["recruit"].get("regularCount"),
        "naturalChapterEvidence": False, "grantsNaturalOwnershipOrFunds": False,
        "originalSourceUnchanged": hashlib.sha256(args.source.read_bytes()).hexdigest() == args.source_sha}
    if name == "one-strong-lane-real-failure":
        origin["declaredChanges"].append("fixture-only actual3/1/1 formation;138/143health1% and no weapons, first lane retains original health/gear; actual outcome is observed, never chosen")
    path.with_suffix(".origin.json").write_text(json.dumps(origin, ensure_ascii=False, indent=2), encoding="utf-8")
    result.append({"name": name, "path": str(path), **origin})
(args.output / "index.json").write_text(json.dumps(result, ensure_ascii=False, indent=2), encoding="utf-8")
print(json.dumps({"offlineOnly": True, "unityOperated": False, "fixtures": [row["path"] for row in result],
    "naturalChapterEvidence": False}))
