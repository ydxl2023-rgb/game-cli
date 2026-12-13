"""Offline reconciliation of concurrently committed inn payment in archived recruitment."""
import json
from pathlib import Path
import sys


def reconcile(before, after):
    old = before["recruit"]
    expected = {**old, "pendingCall": 0, "pendingCallNewHero": False,
                "pendingCallReceipt": "", "pendingCallRuleVersion": 0}
    assert old["pendingCall"] == 127 and old["pendingCallRuleVersion"] == 2 and old["pendingCallReceipt"]
    assert after["recruit"] == expected
    for key in ("heroReceipts", "growth", "heroGoldById", "healthPoints", "blacksmith"):
        assert before[key] == after[key], key
    if before["items"] == after["items"]:
        assert before["heroGold"] == after["heroGold"] and before["innRevenue"] == after["innRevenue"]
        return {"payment": None, "acknowledged": old["pendingCallReceipt"]}
    first = before["inn"]["visits"]["125"]
    last = after["inn"]["visits"]["125"]
    assert first["visitId"] == last["visitId"] and first["paidGold"] == first["productId"] == 0
    assert last["phase"] == 3 and last["heroId"] == 125 and last["productId"] == 77111
    assert last["endTicks"] - last["startTicks"] == 40_000_000
    assert before["heroGold"] - after["heroGold"] == after["innRevenue"] - before["innRevenue"] == last["paidGold"] == 17
    assert after["items"] == {**before["items"], "77111": before["items"]["77111"] - 1}
    return {"payment": last, "acknowledged": old["pendingCallReceipt"]}


if __name__ == "__main__":
    def read(suffix):
        path, = Path(sys.argv[1]).glob("*-" + suffix + ".json")
        return json.loads(path.read_bytes())["save"]

    print(json.dumps(reconcile(read("pending-actual"), read("legacy-acknowledged")), indent=2))
