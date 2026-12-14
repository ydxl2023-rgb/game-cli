"""Offline rule checks for planning data. Does not open Unity or read player saves."""
import csv
import json
import unittest
from collections import Counter
from pathlib import Path

DATA = Path(__file__).resolve().parents[1] / "development-tasks"
BUYOUT = {76055: 100, 76077: 100, 76078: 100, 76079: 100}


def rows(name):
    with (DATA / f"equipment-{name}.csv").open(encoding="utf-8-sig", newline="") as source:
        return list(csv.DictReader(source))


def quote(cost, count, bag):
    if not 1 <= count <= 10:
        raise ValueError("batch")
    return tuple(sorted((item, missing, missing * BUYOUT[item])
                        for item, amount in cost.items() if item in BUYOUT
                        if (missing := amount * count - bag.get(item, 0)) > 0))


def purchase(cost, count, bag, diamonds, confirmed):
    current = quote(cost, count, bag)
    total = sum(price for _, _, price in current)
    if not current or confirmed != current or diamonds < total:
        raise ValueError("refresh quote or check balance")
    result = bag.copy()
    for item, quantity, _ in current:
        result[item] = result.get(item, 0) + quantity
    return result, diamonds - total


def forge_progress(state, total):
    if state.get("completed"):
        return state.copy()
    baseline = state.get("baseline", total)
    previous = state.get("previous", state.get("progress", 0))
    if total < baseline:
        raise ValueError("invalid cumulative count")
    return dict(state, baseline=baseline, previous=previous, progress=previous + total - baseline)


def qualifying_heroes(equipped, params):
    return len({hero for hero, slot, tier, quality in equipped
                if params["Param3"] in (-1, slot)
                and tier >= params["Param1"] and quality >= params["Param2"]})


class PlanningInputs(unittest.TestCase):
    def test_catalog(self):
        items = rows("source-catalog")
        self.assertEqual(len({r["EquipmentID"] for r in items}), 196)
        self.assertEqual(Counter((r["Type"], int(r["Slot"])) for r in items),
                         {("Armor", 0): 28, ("Weapon", 1): 140, ("Ring", 2): 28})
        self.assertEqual(Counter(r["FormulaKind"] for r in items), {"Formula": 126, "Paper": 70})
        self.assertEqual({int(r["Tier"]) for r in items}, set(range(1, 7)))
        self.assertEqual({int(r["Quality"]) for r in items}, set(range(5)))
        self.assertEqual(sum(int(r["EnhanceRows"]) for r in items), 259)
        self.assertEqual(sum(bool(r["UpgradeLevel_Lib"]) for r in items), 14)
        for r in items:
            can_upgrade = r["EquipmentID"].startswith("5204")
            self.assertEqual(int(r["EnhanceRows"]), 10 if can_upgrade else 1)
            self.assertEqual(int(r["MaxOriginalEnhance"]), 9 if can_upgrade else 0)
            if can_upgrade:
                self.assertTrue(r["UpgradeLevel_Lib"])

    def test_materials(self):
        materials = rows("material-sources")
        ids = {int(r["ItemID"]) for r in materials}
        self.assertEqual((len(materials), len(ids)), (107, 107))
        self.assertEqual({int(r["ItemID"]): int(r["ApprovedLocalBuyoutPrice"]) for r in materials
                          if r["ApprovedLocalBuyoutPrice"]}, BUYOUT)
        self.assertEqual({int(r["ItemID"]) for r in materials if r["In072ApprovedPool"] == "False"},
                         set(BUYOUT) | {70001})
        for r in rows("source-catalog"):
            for pair in r["Costs"].split(";"):
                item, amount = map(int, pair.split(":"))
                self.assertIn(item, ids)
                self.assertGreater(amount, 0)

    def test_attributes(self):
        attrs = rows("attribute-source")
        self.assertEqual((len(attrs), len({r["AttributeID"] for r in attrs})), (42, 42))
        self.assertTrue(all(int(r["ReachableRows"]) > 0 for r in attrs))

    def test_observations(self):
        observations = rows("mainline-source")
        self.assertEqual(Counter(r["Condition"] for r in observations), {
            "HeroEquipmentLevel": 66, "ForgeAnyEquipment": 31, "TradeEquipmentTimes": 2,
            "CumulativeBuildEquipmentConditionTimes": 1, "CumulativeTradeEquipmentConditionTimes": 4})
        for row in observations:
            if row["Condition"] == "HeroEquipmentLevel":
                params = json.loads(row["Parameters"])
                self.assertIn(params["Param3"], (-1, 0, 1, 2))
            if row["Condition"] == "TradeEquipmentTimes":
                self.assertTrue(json.loads(row["Parameters"])["List"])


def promote(level, levels, slots, rolls, new_slots, region):
    if region < 7 or level not in levels or level + 1 not in levels:
        raise ValueError("upgrade unavailable")
    result = []
    for (pack, grade, cap), roll in zip(slots, rolls, strict=True):
        if not 0 <= roll < 570:
            raise ValueError("invalid roll")
        result.append((pack, min(cap, grade + 1 + (roll >= 500) + (roll >= 550)), cap))
    if level + 1 in new_slots:
        result.append(new_slots[level + 1])
    return levels[level], result


