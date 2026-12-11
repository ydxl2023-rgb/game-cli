"""Reconcile final natural ledgers with all formally supported diners.

Newly supported138 may add real payments/completions; the mandatory main and
129/133 loops remain minimum requirements, not hard-coded global meal totals.

R03 permits a real new departure in the same frame as recovery, so a changed
dispatchId is accepted only with the existing seed/capacity and Departing power.
This is evidence auditing, not a product test, timer or state mutation.
"""
import argparse
from collections import Counter
import hashlib
import json
import math
from pathlib import Path


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("folder", type=Path)
    args = parser.parse_args()
    trace = args.folder / "actual-inn-world-frames.jsonl"
    rows = [json.loads(line) for line in trace.read_text(encoding="utf-8").splitlines()]
    rows = [row for row in rows if row.get("present")]
    first, last = rows[0], rows[-1]
    failures, payments, completions = [], [], []
    seen_paid = set()
    events = Counter()
    recipes = Counter()
    owners = {}
    transitions = {}

    def equal(label, expected, actual, index):
        if expected != actual:
            failures.append({"row": index, "label": label, "expected": expected, "actual": actual})

    for index, current in enumerate(rows):
        for visit in current["visits"]:
            owners[visit["visitId"]] = visit["heroId"]
            history = transitions.setdefault(visit["visitId"], [])
            if not history or history[-1]["phase"] != visit["phase"]:
                actor = next(value for value in current["actors"] if value["heroId"] == visit["heroId"])
                history.append({"row": index, "frame": current["frame"],
                    "seconds": current["realtime"] - first["realtime"], "phase": visit["phase"],
                    "visit": visit, "position": actor["position"], "shapes": actor["shapes"]})
        if not index:
            continue
        previous = rows[index - 1]
        paid = [visit for visit in current["visits"] if visit["startTicks"] > 0 and visit["visitId"] not in seen_paid]
        debits = Counter()
        for visit in paid:
            seen_paid.add(visit["visitId"])
            identity = visit["heroId"]
            debits[identity] += 17
            actor = next(value for value in current["actors"] if value["heroId"] == identity)
            distance = math.hypot(actor["position"][0] + 19.59, actor["position"][2] + 5.33)
            equal("actual RestPoint payment XZ distance within0.2", True, distance <= .2, index)
            equal("original level1 service4seconds", 40000000, visit["endTicks"] - visit["startTicks"], index)
            payments.append({"row": index, "frame": current["frame"], "seconds": current["realtime"] - first["realtime"],
                "visitId": visit["visitId"], "heroId": identity, "price": 17, "position": actor["position"],
                "startTicks": visit["startTicks"], "endTicks": visit["endTicks"]})
        for identity in set(current["heroGoldById"]) | {str(current["heroId"])}:
            wallet = lambda state: state["heroGold"] if int(identity) == state["heroId"] else state["heroGoldById"][identity]
            equal("personal wallet " + identity, -debits[int(identity)], wallet(current) - wallet(previous), index)
        old_receipts = set(previous["inn"]["mealReceipts"])
        new_receipts = set(current["inn"]["mealReceipts"])
        equal("meal receipts retained", True, old_receipts <= new_receipts, index)
        equal("completed-only meal counter", len(new_receipts - old_receipts), current["innMeals"] - previous["innMeals"], index)
        for key in new_receipts - old_receipts:
            identity = owners[key]
            visit = next(value for value in current["visits"] if value["visitId"] == key)
            equal("completion after frozen UTC deadline", True, current["utcTicks"] >= visit["endTicks"], index)
            before = previous["explore"]["dispatches"][str(identity)]
            after = current["explore"]["dispatches"][str(identity)]
            equal("recovery retained native capacity", before["staminaCapacity"], after["staminaCapacity"], index)
            equal("recovery/new departure retained seed", before["seed"], after["seed"], index)
            if identity == current["heroId"]:
                equal("primary percentage at recovery", 100, current["energyPercent"], index)
            else:
                equal("nonprimary native value at recovery", 5, after["stamina"], index)
            changed = before["dispatchId"] != after["dispatchId"]
            if changed:
                equal("same-frame original new departure", 1, after["phase"], index)
            completions.append({"row": index, "frame": current["frame"], "heroId": identity, "visitId": key,
                "sameFrameRealNewDeparture": changed, "beforeDispatchId": before["dispatchId"],
                "afterDispatchId": after["dispatchId"], "seedUnmodified": before["seed"] == after["seed"]})
        collections = sum(current["inn"]["collectionReceipts"].values()) - sum(previous["inn"]["collectionReceipts"].values())
        equal("income less actual collection", sum(debits.values()) - collections, current["innRevenue"] - previous["innRevenue"], index)
        batches = current["innCrafts"] - previous["innCrafts"]
        recipes["77111"] += batches
        equal("product-only cumulative production", batches, current["inn"]["crafts"].get("77111", 0)
            - previous["inn"]["crafts"].get("77111", 0), index)
        delta = {key: current["explore"]["counts"].get(key, 0) - previous["explore"]["counts"].get(key, 0)
            for key in current["explore"]["counts"]}
        events.update({key: value for key, value in delta.items() if value})
        expected = Counter({"77011": delta.get("3", 0) - batches, "77001": delta.get("4", 0),
            "76001": delta.get("2", 0), "77111": batches - len(paid), "70001": collections})
        for item in set(current["items"]) | set(previous["items"]):
            equal("inventory " + item, expected[item], current["items"].get(item, 0) - previous["items"].get(item, 0), index)
    equal("actual manual production batches", 8, recipes["77111"], len(rows) - 1)
    equal("every sampled actual payment completes by scope end", len(payments), len(completions), len(rows) - 1)
    payment_counts = Counter(row["heroId"] for row in payments)
    completion_counts = Counter(row["heroId"] for row in completions)
    for identity, minimum in {125: 1, 129: 2, 133: 2}.items():
        equal("mandatory actual paid loop minimum " + str(identity), True,
            payment_counts[identity] >= minimum and completion_counts[identity] >= minimum, len(rows) - 1)
    equal("all paid owners retain actual current ownership", True,
        set(payment_counts) <= set(int(identity) for identity in first["heroGoldById"]) | {first["heroId"]}, len(rows) - 1)
    result = {"naturalLedgerPassed": not failures, "completeSystemAccepted": False, "failures": failures,
        "trace": str(trace.resolve()), "sha256": hashlib.sha256(trace.read_bytes()).hexdigest(),
        "samples": len(rows), "durationSeconds": last["realtime"] - first["realtime"],
        "payments": payments, "completions": completions, "events": dict(events), "recipes": dict(recipes),
        "transitions": transitions, "initial": first, "final": last,
        "limit": "Sampled-state reconciliation plus actual source review; UI/other-boundary/whole-system signoff remains separate."}
    destination = args.folder / "independent-final-supported-natural-ledger.json"
    destination.write_text(json.dumps(result, ensure_ascii=False, indent=2), encoding="utf-8")
    print(json.dumps({"passed": not failures, "failures": failures, "output": str(destination), "samples": len(rows)}))
    raise SystemExit(0 if not failures else 1)


if __name__ == "__main__":
    main()
