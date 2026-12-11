"""Independently audit committed event counts, one-item yields and stamina in actual captured loop observations."""
import argparse
import hashlib
import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]


def audit(path, cross_restart=False):
    raw = path.read_bytes()
    frames = [json.loads(line) for line in raw.decode("utf-8-sig").splitlines() if line.strip()]
    assert len(frames) >= 2
    config_path = ROOT / "client/Assets/Data/Jsons/Excels/ExploreDispatchEventConfig.bytes"
    definitions = json.loads(config_path.read_text(encoding="utf-8-sig"))["data"]
    yields = {}
    for row in definitions.values():
        shape = (str(row["RewardItemID"]), row["RewardAmount"])
        key = str(row["EventType"])
        assert key not in yields or yields[key] == shape
        yields[key] = shape
    assert yields == {"4": ("77001", 1), "3": ("77011", 1), "2": ("76001", 1)}, (
        "Check the original event-type meanings and this batch's explicitly approved one-item yields.")
    horn_path = ROOT / "client/Assets/Data/Jsons/Excels/ExploreHornSettingConfig.bytes"
    horn_config = json.loads(horn_path.read_text(encoding="utf-8-sig"))["data"]["1"]
    assert horn_config["RefreshSeconds"] == 3600 and horn_config["RefreshAmount"] == 1
    assert horn_config["Capacity"] == 20 and horn_config["ResetUtcOffsetHours"] == 8
    interval = 3600 * 10_000_000
    clock_recoveries = []
    actual_events = 0
    actual_primary_stamina = 0
    phase_changes = []
    for before, after in zip(frames, frames[1:]):
        assert cross_restart or after["frame"] >= before["frame"]
        primary = str(before["heroId"])
        old_counts = before["explore"]["counts"]
        new_counts = after["explore"]["counts"]
        counts = {key: new_counts.get(key, 0) - old_counts.get(key, 0) for key in set(old_counts) | set(new_counts)}
        assert all(value >= 0 for value in counts.values())
        expected = {}
        for kind, count in counts.items():
            if not count:
                continue
            item, amount = yields[kind]
            expected[item] = expected.get(item, 0) + count * amount
        recovered_horns = after["items"].get("83008", 0) - before["items"].get("83008", 0)
        assert recovered_horns >= 0, "Paid assemblies or purchases need their own trace segment."
        if recovered_horns:
            previous_horn = before["explore"]["horn"]
            current_horn = after["explore"]["horn"]
            deadline = previous_horn["nextRefreshTicks"]
            assert deadline > 0 and after["utcTicks"] >= deadline
            due = 1 + (after["utcTicks"] - deadline) // interval
            assert recovered_horns == min(20 - before["items"].get("83008", 0), due)
            expected_deadline = 0 if after["items"]["83008"] == 20 else deadline + due * interval
            assert current_horn["nextRefreshTicks"] == expected_deadline
            assert current_horn["purchases"] == previous_horn["purchases"]
            expected["83008"] = recovered_horns
            clock_recoveries.append({"frame": after["frame"], "amount": recovered_horns,
                "previousDeadline": deadline, "nextDeadline": expected_deadline})
        for item in set(before["items"]) | set(after["items"]):
            assert after["items"].get(item, 0) - before["items"].get(item, 0) == expected.get(item, 0), (
                before["frame"], after["frame"], item)
        old_dispatch = before["explore"].get("dispatches", {})
        new_dispatch = after["explore"].get("dispatches", {})
        spent = 0
        primary_spent = 0
        for hero, previous in old_dispatch.items():
            current = new_dispatch[hero]
            used = previous["stamina"] - current["stamina"]
            assert used >= 0, "Meal or fixture boundary must have a separate trace segment."
            spent += used
            if hero == primary:
                primary_spent = used * 100 // current["staminaCapacity"]
            if current["phase"] != previous["phase"]:
                phase_changes.append({"hero": hero, "from": previous["phase"], "to": current["phase"],
                    "frame": after["frame"]})
        assert spent == sum(counts.values())
        assert after["energyPercent"] == max(0, before["energyPercent"] - primary_spent)
        assert before["blacksmith"] == after["blacksmith"]
        assert before["receipts"] == after["receipts"]
        assert before["buildings"] == after["buildings"]
        actual_events += sum(counts.values())
        actual_primary_stamina += primary_spent
    assert actual_events > 0
    return {"trace": str(path), "sha256": hashlib.sha256(raw).hexdigest(),
        "configurationSha256": hashlib.sha256(config_path.read_bytes()).hexdigest(),
        "hornConfigurationSha256": hashlib.sha256(horn_path.read_bytes()).hexdigest(),
        "observations": len(frames), "committedEvents": actual_events,
        "primaryEnergyConsumed": actual_primary_stamina, "phaseChanges": phase_changes,
        "independentlyVerifiedHornRecoveries": clock_recoveries,
        "countYieldStaminaCorrelationPassed": True,
        "explicitCrossRestartObservation": cross_restart,
        "scope": "Captured actual committed state only; movement, animation and exact commit process require raw frame trace/media.",
        "productAcceptancePassed": False}


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("trace", type=Path)
    parser.add_argument("--output", type=Path)
    parser.add_argument("--cross-restart", action="store_true")
    args = parser.parse_args()
    result = audit(args.trace, cross_restart=args.cross_restart)
    if args.output:
        args.output.write_text(json.dumps(result, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    print(json.dumps(result, ensure_ascii=False))
