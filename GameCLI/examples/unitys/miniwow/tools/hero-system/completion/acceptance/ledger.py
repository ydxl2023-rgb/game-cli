"""Independent MW-070 oracles over captured JSON, without Unity or product writes."""
from copy import deepcopy
import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[4]


def source(name):
    return json.loads((ROOT / f"research/config-study/tables/tb{name}.json").read_bytes())


def additions(before, after):
    """A receipt map is append-only, including exact historical payloads."""
    assert all(after.get(key) == value for key, value in before.items()), "Historical receipt changed"
    return {key: value for key, value in after.items() if key not in before}


def inventory(before, after, expected, independent=None):
    """Account each item, allowing only separately correlated passive receipts."""
    independent = independent or {}
    for key in set(before) | set(after) | set(expected) | set(independent):
        actual = after.get(key, 0) - before.get(key, 0)
        assert actual == expected.get(key, 0) + independent.get(key, 0), (key, actual, expected, independent)


def recruit_call(before, after, transaction, independent=None):
    old, new = before["recruit"], after["recruit"]
    receipt, = additions(old["callResults"], new["callResults"]).values()
    assert transaction not in old["callResults"] and new["callResults"][transaction] == receipt
    hero = {row["ID"]: row for row in source("hero")}[receipt["heroId"]]
    multiplier = receipt["multiplier"]
    assert multiplier in (1, 3)
    owned = receipt["heroId"] == before["heroId"] or receipt["heroId"] in old["heroes"]
    fragments = (multiplier - (not owned)) * hero["TranslateChip"]
    assert receipt["newHero"] == (not owned) and receipt["fragments"] == fragments
    assert new["regularCount"] == old["regularCount"] + 1
    assert receipt["expAdded"] == multiplier
    assert receipt["poolSequence"] == old["callPoolSequence"] == new["callPoolSequence"]
    available = [identity for identity in old["callCandidates"] if identity not in old["callDrawn"]]
    assert receipt["candidates"] == available and receipt["heroId"] in available
    assert set(new["callDrawn"]) == set(old["callDrawn"]) | {receipt["heroId"]}
    assert set(new["heroes"]) == set(old["heroes"]) | ({receipt["heroId"]} if not owned else set())
    assert len(new["heroes"]) == len(set(new["heroes"]))
    price = 100 * multiplier * 80 // 100 if old["callDrawn"] else multiplier
    currency = 70008 if old["callDrawn"] else 81001
    assert (receipt["costItemId"], receipt["costCount"]) == (currency, price)
    delta = {str(currency): -price}
    delta[str(hero["ChipID"])] = delta.get(str(hero["ChipID"]), 0) + fragments
    inventory(before["items"], after["items"], delta, independent)
    assert receipt["randomBefore"] == old["randomState"] and receipt["randomAfter"] == new["randomState"]
    assert new["pendingCallRuleVersion"] == 3 and new["pendingCall"] == receipt["heroId"]
    assert new["pendingCallReceipt"] == transaction and new["pendingCallMultiplier"] == multiplier
    assert new["pendingCallCandidates"] == available
    assert new["pendingCallNewHero"] == (not owned) and new["pendingCallFragments"] == fragments
    assert new["pendingCallLevelBefore"] == receipt["levelBefore"] == old["callLevel"]
    assert new["pendingCallLevelAfter"] == receipt["levelAfter"] == new["callLevel"]
    level, exp = old["callLevel"], old["callExp"] + multiplier
    rows = {row["ID"]: row for row in source("herocalllevel")}
    while level < max(rows) and exp >= rows[level]["NeedExp"]:
        exp -= rows[level]["NeedExp"]
        level += 1
    if level == max(rows):
        exp = min(exp, rows[level]["NeedExp"])
    assert (new["callLevel"], new["callExp"]) == (level, exp)
    assert set(new["callReceipts"]) == set(old["callReceipts"]) | {transaction}
    assert new["refreshReceipts"] == old["refreshReceipts"]
    for key in ("callFreeRefreshes", "callAutomaticRefreshes", "callExpiresAt", "callDay"):
        assert new[key] == old[key], key
    return {"hero": receipt["heroId"], "new": not owned, "multiplier": multiplier,
            "fragments": fragments, "costItem": currency, "cost": price, "level": level, "exp": exp}


