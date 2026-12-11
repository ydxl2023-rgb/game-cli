"""Declared clock-isolation/poor-owner inputs derived from actual final01 natural output.

All food, fish, currencies, receipts and seeds are retained exactly. The only
differences are listed native Home phases plus the explicit level11/owned138
deficient-state boundary. These are not additional natural gameplay claims.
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
    parser.add_argument("--output", type=Path, required=True)
    args = parser.parse_args()
    source = json.loads(args.source.read_text(encoding="utf-8-sig"))
    original = json.loads(source["home.homeentity.village"])
    assert original["innRevenue"] == 85 and original["items"]["77111"] == 3
    assert original["heroGoldById"]["138"] == 18 and original["innMeals"] == 8
    saved = copy.deepcopy(original)
    for dispatch in saved["explore"]["dispatches"].values():
        dispatch["phase"] = 0
        dispatch["endTicks"] = 0
    args.output.mkdir(parents=True, exist_ok=True)
    records = []

    def write(name, village, purpose):
        assert village["items"] == original["items"]
        assert village["heroGold"] == original["heroGold"] and village["heroGoldById"] == original["heroGoldById"]
        preferences = dict(source)
        preferences["home.homeentity.village"] = json.dumps(village, ensure_ascii=False, separators=(",", ":"))
        path = args.output / (name + "-preferences.json")
        assert not path.exists()
        path.write_text(json.dumps(preferences, ensure_ascii=False, indent=2), encoding="utf-8")
        record = {"path": str(path.resolve()), "sha256": hashlib.sha256(path.read_bytes()).hexdigest(),
            "source": str(args.source.resolve()), "sourceSha256": hashlib.sha256(args.source.read_bytes()).hexdigest(),
            "kind": "declared boundary derived from actual natural run", "purpose": purpose,
            "foodFishAndAllWalletsUnmodified": True, "diffs": differences(original, village)}
        path.with_name(name + "-origin.json").write_text(json.dumps(record, ensure_ascii=False, indent=2), encoding="utf-8")
        records.append(record)

    write("actual-income-repeat-isolated-clock", saved,
        "Real earned revenue85 and real produced food3; native Home phases suppress stale offline passive-event catch-up before formal Explore clock unloading. No economic edit.")
    poor = copy.deepcopy(saved)
    poor["buildings"]["60017"] = 11
    prototype = copy.deepcopy(poor["explore"]["dispatches"]["129"])
    prototype["heroId"] = 138
    prototype["dispatchId"] = "declared-owned138-poor-home"
    prototype["phase"] = 0
    prototype["stamina"] = 0
    prototype["endTicks"] = 0
    poor["explore"]["dispatches"]["138"] = prototype
    write("actual-owned138-wallet18-price22", poor,
        "Owned138 retains actually earned wallet18; declared level11 first-food final price22 and native deficient Home input must wait NoGold while real player/other wallets are sufficient. No coins/food/fish granted.")
    (args.output / "followup-input-index.json").write_text(json.dumps({"records": records,
        "unityCalls": 0, "completeSystemAccepted": False}, ensure_ascii=False, indent=2), encoding="utf-8")
    print(json.dumps({"inputs": len(records), "output": str(args.output.resolve()), "unityCalls": 0}))


if __name__ == "__main__":
    main()
