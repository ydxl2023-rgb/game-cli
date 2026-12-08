"""Prepare labelled138 boundaries from actual earned food/wallets.

No Unity call or installation occurs here. The resulting native Home138 boundary
is usable only after a frozen candidate formally defines138 as a dispatch hero.
Existing fish, wallets, produced food, receipts and seeds are never overwritten.
"""
import argparse
import copy
import hashlib
import json
from pathlib import Path

from prepare_boundary_inputs import differences


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--source", type=Path, required=True)
    parser.add_argument("--source-sha", required=True)
    parser.add_argument("--output", type=Path, required=True)
    args = parser.parse_args()
    assert hashlib.sha256(args.source.read_bytes()).hexdigest() == args.source_sha
    preferences = json.loads(args.source.read_text(encoding="utf-8-sig"))
    original = json.loads(preferences["home.homeentity.village"])
    assert original["heroGoldById"]["138"] == 18 and original["items"]["77111"] == 3
    assert 138 in original["recruit"]["heroes"]
    saved = copy.deepcopy(original)
    for dispatch in saved["explore"]["dispatches"].values():
        dispatch["phase"] = 0
        dispatch["endTicks"] = 0
    assert "138" not in saved["explore"]["dispatches"]
    fourth = copy.deepcopy(saved["explore"]["dispatches"]["129"])
    fourth.update(heroId=138, dispatchId="declared-formal138-home-boundary", phase=0, stamina=0, endTicks=0)
    saved["explore"]["dispatches"]["138"] = fourth
    args.output.mkdir(parents=True, exist_ok=True)
    records = []

    def write(name, village, purpose):
        assert village["items"] == original["items"]
        assert village["heroGold"] == original["heroGold"]
        assert village["heroGoldById"] == original["heroGoldById"]
        for identity, dispatch in original["explore"]["dispatches"].items():
            assert village["explore"]["dispatches"][identity]["seed"] == dispatch["seed"]
        current = dict(preferences)
        current["home.homeentity.village"] = json.dumps(village, ensure_ascii=False, separators=(",", ":"))
        path = args.output / (name + "-preferences.json")
        with path.open("x", encoding="utf-8") as stream:
            json.dump(current, stream, ensure_ascii=False, indent=2)
        record = {"path": str(path.resolve()), "sha256": hashlib.sha256(path.read_bytes()).hexdigest(),
            "source": str(args.source.resolve()), "sourceSha256": args.source_sha,
            "kind": "declared formal138 Home/deficient-state boundary; not a natural fourth-hero loop",
            "requiresFormalDispatch138": True, "purpose": purpose,
            "fishAllWalletsActualProducedFoodReceiptsRetained": True,
            "existingSeedsUnchanged": True, "newBoundarySeed": "copied unselected source129 seed; no reward/seed outcome claim",
            "diffs": differences(original, village)}
        path.with_suffix(".origin.json").write_text(json.dumps(record, ensure_ascii=False, indent=2), encoding="utf-8")
        records.append(record)

    poor = copy.deepcopy(saved)
    poor["buildings"]["60017"] = 11
    write("formal138-wallet18-price22", poor,
        "Actually earned138 funds18 cannot cover final22; the subsequent money wake must use actual138 battle participation/net income, not an injected credit.")
    capacity = copy.deepcopy(saved)
    capacity["buildings"]["60017"] = 1
    capacity["energyPercent"] = 0
    for dispatch in capacity["explore"]["dispatches"].values():
        dispatch["stamina"] = 0
    capacity["inn"]["visits"] = {}
    for identity in [125, 129, 133, 138]:
        capacity["inn"]["visits"][str(identity)] = {
            "visitId": "declared-formal138-capacity-" + str(identity), "heroId": identity,
            "phase": 0 if identity == 138 else 2, "waitReason": 0,
            "startTicks": 0, "endTicks": 0, "productId": 0, "paidGold": 0,
            "recoveryPercent": 0, "recoveredPower": 0,
            "powerCapacity": 100 if identity == 125 else 5}
    write("formal138-four-consumers-actual-food3", capacity,
        "Three unpaid reservations plus fourth real owner138 at level1 price17 (actual18 affordable). Existing actual produced food3 must remain untouched; operator genuinely crafts one more from real fish for the fourth. Observe capacityFull, NoFood and release without strictFIFO claim.")
    (args.output / "supported-consumers-index.json").write_text(json.dumps({"records": records,
        "unityCalls": 0, "completeSystemAccepted": False}, ensure_ascii=False, indent=2), encoding="utf-8")
    print(json.dumps({"inputs": len(records), "output": str(args.output.resolve()), "unityCalls": 0}))


if __name__ == "__main__":
    main()
