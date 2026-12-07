"""Audit retained original-model display and order contention data without Unity."""
import hashlib
import json
import math
from pathlib import Path
from audit_trace import economic_projection


def audit(run):
    trace = run / "model-hide-real-frames.jsonl"
    records = [json.loads(line) for line in trace.read_text(encoding="utf-8").splitlines()]
    assert not any(row.get("samplerError") for row in records)
    rows = [row for row in records if row.get("homePresent")]
    assert len(rows) > 3 and all(b["frame"] > a["frame"] for a, b in zip(rows, rows[1:]))
    baseline = economic_projection(rows[0])
    assert all(economic_projection(row) == baseline for row in rows)
    assert all(not order["committed"] for row in rows for order in row["purchases"])
    hidden = []
    for row in rows:
        for shape in row["shapes"]:
            if shape.get("boundActor") == 10 and not shape.get("modelActive"):
                actor = next(actor for actor in row["actors"] if actor["actorId"] == 10)
                assert shape["shapeEnabled"] and shape["active"]
                assert actor["position"] == shape["position"]
                hidden.append((row, actor, shape))
    assert len(hidden) > 2
    distance = math.dist(hidden[0][1]["position"], hidden[-1][1]["position"])
    assert distance > .2
    restored = next(row for row in rows if row["frame"] > hidden[-1][0]["frame"]
        and any(shape.get("boundActor") == 10 and shape.get("modelActive") for shape in row["shapes"]))
    shape = next(shape for shape in restored["shapes"] if shape.get("boundActor") == 10)
    actor = next(actor for actor in restored["actors"] if actor["actorId"] == 10)
    assert actor["position"] == shape["position"]
    old = json.loads((run / "declared-retired-A-new-B-and-invalid-arrival-candidates.json").read_text())
    rejections = json.loads((run / "declared-same-hero-and-same-instance-contention-rejections.json").read_text())
    assert len(rejections) == 3 and all(row["result"] == 92130116
        and len(row["orders"]) == 1 and row["orders"][0] == old["old"] for row in rejections)
    assert old["cancelled"] and old["accepted"] == 0 and old["old"]["purchaseId"] != old["newer"]["purchaseId"]
    assert old["oldCompletion"] == old["expectedOldCompletion"] and not old["oldMark"] and not old["oldCancel"]
    assert old["insufficient"] == old["expectedInsufficient"] and old["noGoldCandidateEqual"]
    assert old["unavailable"] == old["expectedUnavailable"] and old["noShelfCandidateEqual"] and old["liveDurableEqual"]
    stale = json.loads((run / "retired-A-rejected-after-actual-new-B-route.json").read_text())
    assert stale["result"] == stale["expected"] and stale["durableEqual"] and stale["currentOrdersEqual"]
    assert any(row["actualOwnerFields"]["routes"].get("139", {}).get("purchaseId") == old["newer"]["purchaseId"] for row in rows)
    assert not rows[-1]["purchases"] and not (rows[-1]["actualOwnerFields"] or {}).get("routes")
    return {"assertionsPassed": True, "traceSha256": hashlib.sha256(trace.read_bytes()).hexdigest(),
        "realHomeSamples": len(rows), "modelHiddenSamples": len(hidden),
        "hiddenFirstFrame": hidden[0][0]["frame"], "hiddenLastFrame": hidden[-1][0]["frame"],
        "actualHiddenTravelDistance": distance, "modelRestoredFrame": restored["frame"],
        "displayOnlyChildDisabled": True, "wholeShapeDisabledClaimed": False,
        "saleRepeated": False, "retiredA": old["old"]["purchaseId"], "newB": old["newer"]["purchaseId"],
        "scope": "actual UI original A plus declared aggregate competition, actual negative settlement on detached candidates"}


if __name__ == "__main__":
    import sys
    run = Path(sys.argv[1])
    output = run / "independent-display-and-order-audit.json"
    assert not output.exists()
    result = audit(run)
    output.write_text(json.dumps(result, ensure_ascii=False, indent=2), encoding="utf-8")
    print(json.dumps(result, ensure_ascii=False))
