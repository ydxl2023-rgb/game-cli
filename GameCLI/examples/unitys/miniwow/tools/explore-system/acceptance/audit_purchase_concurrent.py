"""Read-only attribution of real purchase frames with still-running exploration.

Requires the compiler's archived completeVillage field in each original frame.
No frames or inventory fields are removed, normalized or rewritten for an audit.
An unobserved receipt source is incomplete evidence, never an assumed +1.
"""
from collections import Counter
import copy
import hashlib
import json


class IncompleteEvidence(RuntimeError):
    pass


def economic(saved):
    return copy.deepcopy({key: saved[key] for key in ["heroId", "heroGold", "heroGoldById", "items", "blacksmith"]})


def debit(state, hero, amount):
    if hero == state["heroId"]:
        state["heroGold"] -= amount
    else:
        state["heroGoldById"][str(hero)] -= amount


def source_events(before, after, definitions, known):
    for dispatch in (before["explore"].get("dispatches") or {}).values():
        if dispatch["phase"] in [2, 3] and dispatch["sequence"] > 0:
            key = dispatch["dispatchId"] + ":" + str(dispatch["sequence"])
            prior = known.get(key)
            if prior is not None:
                for field in ["heroId", "areaId", "eventId", "pendingStamina", "hunting"]:
                    assert prior[field] == dispatch[field], ("frozen source changed", key, field)
            known[key] = copy.deepcopy(dispatch)
    old, new = set(before["explore"]["eventReceipts"]), set(after["explore"]["eventReceipts"])
    assert old <= new, "A committed exploration receipt disappeared."
    items, counts, receipts = Counter(), Counter(), []
    for receipt in sorted(new - old):
        if receipt not in known:
            raise IncompleteEvidence("No actual accepted Moving/Executing source for " + receipt)
        source = known[receipt]
        definition = definitions[str(source["eventId"])]
        assert definition["AreaID"] == source["areaId"]
        if definition["RewardItemID"]:
            assert definition["RewardAmount"] == 1
            items[str(definition["RewardItemID"])] += definition["RewardAmount"]
        else:
            assert definition["RewardAmount"] == 0 and definition["EventType"] == 1
            assert source["hunting"]["receiptId"] == receipt
        counts[str(definition["EventType"])] += 1
        receipts.append({"receiptId": receipt, "heroId": source["heroId"], "eventId": source["eventId"],
            "capturedPhase": source["phase"], "configuredItem": definition["RewardItemID"],
            "configuredAmount": definition["RewardAmount"]})
    for key in set(before["explore"]["counts"]) | set(after["explore"]["counts"]) | set(counts):
        assert after["explore"]["counts"].get(key, 0) - before["explore"]["counts"].get(key, 0) == counts[key]
    return items, receipts


def service_payments(before, after, expected):
    payments = []
    for owner, revenue in [("hospital", "hospitalRevenue"), ("inn", "innRevenue")]:
        total = 0
        for hero, visit in after[owner]["visits"].items():
            previous = before[owner]["visits"].get(hero)
            if visit["paidGold"] > 0 and (not previous or previous["visitId"] != visit["visitId"]
                    or previous["paidGold"] == 0):
                assert visit["phase"] in [3, 4, 5] and visit["productId"] > 0
                assert visit["startTicks"] > 0 and visit["endTicks"] >= visit["startTicks"]
                debit(expected, visit["heroId"], visit["paidGold"])
                product = str(visit["productId"])
                expected["items"][product] = expected["items"].get(product, 0) - 1
                total += visit["paidGold"]
                payments.append({"owner": owner, "visitId": visit["visitId"], "heroId": visit["heroId"],
                    "productId": visit["productId"], "paidGold": visit["paidGold"]})
        # This purchase scope performs no collection pointer or production. A
        # collection/craft overlap needs its own actual receipt, never a waiver.
        if before[owner]["crafts"] != after[owner]["crafts"]:
            raise IncompleteEvidence("Production overlapped the purchase scope: " + owner)
        if before[owner].get("collectionReceipts") != after[owner].get("collectionReceipts"):
            raise IncompleteEvidence("Collection overlapped the purchase scope: " + owner)
        assert after[revenue] - before[revenue] == total, (owner, "revenue differs from actual new paid visits")
    if before["tax"] != after["tax"]:
        raise IncompleteEvidence("Tax changed; an actual tax transaction attribution is required.")
    return payments


def apply_trade(expected, purchase, actual_after):
    forge = expected["blacksmith"]
    instance, hero, recipe = purchase["equipmentId"], purchase["heroId"], purchase["recipeId"]
    reserved = next((row for row in forge["shelf"] if row["id"] == instance), None)
    assert reserved and reserved["recipeId"] == recipe
    identities_before = {row["id"]: row["recipeId"] for row in forge["shelf"] + list(forge["equipped"].values())}
    forge["shelf"].remove(reserved)
    old = forge["equipped"].get(str(hero))
    if old:
        forge["shelf"].append(old)
    forge["equipped"][str(hero)] = reserved
    forge["sold"][str(recipe)] = forge["sold"].get(str(recipe), 0) + 1
    forge["revenue"] += purchase["price"]
    debit(expected, hero, purchase["price"])
    actual_forge = actual_after["blacksmith"]
    identities_after = {row["id"]: row["recipeId"]
        for row in actual_forge["shelf"] + list(actual_forge["equipped"].values())}
    assert identities_before == identities_after, "Equipment was lost, recreated or duplicated."


