"""Read-only independent conservation/identity audit of the frozen early01 run."""
import argparse
from collections import Counter
import hashlib
import json
from pathlib import Path


def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def audit(folder):
    trace = folder / "actual-inn-world-frames.jsonl"
    rows = [json.loads(line) for line in trace.read_text(encoding="utf-8").splitlines()]
    first, last = rows[0], rows[-1]
    visits = {}
    payments = []
    recoveries = []
    events = Counter()
    collections = 0
    crafts = 0
    meal_receipts = set()
    assert len(rows) == 778
    for index, current in enumerate(rows):
        for visit in current["visits"]:
            key = visit["visitId"]
            history = visits.setdefault(key, [])
            if not history or history[-1]["phase"] != visit["phase"]:
                actor = next(actor for actor in current["actors"] if actor["heroId"] == visit["heroId"])
                history.append({"row": index, "frame": current["frame"],
                    "seconds": current["realtime"] - first["realtime"], "phase": visit["phase"],
                    "position": actor["position"], "shapes": actor["shapes"],
                    "visit": visit, "dispatch": current["explore"]["dispatches"][str(visit["heroId"])],
                    "energyPercent": current["energyPercent"]})
        if not index:
            continue
        previous = rows[index - 1]
        new_paid = [visit for visit in current["visits"] if visit["startTicks"] > 0
            and not any(paid["visitId"] == visit["visitId"] for paid in payments)]
        assert len(new_paid) <= 1, "Audit requires unambiguous sampled payment transitions."
        for visit in new_paid:
            identity = visit["heroId"]
            previous_visit = next(value for value in previous["visits"] if value["visitId"] == visit["visitId"])
            assert previous_visit["startTicks"] == 0 and previous_visit["phase"] == "GoingToRest"
            assert visit["phase"] == "Dining"
            assert visit["endTicks"] - visit["startTicks"] == 40000000
            actor = next(value for value in current["actors"] if value["heroId"] == identity)
            assert abs(actor["position"][0] + 19.59) < .001 and abs(actor["position"][2] + 5.33) < .001
            wallet = lambda state: state["heroGold"] if identity == state["heroId"] else state["heroGoldById"][str(identity)]
            assert wallet(current) == wallet(previous) - 17
            assert current["items"]["77111"] == previous["items"]["77111"] - 1
            assert current["innRevenue"] == previous["innRevenue"] + 17
            for hero in current["heroGoldById"]:
                if int(hero) != identity:
                    assert current["heroGoldById"][hero] == previous["heroGoldById"][hero]
            if identity != current["heroId"]:
                assert current["heroGold"] == previous["heroGold"]
            payments.append({"visitId": visit["visitId"], "heroId": identity, "row": index,
                "seconds": current["realtime"] - first["realtime"], "frame": current["frame"],
                "startTicks": visit["startTicks"], "endTicks": visit["endTicks"], "price": 17,
                "position": actor["position"], "walletBefore": wallet(previous), "walletAfter": wallet(current)})
        new_receipts = set(current["inn"]["mealReceipts"]) - meal_receipts
        for key in new_receipts:
            visit = next(value for value in current["visits"] if value["visitId"] == key)
            assert current["utcTicks"] >= visit["endTicks"]
            identity = str(visit["heroId"])
            before = previous["explore"]["dispatches"][identity]
            after = current["explore"]["dispatches"][identity]
            assert before["dispatchId"] == after["dispatchId"], "Recovery must not rebuild dispatch."
            if visit["heroId"] == current["heroId"]:
                assert previous["energyPercent"] == 0 and current["energyPercent"] == 100
            else:
                assert before["stamina"] == 0 and after["stamina"] == 5
            recoveries.append({"visitId": key, "heroId": visit["heroId"], "row": index,
                "dispatchId": after["dispatchId"], "seconds": current["realtime"] - first["realtime"]})
        assert meal_receipts <= set(current["inn"]["mealReceipts"])
        meal_receipts = set(current["inn"]["mealReceipts"])
        craft_delta = current["innCrafts"] - previous["innCrafts"]
        assert craft_delta in [0, 1]
        crafts += craft_delta
        revenue_delta = current["innRevenue"] - previous["innRevenue"]
        if revenue_delta < 0:
            assert revenue_delta == -51
            assert current["items"]["70001"] - previous["items"]["70001"] == 51
            collections += 51
        event_delta = {key: current["explore"]["counts"].get(key, 0) - previous["explore"]["counts"].get(key, 0)
            for key in current["explore"]["counts"]}
        events.update({key: value for key, value in event_delta.items() if value})
        expected = Counter({"77011": event_delta.get("3", 0) - craft_delta,
            "77001": event_delta.get("4", 0), "76001": event_delta.get("2", 0),
            "77111": craft_delta - len(new_paid), "70001": max(-revenue_delta, 0)})
        for item in set(previous["items"]) | set(current["items"]):
            assert current["items"].get(item, 0) - previous["items"].get(item, 0) == expected[item], (index, item)
    assert crafts == 8 and len(payments) == len(recoveries) == len(meal_receipts) == 5
    assert events == {"4": 6, "3": 6, "2": 3}
    assert collections == 51 and last["innRevenue"] == 85
    for identity in [129, 133]:
        owned = [key for key, history in visits.items() if history[0]["visit"]["heroId"] == identity]
        assert len(owned) == 2
        for key in owned:
            phases = [entry["phase"] for entry in visits[key]]
            assert phases[0] == "GoingToWait" and phases[-1] == "Complete"
            assert all(phase in phases for phase in ["GoingToRest", "Dining", "Leaving"])
        dispatch = last["explore"]["dispatches"][str(identity)]
        assert dispatch["phase"] == 1 and dispatch["stamina"] == 5
    result = {"acceptedEarlyScope": True, "completeSystemAccepted": False, "trace": str(trace.resolve()),
        "sha256": sha(trace), "samples": len(rows), "durationSeconds": last["realtime"] - first["realtime"],
        "productionBatches": crafts, "explorationEvents": dict(events), "collectedRevenue": collections,
        "payments": payments, "recoveries": recoveries, "visitTransitions": visits,
        "limits": ["early01 only; new UI not present", "R03 action-delay defect remains in this candidate",
            "sampling is observational; transaction implementation requires final code review",
            "not full main-chain/UI/code acceptance", "no capacity/high-level/auto/restart/legacy boundary signoff"]}
    destination = folder / "early-trace-independent-audit.json"
    destination.write_text(json.dumps(result, ensure_ascii=False, indent=2), encoding="utf-8")
    print(json.dumps({"result": str(destination), "sha256": sha(destination), "samples": len(rows),
        "payments": len(payments), "explorationEvents": sum(events.values())}, ensure_ascii=False))


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("folder", type=Path)
    audit(parser.parse_args().folder)
