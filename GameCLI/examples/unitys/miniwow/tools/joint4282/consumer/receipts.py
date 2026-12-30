"""Read selected historical economic receipts. No user save or editor access."""
from pathlib import Path
from hashlib import sha256
import json

if not __debug__:
    raise RuntimeError("Assertions are required")
root = Path(__file__).resolve().parents[3]
history = root / "client/Library/GameCLI"
sources = {}
evidence = {}


def load(path):
    data = path.read_bytes()
    sources[path.relative_to(history).as_posix()] = sha256(data).hexdigest()
    return json.loads(data)


def village(path):
    raw = load(path)
    data = json.loads(raw["home.homeentity.village"])
    assert len(data["receipts"]) == len(set(data["receipts"]))
    return data


def checkpoint(run, number):
    return village(history / "Continuous" / run / f"checkpoints/{number:05}.json")


def balance(v, item):
    return v["items"].get(str(item), 0)


def change(before, after, keys):
    return {i: balance(after, i) - balance(before, i) for i in keys}


def check_claim(before, after, task):
    assert after["receipts"] == before["receipts"] + [task]


natural = history / "MW078/natural/20261215-041259"
for task in [60644, 60753, 60755]:
    name = f"{task}-claimed"
    info = load(natural / f"{name}-origin.json")
    path = natural / f"{name}-natural-preferences.json"
    state = village(path)
    assert not info["syntheticFields"] and sources[path.relative_to(history).as_posix()] == info["sha256"]
    if task == 60644:
        before = state
        assert 138 not in state["recruit"]["heroes"]
    elif task == 60753:
        check_claim(before, state, task)
        assert state["recruit"]["heroes"].count(138) == 1
        assert state["growth"]["138"] == {"star": 1, "level": 1, "exp": 0}
        assert balance(state, 30138) == 0 and not state["recruit"]["pendingRewards"]
        assert change(before, state, [70001, 70008, 81001]) == {70001: 10, 70008: -160, 81001: -1}
        evidence["60753"] = {"regular": [before["recruit"]["regularCount"], state["recruit"]["regularCount"]],
                             "addedHeroes": state["recruit"]["heroes"][len(before["recruit"]["heroes"]):],
                             "activationItemBalance": 0, "hero138": state["growth"]["138"]}
    else:
        assert "138" in state["blacksmith"]["equipped"]

late = history / "MW054/20261214-105718-late"
reward = load(late / "243-0234-claim-60974-claim-deltas.json")
spent = load(late / "262-0258-star-127-star-receipt.json")
assert reward["task"] == 60974 and reward["rewards"] == {"31127": 20}
assert spent["chip"] == 31127 and spent["cost"] == 15 and spent["token"] == "127:1"
assert spent["receipt"] == {"star": 2, "dedicated": 15, "general": 0}
evidence["60974"] = [reward, spent]

forge = "MW055-R6/20261216-123023-696c3ad5"
cloak = "Plunder-R3Main/20261217-070546-b7651ef5"
for task, number in [(62102, 62), (62104, 68), (62105, 72), (62106, 76), (63002, 186)]:
    run = cloak if task == 63002 else forge
    a, b = checkpoint(run, number - 1), checkpoint(run, number)
    check_claim(a, b, task)
    prizes = {i: n for i, n in change(a, b, [70001, 76021, 76022, 76023, 76024, 76039, 76041,
                                          210301, 210311, 210321, 310411]).items() if n}
    assert prizes == {x["Id"]: x["Num"] for x in json.loads(
        (root / "client/Assets/Data/Jsons/Excels/TaskConfig.bytes").read_bytes())["data"][str(task)]["Rewards"]}
    evidence[str(task)] = {"added": prizes, "balance76024": balance(b, 76024)}

for number, paper, slot, instance, costs in [
    (65, 210301, "equipped", 62, {76011: -30, 76021: -12}),
    (69, 210311, "armor", 63, {76011: -30, 76022: -12}),
    (73, 210321, "rings", 64, {76011: -30, 76023: -12}),
    (187, 310411, "armor", 99, {76039: -12, 76041: -4}),
]:
    run = forge if number < 100 else cloak
    a, b = checkpoint(run, number - 1), checkpoint(run, number)
    assert balance(a, paper) == 1 and balance(b, paper) == 0
    assert balance(a, 76024) == balance(b, 76024)
    assert change(a, b, costs) == costs
    for field in ["sold", "forged"]:
        assert b["blacksmith"][field][str(paper)] - a["blacksmith"][field].get(str(paper), 0) == 1
    held = b["blacksmith"][slot]["125"]
    assert held["id"] == instance and held["recipeId"] == paper
    evidence[str(paper)] = {"paper": [1, 0], "selectedMaterialDelta": costs, "hero": 125, "slot": slot,
                            "equipment": held, "forgedAndSold": 1, "delta76024": 0}

