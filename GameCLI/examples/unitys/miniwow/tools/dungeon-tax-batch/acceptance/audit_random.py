"""Independent report/ledger audit; reads original tables and actual captured JSON only."""
import argparse
import hashlib
import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]


def rows(name):
    return json.loads((ROOT / "research/config-study/tables" / (name + ".json")).read_text(encoding="utf-8-sig"))


def tax_delivery(before, after):
    previous = before["tax"]
    current = after["tax"]
    assert set(previous["entries"]) == set(current["entries"])
    delivered = 0
    for key, old in previous["entries"].items():
        new = current["entries"][key]
        assert all(old[field] == new[field] for field in old if field != "submitted")
        assert not old["submitted"] or new["submitted"]
        if not old["submitted"] and new["submitted"]:
            delivered += old["tax"]
    assert before["heroGold"] == after["heroGold"]
    assert before["heroGoldById"] == after["heroGoldById"]
    return delivered


def tax_collection(before, after, amount):
    delivered = tax_delivery(before, after)
    previous = before["tax"]
    current = after["tax"]
    assert amount > 0 and amount <= previous["balance"]
    assert current["balance"] == previous["balance"] + delivered - amount
    assert current["collections"] == previous["collections"] + 1
    receipts = set(current["collectionReceipts"]) - set(previous["collectionReceipts"])
    assert len(receipts) == 1
    receipt = next(iter(receipts))
    assert current["collectionReceipts"][receipt] == amount
    assert all(current["collectionReceipts"][key] == value for key, value in previous["collectionReceipts"].items())
    for item in set(before["items"]) | set(after["items"]):
        assert after["items"].get(item, 0) == before["items"].get(item, 0) + (amount if item == "70001" else 0)
    return {"passed": True, "scope": "actual collection and any independently conserved simultaneous deliveries",
        "amount": amount, "simultaneouslyDelivered": delivered, "collectionReceipt": receipt,
        "beforeBalance": previous["balance"], "afterBalance": current["balance"]}


