"""Independently audit observed world-return/tax/counter ordering and exact receipt clocks."""
import argparse
import hashlib
import json
import math
from pathlib import Path


def audit(path, hero, actor_id, mode):
    raw = path.read_bytes()
    records = [json.loads(line) for line in raw.decode("utf-8-sig").splitlines() if line.strip()]
    assert not any(row.get("samplerError") for row in records)
    rows = [row for row in records if row.get("homePresent")]
    assert len(rows) >= 5
    key = str(hero)
    actor_key = str(actor_id)
    route = lambda row: row["actualOwnerFields"]["routes"].get(key)
    taxroute = lambda row: row["actualOwnerFields"]["tax"]["routes"].get(key)
    dispatch = lambda row: (row.get("dispatches") or {}).get(key)
    orders = [(index, value) for index, row in enumerate(rows) for value in row["purchases"] if value["heroId"] == hero]
    assert orders, "No actual purchase accepted."
    identity = orders[0][1]["purchaseId"]
    assert all(value["purchaseId"] == identity for _, value in orders)
    accepted = orders[0][0]
    entries = [value for value in rows[0]["economy"]["tax"]["entries"].values() if value["heroId"] == hero]
    assert len(entries) == 1 and not entries[0]["submitted"]
    receipt = entries[0]["receiptId"]
    entry = lambda row: row["economy"]["tax"]["entries"][receipt]
    submitted = next(index for index, row in enumerate(rows) if entry(row)["submitted"])
    actual_tax = taxroute(rows[submitted])
    assert actual_tax and actual_tax["receiptId"] == receipt and actual_tax["arrived"]
    assert actual_tax["arrivedSeconds"] >= .5
    assert all(not route(row) for row in rows[:submitted]), "Counter route stole a still-unsubmitted tax owner."
    counter = next(index for index, row in enumerate(rows) if route(row))
    assert counter > submitted and not taxroute(rows[counter])
    immutable_receipt = {name: value for name, value in entries[0].items() if name != "submitted"}
    assert all({name: value for name, value in entry(row).items() if name != "submitted"} == immutable_receipt for row in rows)
    assert immutable_receipt["gross"] == immutable_receipt["net"] + immutable_receipt["tax"]
    collections = rows[0]["economy"]["tax"]["collections"]
    collection_receipts = rows[0]["economy"]["tax"]["collectionReceipts"]
    for previous, current in zip(rows, rows[1:]):
        old = previous["economy"]["tax"]
        new = current["economy"]["tax"]
        delivered = sum(value["tax"] for identity, value in new["entries"].items()
            if value["submitted"] and not old["entries"][identity]["submitted"])
        assert new["balance"] == old["balance"] + delivered
        assert new["collections"] == collections and new["collectionReceipts"] == collection_receipts
    result = {"trace": str(path.resolve()), "sha256": hashlib.sha256(raw).hexdigest(), "mode": mode,
        "hero": hero, "actor": actor_id, "purchaseId": identity, "receiptId": receipt,
        "acceptedFrame": rows[accepted]["frame"], "taxSubmittedFrame": rows[submitted]["frame"],
        "actualTaxSecondsAtSubmission": actual_tax["arrivedSeconds"], "counterStartedFrame": rows[counter]["frame"],
        "receiptGrossNetTax": [immutable_receipt[name] for name in ("gross", "net", "tax")],
        "scope": "Declared boundary queues/receipts only; no natural income/chapter certification.",
        "productAcceptancePassed": False}
    if mode in ("returning", "recalling"):
        phase = 5 if mode == "returning" else 7
        intents = [(index, row) for index, row in enumerate(rows) if dispatch(row) and dispatch(row)["phase"] == phase]
        moving = [(index, row) for index, row in intents
                  if any(actor["actorId"] == actor_id and actor["phase"] == "Moving" for actor in row["actors"])]
        assert moving
        ids = {dispatch(row)["dispatchId"] for _, row in moving}
        assert len(ids) == 1, "Return was replaced by a new dispatch identity."
        endpoints = set()
        for _, row in moving:
            actual_actor = next(actor for actor in row["actors"] if actor["actorId"] == actor_id)
            world = row["actualDispatchRoutes"].get(actor_key)
            assert world and world["dispatchId"] in ids and world["phase"] == ("Returning" if phase == 5 else "Recalling")
            destination = actual_actor["route"][-1]
            endpoints.add(tuple(destination))
            assert abs(destination[0] - -30.78) <= 2.501 and abs(destination[2] - 7.68) <= 2.501
        assert len(endpoints) == 1, "Transfer offset was rerolled while the same return route was active."
        for (ia, previous), (ib, current) in zip(moving, moving[1:]):
            if ib != ia + 1:
                continue
            a = next(actor for actor in previous["actors"] if actor["actorId"] == actor_id)
            b = next(actor for actor in current["actors"] if actor["actorId"] == actor_id)
            speed = 9.6 if phase == 5 else 11.2
            assert math.dist(a["position"], b["position"]) <= speed * (current["gameTime"] - previous["gameTime"]) + .1, (
                "Late extra warp/jump inside a real installed world route.", previous["frame"], current["frame"])
        if mode == "returning":
            assert any(index < accepted for index, _ in moving) and any(index >= accepted for index, _ in moving)
            assert not any(dispatch(row) and dispatch(row)["phase"] == 7 for row in rows)
        else:
            assert dispatch(rows[0])["phase"] == 3
            assert len({dispatch(row)["stamina"] for row in rows if dispatch(row)}) == 1
            assert all(row["exploreCounts"] == rows[0]["exploreCounts"] for row in rows), (
                "Interrupted event was counted complete; classify any other actual hero producer before signing.")
        result.update({"originalTransferEndpoint": list(next(iter(endpoints))),
                       "stableWorldDispatchId": next(iter(ids)), "worldSamples": len(moving),
                       "nonmovingDispatchIntentSamples": len(intents) - len(moving)})
    if mode == "tax-force":
        before = [taxroute(row) for row in rows[:accepted] if taxroute(row)]
        assert any(value["arrived"] and .3 <= value["arrivedSeconds"] < .5 and not value.get("purchaseId") for value in before)
        upgraded = [(index, taxroute(row)) for index, row in enumerate(rows)
                    if taxroute(row) and taxroute(row).get("purchaseId") == identity]
        assert upgraded and upgraded[0][1]["arrivedSeconds"] == 0 and not upgraded[0][1]["arrived"]
        assert not any(taxroute(row) and taxroute(row).get("purchaseId") not in (None, identity) for row in rows)
        clocks = [value["arrivedSeconds"] for _, value in upgraded]
        assert all(b >= a for a, b in zip(clocks, clocks[1:])), "New tax clock reset repeatedly instead of once."
        first_arrival = next(value for _, value in upgraded if value["arrived"])
        assert first_arrival["arrivedSeconds"] == 0, "Arrival frame incorrectly counted its preceding elapsed time."
        result["forceReentryFrame"] = rows[upgraded[0][0]]["frame"]
        result["newTaxClockStartedAtZero"] = True
    result["assertionsPassed"] = True
    return result


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--trace", type=Path, required=True)
    parser.add_argument("--hero", type=int, default=133)
    parser.add_argument("--actor", type=int, default=7)
    parser.add_argument("--mode", choices=("returning", "recalling", "tax-force"), required=True)
    parser.add_argument("--output", type=Path, required=True)
    args = parser.parse_args()
    assert not args.output.exists()
    value = audit(args.trace, args.hero, args.actor, args.mode)
    args.output.write_text(json.dumps(value, ensure_ascii=False, indent=2), encoding="utf-8")
    print(json.dumps(value, ensure_ascii=False))