mystic = "Mystic-R3Entry/20261217-034552-cef66e36"
steps = []
for i in range(2, 13):
    data = checkpoint(mystic, i)
    current = data["mysticRealm"]["run"]
    assert balance(data, 70070) == 0
    steps.append([current["ap"], current["costAp"]])
assert steps[0] == [300, 0] and steps[6:] == [[210, 18]] * 5
assert [steps[i][1] for i in range(7)] == list(range(0, 19, 3))
assert [steps[i - 1][0] - steps[i][0] - 3 for i in range(1, 7)] == [16, 26, 15, 15, 0, 0]
evidence["70070"] = steps

shop = history / "ShopMarket/runs/20261214-034925-958972-round1"
rows = [load(shop / name) for name in ("070-bazaar-cancelled-refresh.json", "073-bazaar-free-horn.json",
                                       "078-bazaar-manual-refresh.json", "095-bazaar-market-restarted.json")]
evidence["70049"] = [[row["items"]["70049"], row["shop"]["generation"]] for row in rows]
assert evidence["70049"] == [[1, 1], [1, 1], [0, 2], [0, 2]]
assert rows[1]["items"] | {"70049": 0} == rows[2]["items"]

totem = json.loads((root / "client/Assets/Data/Jsons/Excels/TotemConfig.bytes").read_bytes())["data"]
refund = "statue-R3-refund/20261216-111334-ec7619bd"
a, b, c = [checkpoint(refund, n) for n in (2, 3, 5)]
removed = sorted(a["totems"].keys() - b["totems"].keys())
refunds = [totem[str(a["totems"][key]["defId"])] for key in removed]
assert all(x["DisassemblyItemID"] == 70043 for x in refunds)
assert sum(x["DisassemblyAmount"] for x in refunds) == 208
assert change(a, b, [70043, 70044]) == {70043: 208, 70044: 0}
assert change(b, c, [70043, 70044]) == {70043: 0, 70044: 0} and b["totems"] == c["totems"]
evidence["refund"] = {"removed": removed, "70043": 208, "70044": 0}

part = "MW055-R9/20261216-132127-61c7ec17"
a, b, c = [checkpoint(part, n) for n in (111, 112, 114)]
check_claim(a, b, 62401)
assert [balance(x, 70043) for x in (a, b, c)] == [0, 100, 60]
assert [x["statueParts"]["1"] for x in (b, c)] == [10002, 10003]
assert c["statueUpgrades"] == b["statueUpgrades"] + 1
evidence["62401"] = {"70043": [0, 100, 60], "part1": [10002, 10003]}

promotion = ["160423-4371d/ledger-7.json", "160447-a2930/ledger-9.json", "160511-7bc20/ledger-11.json"]
rows = [village(history / "MW080" / file) for file in promotion]
assert [balance(x, 70044) for x in rows] == [150, 145, 145]
assert all(balance(x, 70043) == 60 and x["totems"]["2"]["receipt"] == "task:61507" for x in rows)
assert [x["totems"]["2"]["defId"] for x in rows] == [10102, 10103, 10103]
evidence["assistedPromotion"] = {"70044": [150, 145, 145], "instance2": [10102, 10103, 10103]}

last = checkpoint("MW052-R3-113/20261218-100904-685f45d3", 21)
assert list(sources.values())[-1] == "7ca1b0071c681e95d7a79cfb157aabdeecdb8f8a103ca5706cc3f7e4698cdf55"
assert balance(last, 76024) == 24 and last["blacksmith"]["armor"]["125"]["id"] == 99
assert last["heroReceipts"]["127:1"] == spent["receipt"]
for task, item, definition in [(61507, 610102, 10102), (62001, 620102, 20102), (62201, 630102, 30102)]:
    seal, = [r for r in last["totems"].values() if r["receipt"] == f"task:{task}"]
    assert task in last["receipts"] and seal["defId"] == definition and seal["inStatue"] and not balance(last, item)
    evidence[str(item)] = seal
receipts = last["heroExperienceReceipts"]
assert all(k.startswith(str(r["heroId"]) + ":") and r["amount"] >= r["credited"] >= 0 for k, r in receipts.items())
assert balance(last, 70005) == 0
evidence["70005"] = {"sources": len(receipts), "credited": sum(r["credited"] for r in receipts.values()),
                     "actualLevelChangesOnGrant": sum(r["previousLevel"] != r["level"] for r in receipts.values())}
print(json.dumps({"historicalObservations": evidence, "inputSha256": sources}, ensure_ascii=False, indent=2))