def audit(trace, definitions, hero, instance, recipe, price, original_auditor):
    raw = trace.read_bytes()
    records = [json.loads(line) for line in raw.decode("utf-8-sig").splitlines() if line.strip()]
    assert not any(row.get("samplerError") for row in records)
    frames = [row for row in records if row.get("homePresent")]
    assert len(frames) >= 3 and all("completeVillage" in row for row in frames)
    assert all(b["frame"] > a["frame"] and b["gameTime"] >= a["gameTime"] for a, b in zip(frames, frames[1:]))
    assert all(row["ownerContractRead"] and row["purchaseContractRead"] for row in frames)
    candidates = [(i, order) for i, row in enumerate(frames) for order in row["purchases"]
        if order["heroId"] == hero and order["equipmentId"] == instance and order["recipeId"] == recipe]
    assert candidates and candidates[0][0] > 0
    identity = candidates[0][1]["purchaseId"]
    assert all(order["purchaseId"] == identity and order["price"] == price for _, order in candidates)
    assert not candidates[0][1]["committed"]
    known, transactions, commits = {}, [], []
    for previous, current in zip(frames, frames[1:]):
        a, b = previous["completeVillage"], current["completeVillage"]
        # Every original inventory/wallet/forge value remains part of the proof.
        assert economic(a) == original_auditor.economic_projection(previous)
        assert economic(b) == original_auditor.economic_projection(current)
        expected = economic(a)
        items, receipts = source_events(a, b, definitions, known)
        for item, amount in items.items():
            expected["items"][item] = expected["items"].get(item, 0) + amount
        payments = service_payments(a, b, expected)
        before_orders = {order["purchaseId"]: order for order in previous["purchases"]}
        new_commits = [order for order in current["purchases"] if order["committed"]
            and not before_orders.get(order["purchaseId"], {}).get("committed")]
        for purchase in new_commits:
            assert purchase["purchaseId"] == identity, "Another trade needs its own explicit source scope."
            apply_trade(expected, purchase, b)
            commits.append(current)
        actual = economic(b)
        for value in [expected, actual]:
            value["blacksmith"]["shelf"].sort(key=lambda row: row["id"])
        assert expected == actual, ("Unattributed complete economic change", current["frame"])
        transactions.append({"frame": current["frame"], "eventReceipts": receipts,
            "servicePayments": payments, "tradeCommits": [order["purchaseId"] for order in new_commits]})
    assert len(commits) == 1
    commit = commits[0]
    route = original_auditor.route(commit, hero)
    assert route and route["purchaseId"] == identity and route["arrived"] and route["arrivedSeconds"] + 1e-6 >= .5
    arrived = [i for i, row in enumerate(frames) if original_auditor.route(row, hero)
        and original_auditor.route(row, hero).get("purchaseId") == identity
        and original_auditor.route(row, hero).get("arrived")]
    assert arrived and any(frames[i]["frame"] < commit["frame"]
        and original_auditor.route(frames[i], hero)["arrivedSeconds"] < .5 for i in arrived)
    arrival = frames[arrived[0]]
    arrival_route = original_auditor.route(arrival, hero)
    actor = next(row for row in arrival["actors"] if row["actorId"] == arrival_route["actorId"])
    assert actor["phase"] == "Waiting" and arrival["counterPoints"]
    assert sum((a-b)**2 for a, b in zip(actor["position"], arrival_route["destination"])) < .040001
    walking = [row for row in frames[candidates[0][0]:arrived[0]] if original_auditor.route(row, hero)
        and not original_auditor.route(row, hero)["arrived"]]
    assert any(actor_row.get("route") and actor_row["phase"] != "Waiting"
        and sum((a-b)**2 for a,b in zip(actor_row["position"], actor["position"])) > .0004
        for row in walking for actor_row in row["actors"] if actor_row["actorId"] == actor["actorId"])
    retired = next(i for i, row in enumerate(frames) if row["frame"] > commit["frame"]
        and original_auditor.order(row, identity) is None)
    last_route = original_auditor.route(frames[retired-1], hero)
    assert last_route and last_route["arrivedSeconds"] + frames[retired]["deltaTime"] + .002 >= 2.5
    assert original_auditor.order(frames[-1], identity) is None and original_auditor.route(frames[-1], hero) is None
    assert frames[-1]["purchaseViews"] and all(str(hero) not in view["fields"]["visuals"]
        and str(hero) not in view["fields"]["results"] for view in frames[-1]["purchaseViews"])
    return {"trace": str(trace.resolve()), "sha256": hashlib.sha256(raw).hexdigest(), "samples": len(frames),
        "purchaseId": identity, "commitFrame": commit["frame"], "arrivalFrame": arrival["frame"],
        "retiredFrame": frames[retired]["frame"], "transactions": transactions,
        "allOriginalInventoryWalletForgeFieldsCompared": True, "rawTraceRewritten": False,
        "assertionsPassed": True, "productAcceptancePassed": False}
