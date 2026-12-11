"""Declare minimal hospital boundary inputs without minting wallets, stock or receipts.

Writes new ignored Library files only. Medicine/food stock must come from a real
recorded checkpoint. Future raw materials and represented levels are explicitly
labelled mechanism fixtures, never natural region acquisition.
"""
import argparse
import copy
import datetime
import hashlib
import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]


def sha(raw):
    return hashlib.sha256(raw).hexdigest()


def differences(before, after, path=""):
    if isinstance(before, dict) and isinstance(after, dict):
        result = []
        for key in sorted(set(before) | set(after)):
            if key not in before or key not in after:
                result.append({"path": path + "." + key, "beforePresent": key in before,
                    "afterPresent": key in after, "before": before.get(key), "after": after.get(key)})
            else:
                result.extend(differences(before[key], after[key], path + "." + key))
        return result
    return [] if before == after else [{"path": path, "before": before, "after": after}]


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--source", type=Path, required=True)
    parser.add_argument("--source-sha", required=True)
    parser.add_argument("--origin", required=True)
    parser.add_argument("--output", type=Path, required=True)
    parser.add_argument("--kind", required=True, choices=["injury", "future-level", "legacy-paid", "legacy-crafts"])
    parser.add_argument("--heroes", nargs="+", type=int)
    parser.add_argument("--health", type=int, default=50)
    parser.add_argument("--level", type=int)
    parser.add_argument("--future-material-count", type=int, default=10)
    args = parser.parse_args()
    assert args.output.resolve().is_relative_to((ROOT / "client/Library").resolve())
    assert not args.output.exists() and not args.output.with_suffix(".origin.json").exists()
    source_raw = args.source.read_bytes()
    assert sha(source_raw) == args.source_sha
    original = json.loads(source_raw.decode("utf-8-sig"))
    output = copy.deepcopy(original)
    village_key = "home.homeentity.village"
    before = json.loads(original[village_key])
    village = copy.deepcopy(before)
    allowed = []
    if args.kind == "injury":
        assert args.heroes and 0 <= args.health <= 100
        owned = {village["heroId"], *village["recruit"]["heroes"]}
        for hero in args.heroes:
            assert hero in owned and hero > 0
            if hero == village["heroId"]:
                village["healthPercent"] = args.health
                allowed.append(".healthPercent")
            else:
                village["recruit"].setdefault("health", {})[str(hero)] = args.health
                allowed.append(".recruit.health." + str(hero))
    elif args.kind == "future-level":
        assert args.level in [11, 21, 31, 41, 50, 51, 60, 200]
        assert 0 <= args.future_material_count <= 20
        village["buildings"]["60018"] = args.level
        allowed.append(".buildings.60018")
        levels = json.loads((ROOT / "research/config-study/tables/tbbuildinglevel.json").read_text(encoding="utf-8"))
        row = next(row for row in levels if row["ID"] == 60018000 + args.level)
        for good in row["Effect"]["Goods"]:
            material = good["Cost"]
            if material == 77001:
                continue
            key = str(material)
            village["items"][key] = village["items"].get(key, 0) + args.future_material_count
            allowed.append(".items." + key)
    elif args.kind == "legacy-paid":
        primary = str(village["heroId"])
        visit = village["hospital"]["visits"][primary]
        assert visit["phase"] in [3, "Healing"] and visit["startTicks"] > 0 and visit["endTicks"] > 0
        assert visit["productId"] == 77101 and visit["paidGold"] > 0
        assert village["healingEndTicks"] == visit["endTicks"]
        assert village["recovery"] in [2, "Healing"]
        village.pop("hospital")
        allowed.append(".hospital")
    else:
        assert village.get("hospital") is not None
        assert not any(visit.get("startTicks", 0) > 0 and visit["phase"] in [3, "Healing"]
            for visit in village["hospital"]["visits"].values())
        assert set(village["hospital"]["crafts"]) <= {"77101"}
        assert village["hospital"]["crafts"].get("77101", 0) == village["crafts"]
        village.pop("hospital")
        allowed.append(".hospital")
    changes = differences(before, village)
    assert all(row["path"] in allowed for row in changes), changes
    # These values can evolve only through real product operations in the later
    # replay, never because this fixture generator copied a different checkpoint.
    for key in ["heroId", "heroGold", "heroGoldById", "receipts", "passedStages", "tax", "deployment",
            "blacksmith", "explore", "energyPercent"]:
        assert village.get(key) == before.get(key), key
    assert village["recruit"]["heroes"] == before["recruit"]["heroes"]
    output[village_key] = json.dumps(village, ensure_ascii=False, separators=(",", ":"))
    for key in set(output) - {village_key}:
        assert output[key] == original[key], key
    raw = (json.dumps(output, ensure_ascii=False, indent=2) + "\n").encode("utf-8")
    args.output.parent.mkdir(parents=True, exist_ok=True)
    args.output.write_bytes(raw)
    origin = {"kind": "declared-hospital-mechanism-input", "fixture": args.kind,
        "createdUtc": datetime.datetime.now(datetime.timezone.utc).isoformat(),
        "source": str(args.source.resolve()), "sourceSha256": args.source_sha, "sourceOrigin": args.origin,
        "output": str(args.output.resolve()), "outputSha256": sha(raw), "changes": changes,
        "naturalHuntingInjuryOrRegionAcquisitionClaimed": False, "grantedPersonalGold": 0,
        "grantedMedicineOrFoodStock": 0, "changedOwnershipTaskReceiptsRegionOrSeed": False,
        "requiresFreshCurrentUserProtectionAndExclusiveLeaseBeforeReplay": True}
    args.output.with_suffix(".origin.json").write_text(json.dumps(origin, ensure_ascii=False, indent=2) + "\n",
        encoding="utf-8")
    print(json.dumps(origin, ensure_ascii=False))


if __name__ == "__main__":
    main()