def refresh(before, after, transaction, kind, now, independent=None):
    old, new = before["recruit"], after["recruit"]
    receipt, = additions(old["refreshReceipts"], new["refreshReceipts"]).values()
    assert transaction not in old["refreshReceipts"] and new["refreshReceipts"][transaction] == receipt
    assert receipt["kind"] in (kind, {1: "Free", 2: "Paid", 3: "Abandon", 4: "Automatic", 5: "Initial", 6: "Exhausted"}[kind])
    day = (now + 8 * 60 * 60 * 1000) // 86400000
    assert receipt["time"] == now and receipt["day"] == day == new["callDay"]
    assert new["callPoolSequence"] == old["callPoolSequence"] + 1 == receipt["poolSequence"]
    assert receipt["candidates"] == new["callCandidates"] and len(set(new["callCandidates"])) == 3
    assert not new["callDrawn"] and new["callExpiresAt"] == now + 1800000
    free, automatic = (3, 0) if day != old["callDay"] else (old["callFreeRefreshes"], old["callAutomaticRefreshes"])
    assert new["callFreeRefreshes"] == free - (kind == 1)
    assert new["callAutomaticRefreshes"] == automatic + (kind == 4)
    cost = 50 if kind == 2 else 0
    assert receipt["costCount"] == cost and receipt["costItemId"] == (70008 if cost else 0)
    inventory(before["items"], after["items"], {"70008": -cost}, independent)
    for key in ("regularCount", "callLevel", "callExp", "callResults", "callReceipts", "heroes"):
        assert old[key] == new[key], key
    return {"kind": kind, "cost": cost, "day": day, "expires": new["callExpiresAt"]}


def experience(before, after, hero_id, source_id, amount, expected_health=None):
    key = f"{hero_id}:{source_id}"
    receipt, = additions(before["heroExperienceReceipts"], after["heroExperienceReceipts"]).values()
    assert key not in before["heroExperienceReceipts"] and after["heroExperienceReceipts"][key] == receipt
    cfg = {row["ID"]: row for row in source("hero")}[hero_id]
    levels = {row["Level"]: row for row in source("herolevel") if row["LevelGroup"] == cfg["LevelGroup"]}
    cap = levels[cfg["MaxLevel"] - 1]["CostValue"]
    old, new = before["growth"][str(hero_id)], after["growth"][str(hero_id)]
    credited = min(max(0, cap - old["exp"]), amount)
    assert amount > 0 and receipt["heroId"] == hero_id and receipt["amount"] == amount
    assert receipt["credited"] == credited and new["exp"] == old["exp"] + credited
    assert receipt["previousLevel"] == old["level"] and receipt["level"] == new["level"]
    assert old["star"] == new["star"] and new["level"] >= old["level"]
    limit = min(cfg["MaxLevel"], {r["ID"]: r for r in source("guildlevel")}[after["settlementLevel"]]["HeroMaxLevel"])
    level = old["level"]
    while level < limit:
        row = levels[level]
        requirement = row["NeedBuilding"]
        building = requirement.get("Type", 0)
        required_level = requirement.get("Lv", 0)
        met = not building or not required_level
        if building == 60023:
            met = after["settlementLevel"] >= required_level
        elif building:
            met = after["buildings"].get(str(building), 0) >= required_level
        if row["CostValue"] <= 0 or new["exp"] < row["CostValue"] or not met:
            break
        level += 1
    assert new["level"] == level
    expected_health = before["healthPoints"] if expected_health is None else expected_health
    assert expected_health == after["healthPoints"], "Health must equal its independently frozen settlement"
    return {"hero": hero_id, "source": source_id, "amount": amount, "credited": credited,
            "beforeLevel": old["level"], "level": level, "exp": new["exp"]}


def exact_rejection(before, after, accepted):
    assert not accepted and before == after


def retained_pending(before, after):
    """Pending restoration may display/ACK elsewhere; prepare/refresh must preserve it exactly."""
    assert before == after


def receipt_replay_unchanged(before, after):
    assert deepcopy(before) == after