def audit(report, before=None, after=None):
    source = next(row for row in rows("tbbattle") if row["ID"] == report["stageId"])
    assert report["mode"] in [1, "Random"]
    assert report["eventId"] and report["attemptId"] and report["defId"] > 0
    assert report["taxRate"] in [20, 21, 22]
    assert source["BossMonster"] == [] and len(source["WaveRule"]) == 5
    monsters = {row["ID"]: row for row in rows("tbmonster")}
    groups = {row["ID"]: row for row in rows("tbmonstergroup")}
    product_waves = json.loads((ROOT / "client/Assets/Data/Jsons/Excels/FightWaveConfig.bytes")
        .read_text(encoding="utf-8-sig"))["data"]
    wave_numbers = {row["ID"]: row["Wave"] for row in product_waves.values() if row["StageID"] == source["ID"]}
    normal = {item["Id"] for group in source["NormalMonsterGroup"] for item in groups[group]["Monster"]}
    elite = {item["Id"] for group in source["EliteMonsterGroup"] for item in groups[group]["Monster"]}
    identities = set()
    owned = set()
    expected = {}
    lane_totals = []
    hp_effects = 0
    for lane in report["formation"]:
        members = lane.get("members") or [lane["hero"]]
        assert members
        slots = [member["slot"] for member in members]
        assert len(slots) == len(set(slots)) and all(slot > 0 for slot in slots)
        hp = {}
        maximum = {}
        for member in members:
            identity = member["instanceId"]
            assert identity > 0 and identity not in identities and member["ownedHeroId"] not in owned
            identities.add(identity)
            owned.add(member["ownedHeroId"])
            hp[identity] = member["health"]
            maximum[identity] = member["maxHealth"]
        killed = set()
        enemies = {}
        for encounter in lane["encounters"]:
            definition = source["WaveRule"][wave_numbers[encounter["waveId"]] - 1]
            actual = encounter["enemies"]
            assert definition["Num"]["Min"] <= len(actual) <= definition["Num"]["Max"]
            rule = definition["Rule"]["name"]
            ids = [enemy["modelId"] for enemy in actual]
            assert all(identity in normal | elite for identity in ids)
            assert sum(identity in elite for identity in ids) == (0 if rule == "Normal" else 1 if rule == "NormalAndElite" else len(ids))
            for enemy in actual:
                identity = enemy["instanceId"]
                assert identity < 0 and identity not in identities
                identities.add(identity)
                enemies[identity] = enemy
                assert enemy["gold"] == monsters[enemy["modelId"]]["Gold"]
                hp[identity] = enemy["health"]
                maximum[identity] = enemy["maxHealth"]
            for round_ in encounter["rounds"]:
                for action in round_["actions"]:
                    assert action["casterId"] in hp and hp[action["casterId"]] > 0
                    for effect in action["effects"]:
                        for target in effect["targets"]:
                            identity = target["instanceId"]
                            assert identity in hp
                            assert hp[identity] + target["delta"] == target["health"]
                            assert 0 <= target["health"] <= maximum[identity]
                            if identity in enemies and hp[identity] > 0 and target["health"] == 0:
                                killed.add(identity)
                            hp[identity] = target["health"]
                            hp_effects += 1
        gross = sum(enemies[identity]["gold"] for identity in killed) if lane["won"] else 0
        lane_totals.append({"lane": lane["id"], "won": lane["won"], "killed": sorted(killed), "gross": gross})
        if lane["won"]:
            assert len(lane["encounters"]) == 5
            assert all(hp[enemy["instanceId"]] == 0 for enemy in lane["encounters"][-1]["enemies"])
            assert any(hp[member["instanceId"]] > 0 for member in members)
            ordered = sorted(members, key=lambda member: member["slot"])
            for index, member in enumerate(ordered):
                share = gross // len(ordered) + int(index < gross % len(ordered))
                tax = share * report["taxRate"] // 100
                receipt = report["attemptId"] + ":" + str(member["ownedHeroId"])
                expected[receipt] = {"receiptId": receipt, "eventId": report["eventId"],
                    "attemptId": report["attemptId"], "heroId": member["ownedHeroId"],
                    "lane": lane["id"], "slot": member["slot"], "gross": share, "tax": tax, "net": share - tax}
    assert len(report["formation"]) == 3
    assert report["won"] == (sum(bool(lane["won"]) for lane in report["formation"]) >= 2)
    assert sum(row["gross"] for row in expected.values()) == sum(row["gross"] for row in lane_totals)
    if after is not None:
        entries = after["tax"]["entries"]
        for receipt, value in expected.items():
            assert receipt in entries, receipt
            assert all(entries[receipt][key] == expected_value for key, expected_value in value.items()), receipt
        assert {receipt for receipt, value in entries.items() if value["attemptId"] == report["attemptId"]} == set(expected)
        assert report["attemptId"] in after["fightReceipts"]
        assert report["stageId"] not in after["passedStages"]
    if before is not None and after is not None:
        def wallet(save, hero):
            return save["heroGold"] if hero == save["heroId"] else save["heroGoldById"].get(str(hero), 0)
        for hero in owned:
            amount = sum(row["net"] for row in expected.values() if row["heroId"] == hero)
            assert wallet(after, hero) - wallet(before, hero) == amount, hero
        for key in ["items", "blacksmith", "passedStages", "assemblies", "deployment", "receipts", "recruit"]:
            assert before.get(key) == after.get(key), key
    return {"scope": "actual captured random report and optional terminal transaction only",
        "attemptId": report["attemptId"], "eventId": report["eventId"], "taxRate": report["taxRate"],
        "won": report["won"], "lanes": lane_totals, "expectedEntries": expected,
        "gross": sum(row["gross"] for row in expected.values()),
        "net": sum(row["net"] for row in expected.values()), "tax": sum(row["tax"] for row in expected.values()),
        "orderedHpEffects": hp_effects, "passed": True, "naturalChapterClaimed": False}


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("report", type=Path)
    parser.add_argument("--before", type=Path)
    parser.add_argument("--after", type=Path)
    parser.add_argument("--output", type=Path)
    args = parser.parse_args()
    def load(path):
        return json.loads(path.read_text(encoding="utf-8-sig")) if path else None
    result = audit(load(args.report), load(args.before), load(args.after))
    result["reportSha256"] = hashlib.sha256(args.report.read_bytes()).hexdigest()
    if args.output:
        args.output.write_text(json.dumps(result, ensure_ascii=False, indent=2), encoding="utf-8")
    print(json.dumps(result, ensure_ascii=False))
