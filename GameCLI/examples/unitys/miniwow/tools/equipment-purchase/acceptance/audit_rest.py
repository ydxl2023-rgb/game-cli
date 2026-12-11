"""Read retained actual service/queue frames; never connects to Unity."""
import copy
import hashlib
import json
from pathlib import Path
from audit_trace import atomic_trade, economic_projection


def audit(run):
    paths = [run / name for name in ("rest-tax-priority-verdict.json",
        "rest-tax-real-frames.jsonl", "rest-tax-resumed-real-frames.jsonl")]
    verdict = json.loads(paths[0].read_text(encoding="utf-8"))
    before, paid = verdict["before"], verdict["after"]
    assert verdict["actualRestPaid"] and verdict["stillResting"]
    assert not verdict["taxSubmittedDuringRest"]
    expected = economic_projection(before)
    expected["heroGold"] -= 17
    expected["items"]["77111"] -= 1
    assert expected == economic_projection(paid)
    rows = [json.loads(line) for line in paths[2].read_text(encoding="utf-8").splitlines()]
    assert not any(row.get("samplerError") for row in rows)
    rows = [row for row in rows if row.get("homePresent")]
    assert all(b["frame"] > a["frame"] for a, b in zip(rows, rows[1:]))
    receipt = "declared-rest-attempt:125"
    active = [row for row in rows if row["services"]["innRestEndTicks"] > 0]
    assert len(active) > 2
    assert all(not row["economy"]["tax"]["entries"][receipt]["submitted"]
        and not row["actualOwnerFields"]["routes"]
        and not row["actualOwnerFields"]["tax"]["routes"]
        and economic_projection(row) == expected for row in active)
    done = next(row for row in rows if row["services"]["innRestEndTicks"] == 0)
    tax = next(row for row in rows if row["economy"]["tax"]["entries"][receipt]["submitted"])
    committed = next(row for row in rows if any(order["committed"] for order in row["purchases"]))
    assert done["frame"] < tax["frame"] < committed["frame"]
    tr = tax["actualOwnerFields"]["tax"]["routes"]["125"]
    cr = committed["actualOwnerFields"]["routes"]["125"]
    assert tr["receiptId"] == receipt and tr["purchaseId"] == cr["purchaseId"]
    assert tr["arrived"] and tr["arrivedSeconds"] >= .5
    assert cr["arrived"] and cr["arrivedSeconds"] >= .5
    entry = tax["economy"]["tax"]["entries"][receipt]
    assert (entry["gross"], entry["net"], entry["tax"]) == (90, 72, 18)
    assert tax["economy"]["tax"]["balance"] == paid["economy"]["tax"]["balance"] + 18
    assert tax["economy"]["tax"]["collections"] == paid["economy"]["tax"]["collections"]
    assert all(economic_projection(row) == expected for row in rows if row["frame"] < committed["frame"])
    after = economic_projection(committed)
    atomic_trade(expected, copy.deepcopy(after), 125, 2, 110001, 113)
    assert all(economic_projection(row) == after for row in rows if row["frame"] >= committed["frame"])
    retired = next(row for row in rows if row["frame"] > committed["frame"] and not row["purchases"])
    previous = next(row for row in rows if row["frame"] == retired["frame"] - 1)
    assert previous["actualOwnerFields"]["routes"]["125"]["arrivedSeconds"] + retired["deltaTime"] + .002 >= cr["arrivedSeconds"] + 2
    assert not rows[-1]["purchases"] and not rows[-1]["actualOwnerFields"]["routes"]
    assert all("125" not in view["fields"]["visuals"] and "125" not in view["fields"]["results"]
        for view in rows[-1]["purchaseViews"])
    return {"assertionsPassed": True, "scope": "declared receipt and aggregate overlap after actual paid Rest; not natural income",
        "sourceHashes": {path.name: hashlib.sha256(path.read_bytes()).hexdigest() for path in paths},
        "actualRestCharge": 17, "consumedOriginalMeal": 1, "activeRestSamples": len(active),
        "restCompletedFrame": done["frame"], "taxSubmittedFrame": tax["frame"],
        "taxClock": tr["arrivedSeconds"], "sameReceiptConservation": [90, 72, 18],
        "counterCommittedFrame": committed["frame"], "counterClock": cr["arrivedSeconds"],
        "actualSalePrice": 113, "heroWalletBefore": before["economy"]["heroGold"],
        "heroWalletAfter": after["heroGold"], "retiredFrame": retired["frame"],
        "naturalVisualCleanup": True}


if __name__ == "__main__":
    import sys
    run = Path(sys.argv[1])
    output = run / "independent-rest-queue-ledger-audit.json"
    assert not output.exists()
    result = audit(run)
    output.write_text(json.dumps(result, ensure_ascii=False, indent=2), encoding="utf-8")
    print(json.dumps(result, ensure_ascii=False))
