"""Read-only reconciliation against dated source copies, production exports and completed ledgers."""
from collections import Counter
from contextlib import closing
from hashlib import sha256
import json
from pathlib import Path
import sqlite3

PROJECT = Path(__file__).resolve().parents[4]
ROOT = PROJECT / "client/Library/GameCLI/RelicSystem/trial-d76a9beea7b84eb194ac7a72a18f48bf"
EXCEL = PROJECT / "client/Assets/Data/Jsons/Excels"
TASKS = set(map(str, range(90041, 90050)))


def read(name):
    return json.loads((ROOT / (name + ".json")).read_bytes())


def digest(path):
    return sha256(path.read_bytes()).hexdigest()


def excel(name):
    return json.loads((EXCEL / (name + "Config.bytes")).read_bytes())["data"]


def snapshot(name):
    db = ROOT / name / "miniwow.db"
    with closing(sqlite3.connect(db.resolve().as_uri() + "?mode=ro", uri=True)) as conn:
        assert conn.execute("PRAGMA integrity_check").fetchone() == ("ok",)
        data = {k: json.loads(v) for k, v in conn.execute("SELECT name,payload FROM section")}
        items = Counter(dict(conn.execute("SELECT id,amount FROM ledger_items")))
        return data["growthTrial"], data["relicDraw"], items