def dismantle(store, selected):
    if not selected or len(set(selected)) != len(selected):
        raise ValueError("empty or duplicate selection")
    if any(i not in store or store[i]["locked"] or store[i]["reserved"] for i in selected):
        raise ValueError("unavailable")
    refund = Counter()
    remaining = store.copy()
    for i in selected:
        item = remaining.pop(i)
        refund.update(item["base"])
        refund.update(item["refunds"][item["level"]])
    return remaining, refund


def settle(listing, now, watermark, buying, gold, wallet):
    if listing is None:
        raise ValueError("already settled")
    effective = max(now, watermark)
    if effective >= listing["start"] + 43200:
        return None, listing["item"], gold, wallet
    if not buying:
        return listing, None, gold, wallet
    price = listing["price"]
    if not 0 < price <= gold:
        raise ValueError("invalid payment")
    return None, listing["item"], gold - price, wallet + price


class IsolatedExamples(unittest.TestCase):
    def test_upgrade_boundaries(self):
        slots = [(1, 1, 5), (1, 1, 5), (2, 4, 5), (3, 1, 5)]
        levels = {0: 50, 1: 80}
        added = {1: (4, 1, 5)}
        self.assertEqual(promote(0, levels, slots, [499, 500, 549, 550], added, 7),
                         (50, [(1, 2, 5), (1, 3, 5), (2, 5, 5), (3, 4, 5), (4, 1, 5)]))
        for level, region in [(0, 6), (1, 7)]:
            with self.assertRaises(ValueError):
                promote(level, levels, slots, [0] * 4, added, region)

    def test_batch_refund(self):
        item = dict(locked=False, reserved=False, base={1: 5}, level=2, refunds={1: {1: 2}, 2: {1: 4}})
        for flag in ("reserved", "locked"):
            store = {1: item, 2: dict(item, **{flag: True})}
            with self.assertRaises(ValueError):
                dismantle(store, [1, 2])
            self.assertEqual(set(store), {1, 2})
        self.assertEqual(dismantle({1: item, 2: item}, [1, 2]), ({}, {1: 18}))
        with self.assertRaises(ValueError):
            dismantle({1: item}, [1, 1])

    def test_sale_deadline_and_rollback(self):
        listing = dict(item=789, price=30, start=10)
        sold = settle(listing, 43209, 10, True, 40, 7)
        self.assertEqual(sold, (None, 789, 10, 37))
        with self.assertRaises(ValueError):
            settle(sold[0], 43210, 43209, True, sold[2], sold[3])
        for now, watermark in [(43210, 10), (11, 43210)]:
            self.assertEqual(settle(listing, now, watermark, True, 40, 7), (None, 789, 40, 7))

    def test_projection_boundaries(self):
        def projected(base, flat, star, bonus):
            return (base + sum(flat)) * (10000 + star + sum(bonus)) // 10000

        def retained(pierce, block):
            return max(6000, 10000 - max(0, block - pierce))

        maximum = projected(100, [3, 5, 7], 1000, [500, 1000, 500])
        self.assertEqual(maximum, 149)
        self.assertEqual([min(hp, maximum) for hp in [0, 90, 200]], [0, 90, 149])
        self.assertEqual([retained(10, b) for b in [0, 10, 11, 4011]], [10000, 10000, 9999, 6000])

    def test_any_slot_counts_once(self):
        row = next(r for r in rows("mainline-source") if r["TaskID"] == "63003")
        params = json.loads(row["Parameters"])
        self.assertEqual(params["Param3"], -1)
        worn = [(1, 0, 3, 4), (1, 1, 4, 4), (2, 2, 3, 4), (3, 0, 2, 4), (4, 1, 3, 3)]
        self.assertEqual(qualifying_heroes(worn, params), 2)
        self.assertEqual(qualifying_heroes(worn, dict(params, Param3=2)), 1)

    def test_activation_migration_and_replay(self):
        for previous in (0, 2):
            state = forge_progress({"progress": previous}, 82)
            self.assertEqual(state["progress"], previous)
            state = json.loads(json.dumps(forge_progress(state, 85)))
            self.assertEqual(state["progress"], previous + 3)
            self.assertEqual(forge_progress(state, 85), state)
        finished = {"completed": True, "receipt": 12, "progress": 7}
        self.assertEqual(forge_progress(finished, 999), finished)

    def test_shortage_only(self):
        cost = {76055: 2, 76077: 1, 70001: 8}
        bag = {76055: 5}
        offer = quote(cost, 3, bag)
        self.assertEqual(offer, ((76055, 1, 100), (76077, 3, 300)))
        self.assertEqual(purchase(cost, 3, bag, 400, offer), ({76055: 6, 76077: 3}, 0))
        for inventory, diamonds in [(bag, 399), ({76055: 6}, 400), ({76055: 6, 76077: 3}, 400)]:
            with self.assertRaises(ValueError):
                purchase(cost, 3, inventory, diamonds, offer)
        self.assertEqual(bag, {76055: 5})


if __name__ == "__main__":
    unittest.main(verbosity=2)
