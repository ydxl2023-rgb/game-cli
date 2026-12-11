"""Create declared acceptance-only boundary inputs under ignored Library.

Never installs preferences, calls Unity, modifies fish/personal wallets or selects
random seeds. These are not natural progress or a source of final natural proof.
"""
import argparse
import copy
import hashlib
import json
from pathlib import Path

from audit_configuration import audit


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def differences(left, right, path=""):
    if isinstance(left, dict) and isinstance(right, dict):
        result = []
        for key in sorted(set(left) | set(right)):
            child = path + "/" + str(key)
            if key not in left:
                result.append({"path": child, "beforeAbsent": True, "after": right[key]})
            elif key not in right:
                result.append({"path": child, "before": left[key], "afterAbsent": True})
            else:
                result.extend(differences(left[key], right[key], child))
        return result
    return [] if left == right else [{"path": path, "before": left, "after": right}]


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--source", type=Path, required=True)
    parser.add_argument("--source-sha", required=True)
    parser.add_argument("--output", type=Path, required=True)
    args = parser.parse_args()
    assert digest(args.source) == args.source_sha
    source = json.loads(args.source.read_text(encoding="utf-8-sig"))
    original = json.loads(source["home.homeentity.village"])
    assert original["heroId"] == 125 and 139 in original["recruit"]["heroes"]
    assert original["items"]["77011"] == 48 and original["heroGoldById"]["138"] == 18
    config = audit()
    assert config["configurationPassed"]
    args.output.mkdir(parents=True, exist_ok=True)
    records = []

    def write(name, saved, purpose):
        assert saved["items"]["77011"] == original["items"]["77011"]
        assert saved["heroGold"] == original["heroGold"] and saved["heroGoldById"] == original["heroGoldById"]
        for identity, dispatch in original["explore"]["dispatches"].items():
            assert saved["explore"]["dispatches"][identity]["seed"] == dispatch["seed"]
        preferences = dict(source)
        preferences["home.homeentity.village"] = json.dumps(saved, ensure_ascii=False, separators=(",", ":"))
        destination = args.output / (name + "-preferences.json")
        assert not destination.exists(), "Do not replace a retained acceptance input."
        destination.write_text(json.dumps(preferences, ensure_ascii=False, indent=2), encoding="utf-8")
        record = {"name": name, "path": str(destination.resolve()), "sha256": digest(destination),
            "kind": "declared synthetic boundary; not natural gameplay", "purpose": purpose,
            "source": str(args.source.resolve()), "sourceSha256": args.source_sha,
            "fishAndAllPersonalWalletsUnmodified": True, "existingSeedsUnmodified": True,
            "diffs": differences(original, saved)}
        destination.with_name(name + "-origin.json").write_text(json.dumps(record, ensure_ascii=False,
            indent=2), encoding="utf-8")
        records.append(record)

    for level in [11, 21, 31, 41, 51, 200]:
        saved = copy.deepcopy(original)
        saved["buildings"]["60017"] = level
        for recipe in config["expectations"]:
            if recipe["Level"] != level:
                continue
            if recipe["MaterialID"] != 77011:
                saved["items"][str(recipe["MaterialID"])] = 12
            saved["items"][str(recipe["ProductID"])] = 2
        write("level-" + str(level) + "-all-recipes", saved,
            "All unlocked list/detail/price/recovery/duration types; future regional food/material stock is a fixture.")

    for level in [31, 51]:
        saved = copy.deepcopy(original)
        saved["buildings"]["60017"] = level
        saved["energyPercent"] = 0
        saved["items"]["77111"] = 10
        for dispatch in saved["explore"]["dispatches"].values():
            dispatch["phase"] = 0
            dispatch["endTicks"] = 0
        write("level-" + str(level) + "-primary-low-recovery", saved,
            "Declared depleted primary boundary: repeated real paid low-percent meals until original Explore floor has a unit; never fill dispatch.")

    saved = copy.deepcopy(original)
    saved["buildings"]["60017"] = 11
    second = next(row for row in config["expectations"] if row["Level"] == 11 and row["Order"] == 1)
    saved["items"]["77111"] = 10
    saved["items"][str(second["ProductID"])] = 0
    saved["items"][str(second["MaterialID"])] = 0
    write("auto-missing-future-material", saved,
        "Declared future material shortage; only future material is later replenished through the aggregate in a labelled fixture action. Real fish and personal wallets remain unchanged.")

    saved = copy.deepcopy(original)
    saved["explore"]["dispatches"]["129"].update(phase=0, stamina=1, endTicks=0)
    saved["inn"] = {"visits": {"129": {"visitId": "declared-manual-partial-home-wait-129",
        "heroId": 129, "phase": 0, "waitReason": 3, "startTicks": 0, "endTicks": 0, "productId": 0,
        "paidGold": 0, "recoveryPercent": 0, "recoveredPower": 0, "powerCapacity": 5}},
        "crafts": {"77111": saved["innCrafts"]}, "mealReceipts": [], "collectionReceipts": {},
        "automatic": False, "workId": None, "workProductId": 0, "workEndTicks": 0}
    write("partial-home-manual-unpaid-wait", saved,
        "Declared persisted manual intention for a real owned Home hero at native1/5 with no food; must retain priority over automatic exploration, then real selector cancellation must release actual exploration without charge.")

    saved = copy.deepcopy(original)
    saved["buildings"]["60017"] = 51
    saved["energyPercent"] = 0
    for recipe in config["expectations"]:
        if recipe["Level"] == 51:
            saved["items"][str(recipe["ProductID"])] = 10 if recipe["ProductID"] == 77116 else 0
    for dispatch in saved["explore"]["dispatches"].values():
        dispatch["phase"] = 0
        dispatch["stamina"] = 0
        dispatch["endTicks"] = 0
    fourth = copy.deepcopy(saved["explore"]["dispatches"]["129"])
    fourth["heroId"] = 139
    fourth["dispatchId"] = "capacity-boundary-owned139-home"
    saved["explore"]["dispatches"]["139"] = fourth
    saved["inn"] = {"visits": {}, "crafts": {"77111": saved["innCrafts"]}, "mealReceipts": [],
        "collectionReceipts": {}, "automatic": False, "workId": None, "workProductId": 0, "workEndTicks": 0}
    for identity in [125, 129, 133, 139]:
        saved["inn"]["visits"][str(identity)] = {"visitId": "capacity-boundary-" + str(identity),
            "heroId": identity, "phase": 0 if identity == 139 else 2, "waitReason": 0,
            "startTicks": 0, "endTicks": 0, "productId": 0, "paidGold": 0, "recoveryPercent": 0,
            "recoveredPower": 0, "powerCapacity": 100 if identity == 125 else 5}
    write("capacity-three-reserved-fourth-owned", saved,
        "Declared persisted three unpaid reservations and fourth request. Existing four owned actors must really walk/pay; no claim of natural fourth-person exploration. Future tier6 stock/level51 fixture gives10s actual service.")
    (args.output / "boundary-inputs-index.json").write_text(json.dumps({"completeSystemAccepted": False,
        "records": records}, ensure_ascii=False, indent=2), encoding="utf-8")
    print(json.dumps({"declaredInputs": len(records), "output": str(args.output.resolve()),
        "unityCalls": 0, "completeSystemAccepted": False}, ensure_ascii=False))


if __name__ == "__main__":
    main()