def verify():
    source = PROJECT / "client/Library/GameCLI/Continuous/MW052-R3-113/20261218-100904-685f45d3/checkpoints/00021.json"
    assert digest(source) == read("ready-provenance")["source_sha256"] == "7ca1b0071c681e95d7a79cfb157aabdeecdb8f8a103ca5706cc3f7e4698cdf55"
    original = json.loads(json.loads(source.read_bytes())["home.homeentity.village"])
    assert original == read("before-migration")
    staged = read("after-migration")
    changes = {}
    for mode, parent in (("day2","assisted/20261215-070714-02693c75/checkpoints/00011.json"),
                         ("day3","Plunder-R5Main/20261217-085710-a7bf465a/checkpoints/00171.json")):
        sourceFile = PROJECT / "client/Library/GameCLI/Continuous" / parent
        proof = read(mode + "-provenance")
        assert digest(sourceFile) == proof["source_sha256"]
        early = json.loads(json.loads(sourceFile.read_bytes())["home.homeentity.village"])
        assert early == read(mode + "-before-migration")
        changes[mode] = proof["changes"]
        for field in ("period", "lastLogin"):
            old, new = proof["changes"]["growthTrial." + field]
            assert early["growthTrial"][field] == old
            early["growthTrial"][field] = new
        assert early == read(mode + "-after-migration")
    assert not (TASKS & set(read("day2-open")["status"])) and len(read("day2-open")["status"]) == 40
    assert TASKS <= set(read("day3-open")["status"]) and len(read("day3-open")["status"]) == 54
    assert read("day3-paid")["tasks"]["90041"] == {"83001": 2, "70008": 100, "190004": 1}
    for mode in ("ready","award","last","expired","mixed","mixed-end","paid-end","milestones","postdraw","rollback"):
        proof = read(mode+"-provenance")
        changes[mode] = proof["changes"]
        if mode == "ready":
            for key in ("period","lastLogin"):
                old,new = proof["changes"]["growthTrial."+key]
                assert original["growthTrial"][key] == old
                original["growthTrial"][key] = new
            assert original == staged
            continue
        before = read(mode + "-source")
        after = read(mode + "-copy")
        for name, data in [("source","before"), ("copy","after")]:
            assert digest(ROOT / f"{mode}-{name}.json") == proof[data]
        for ledger in before["tables"]["section"]:
            if ledger["name"] == "growthTrial":
                for key, (old,new) in proof["changes"].items():
                    assert key in ("growthTrial.period","growthTrial.lastLogin")
                    field = key.split(".")[-1]
                    text = ledger["payload"]
                    template = f'"{field}":{old}'
                    assert text.count(template) == 1
                    ledger["payload"] = text.replace(template,f'"{field}":{new}')
        assert before == after
    task_rows = excel("Task")
    stage_rows = excel("GrowthTrialProgress")
    all_ids = [str(i) for row in excel("GrowthTrialTask").values() for i in row["TaskIDs"]]
    assert len(set(all_ids)) == len(all_ids) == 85
    assert all(set(read(name)["status"]) == set(all_ids) for name in
               ("ready-initial","ready-ready","award-before","ready-regression","last-day7","milestones-compatibility"))
    assert read("ready-initial")["day"] == 5 and read("last-day7")["day"] == 7
    assert all(read("ready-initial")["status"][k] == 0 and read("ready-ready")["status"][k] == 1 for k in TASKS)
    assert [read("ready-regression")["values"][k] for k in ("90043","90045")] == [4,2]
    ready, owners, initial = snapshot("ready")
    assert owners["totalDraws"] == 70 and owners["pending"] is None
    assert sorted(v["level"] for v in owners["owned"].values() if v["level"]) == [3,3,5,5,5]
    assert not (set(ready["tasks"]) & TASKS) and initial[83001] == 2
    summary = {}
    for branch in ("award","mixed","milestones"):
        actual, stable, balance = snapshot(branch)
        assert owners == stable
        expected = initial.copy()
        for key, receipt in actual["tasks"].items():
            if key in ready["tasks"]:
                assert ready["tasks"][key] == receipt
                continue
            rewards = {str(i["Id"]):i["Num"] for i in task_rows[key]["Rewards"]}
            assert receipt == rewards
            expected.update({int(k):v for k,v in rewards.items()})
        for key, receipt in actual["normal"].items():
            rewards = {str(i["Id"]):i["Num"] for i in stage_rows[key]["Rewards"]}
            assert receipt == rewards
            expected.update({int(k):v for k,v in rewards.items()})
        assert expected == balance and actual["extra"] == {}
        assert set(actual["tasks"]) & TASKS == (TASKS - {"90049"} if branch=="mixed" else TASKS)
        summary[branch] = dict(score=balance[83001],received=len(actual["tasks"]),ordinary=list(actual["normal"]))
    assert read("award-items") == read("paid-reopen-items")
    assert read("award-trial") == read("paid-reopen-trial")
    for name, needed, boxes in (("expired",TASKS,set()),("mixed-end",{"90049"},{"301"}),("paid-end",set(),set()),
                                ("postdraw",TASKS,set())):
        ledger, _, balance = snapshot(name)
        assert set(ledger["pendingTasks"]) & TASKS == needed and set(ledger["pendingBoxes"]) == boxes
        assert not (set(ledger["pendingTasks"]) & set(ledger["tasks"]))
        for key in needed:
            assert ledger["pendingTasks"][key] == {str(i["Id"]):i["Num"] for i in task_rows[key]["Rewards"]}
        if name != "postdraw":
            assert Counter({r["id"]:r["amount"] for r in read(name+"-copy")["tables"]["ledger_items"]}) == balance
        summary[name] = dict(unclaimedRelic=sorted(needed), boxes=sorted(boxes), score=balance[83001])
    assert read("expired-trial") == read("expired-reopen-trial")
    assert read("expired-items") == read("expired-reopen-items")
    count = {p.stem:sum(line.startswith("PASS ") for line in p.read_text(encoding="utf-8-sig").splitlines()) for p in ROOT.glob("*.log")}
    return dict(root=ROOT.name, original=digest(source), ready=digest(ROOT/"ready/miniwow.db"),
                stages=summary, assertions=count, total=sum(count.values()), timeOnly=changes)


if __name__ == "__main__":
    if not __debug__:
        raise RuntimeError("Assertions required")
    print(json.dumps(verify(),indent=2))
