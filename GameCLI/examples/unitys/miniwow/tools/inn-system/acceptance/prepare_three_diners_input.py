"""Declare a future-food UI boundary for three formally supported real heroes.

This creates an input only. It never calls Unity, changes fish, wallets or seeds,
adds an unsupported dispatch, or fabricates a paid visit/deadline.
"""
import argparse
import copy
import hashlib
import json
from pathlib import Path

from audit_configuration import audit
from prepare_boundary_inputs import differences


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--source", type=Path, required=True)
    parser.add_argument("--source-sha", required=True)
    parser.add_argument("--output", type=Path, required=True)
    args = parser.parse_args()
    assert hashlib.sha256(args.source.read_bytes()).hexdigest() == args.source_sha
    source = json.loads(args.source.read_text(encoding="utf-8-sig"))
    original = json.loads(source["home.homeentity.village"])
    saved = copy.deepcopy(original)
    assert set(saved["explore"]["dispatches"]) == {"125", "129", "133"}
    saved["buildings"]["60017"] = 51
    for recipe in audit()["expectations"]:
        if recipe["Level"] == 51:
            saved["items"][str(recipe["ProductID"])] = 0
    saved["items"]["77016"] = 4
    for dispatch in saved["explore"]["dispatches"].values():
        dispatch["phase"] = 0
        dispatch["endTicks"] = 0
    saved["inn"] = {"visits": {}, "crafts": {"77111": saved["innCrafts"]},
        "mealReceipts": [], "collectionReceipts": {}, "automatic": False,
        "workId": None, "workProductId": 0, "workEndTicks": 0}
    for identity in [125, 129, 133]:
        saved["inn"]["visits"][str(identity)] = {
            "visitId": "declared-three-supported-unpaid-" + str(identity),
            "heroId": identity, "phase": 0, "waitReason": 3,
            "startTicks": 0, "endTicks": 0, "productId": 0, "paidGold": 0,
            "recoveryPercent": 0, "recoveredPower": 0,
            "powerCapacity": 100 if identity == 125 else 5}
    assert saved["items"]["77011"] == original["items"]["77011"]
    assert saved["heroGold"] == original["heroGold"]
    assert saved["heroGoldById"] == original["heroGoldById"]
    preferences = dict(source)
    preferences["home.homeentity.village"] = json.dumps(saved, ensure_ascii=False, separators=(",", ":"))
    args.output.parent.mkdir(parents=True, exist_ok=True)
    with args.output.open("x", encoding="utf-8") as stream:
        json.dump(preferences, stream, ensure_ascii=False, indent=2)
    origin = {"source": str(args.source.resolve()), "sourceSha256": args.source_sha,
        "output": str(args.output.resolve()), "sha256": hashlib.sha256(args.output.read_bytes()).hexdigest(),
        "kind": "declared future-food/unpaid-intention boundary; no natural content claim",
        "purpose": "Actual three-way arrival/payment, three simultaneous ten-second diners, identity/geometry/depth and independent normal disappearance; fourth manual craft leaves real inventory one.",
        "fishWalletsSeedsUnchanged": True, "unsupportedDispatchesAdded": False,
        "paidRecordsOrDeadlinesFabricated": False, "diffs": differences(original, saved)}
    args.output.with_suffix(".origin.json").write_text(json.dumps(origin, ensure_ascii=False, indent=2), encoding="utf-8")
    print(json.dumps(origin, ensure_ascii=False))


if __name__ == "__main__":
    main()
