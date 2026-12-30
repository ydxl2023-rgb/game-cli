"""Read-only reconciliation of the MW-080 Mono/SQLite run."""
from contextlib import closing
import hashlib
import json
from pathlib import Path
import re
import sqlite3
import sys

base = Path(__file__).resolve().parents[3]
run = sys.argv[1] if len(sys.argv) > 1 else "32a13c1d3360474c8fa65fa834ca898b"
if not __debug__ or not re.fullmatch("[a-f0-9]{32}", run):
    raise ValueError("Require assertions and a run identity")
root = base / "client/Library/GameCLI/MW080Business" / run


def read(name):
    return json.loads((root / (name + ".json")).read_bytes())


def digest(file):
    return hashlib.sha256(Path(file).read_bytes()).hexdigest()


def export(name):
    return json.loads((base / f"client/Assets/Data/Jsons/Excels/{name}Config.bytes").read_bytes())["data"]


groups = {"day1": 1, "day2": 2, "day3": 3, "day4": 4, "land": 5, "cheer": 5, "seal": 7, "expired": 8}
tasks = export("Task")
for record in read("hashes"):
    assert digest(record["Path"]) == record["Hash"].lower()
for mode, day in groups.items():
    proof = read(mode + "-provenance")
    path = Path(proof["source"])
    assert digest(path) == proof["source_sha256"]
    original = read(mode + "-source")
    assert json.loads(json.loads(path.read_bytes())["home.homeentity.village"]) == original
    assert proof["changes"].keys() == {"growthTrial.period", "growthTrial.lastLogin"}
    assert len({b - a for a, b in proof["changes"].values()}) == 1
    for field, (before, after) in proof["changes"].items():
        key = field.split(".")[1]
        assert original["growthTrial"][key] == before
        original["growthTrial"][key] = after
    assert original == read(mode + "-staged")
    assert digest(root / (mode + "-staged.json")) == proof["staged"]
    if day < 8:
        assert read(mode + "-initial")["day"] == day
    else:
        assert read(mode + "-after")["growthTrial"]["pendingTasks"] is not None
    end = mode + "-reopen" if mode in ("seal", "land", "cheer") else mode
    final = read(end + "-after")
    db = root / mode / "miniwow.db"
    with closing(sqlite3.connect(db.resolve().as_uri() + "?mode=ro", uri=True)) as conn:
        assert conn.execute("pragma integrity_check").fetchone() == ("ok",)
        for name, raw in conn.execute("select name,payload from section where name in ('daily','growthTrial','manor','totems')"):
            assert final[name] == json.loads(raw), (mode, name)
        assert final["items"] == {str(i): n for i, n in conn.execute("select id,amount from ledger_items")}
    print(mode, proof["changes"], digest(db))

for mode, ids in (("land", [90032, 90033, 90034, 90035, 90065, 90081]), ("seal", [90050])):
    before, after = read(mode + "-before"), read(mode + "-after")
    delta = after["growthTrial"]["tasks"].keys() - before["growthTrial"]["tasks"].keys()
    assert delta == set(map(str, ids))
    for task in delta:
        assert after["growthTrial"]["tasks"][task] == {str(x["Id"]): x["Num"] for x in tasks[task]["Rewards"]}
    assert after["items"]["83001"] - before["items"]["83001"] == len(ids) * 2
    assert after["items"]["70008"] - before["items"]["70008"] == len(ids) * 100
    if mode == "land":
        assert after["manor"]["level"] == 5 and max(w["level"] for w in after["manor"]["workers"]) == 5
        assert after["growthTrial"]["counts"]["HeroBreakthrougCount"] == 5
        assert all(after["growth"][str(hero)]["star"] == 2 for hero in [125, 129, 133, 141, 137])
        assert before["items"]["70001"] - after["items"]["70001"] == 34000
    else:
        table = export("Totem")
        worn = [table[str(t["defId"])] for t in after["totems"].values() if t["inStatue"]]
        assert len({t["Part"] for t in worn if t["Tier"] >= 2 and t["Quality"] >= 2}) == 5
        assert read("seal-strengthened")["values"]["90050"] == read("seal-bag")["values"]["90050"] == 0
        assert all(read(f"seal-equip-{i}")["values"]["90050"] == i for i in range(1, 6))

for mode, task, label in (("cheer", 80011, "cheer"), ("land", 80007, "land-deliver")):
    before, after = read(label + "-before"), read(label + "-after")
    assert after["daily"]["progress"] == {str(task): 1} and after["daily"]["tasks"] == [task]
    period_item = export("DailyStage")["1"]["ItemID"]
    rollover = before["daily"]["day"] < after["daily"]["day"]
    assert rollover == (task == 80011)
    for item in tasks[str(task)]["Rewards"]:
        key = str(item["Id"])
        initial = 0 if rollover and item["Id"] == period_item else before["items"].get(key, 0)
        assert after["items"][key] - initial == item["Num"]
    if task == 80011:
        assert tasks["80011"]["GuideID"] == 0
        def other(snapshot):
            return next(r for r in snapshot["manor"]["rivals"] if r["uid"] == 26)["inventory"].get("83041", 0)
        assert other(after) - other(before) == 11 and after["items"]["83041"] == before["items"]["83041"]
    else:
        point, = [p for p in before["manor"]["points"] if p["workers"]]
        assert after["items"][str(point["itemId"])] - before["items"][str(point["itemId"])] == point["initial"]
        assert after["manor"]["gathered"] == before["manor"]["gathered"] + 1
    for section in ("items", "daily", "growthTrial"):
        assert after[section] == read(mode + "-reopen-after")[section]

logs = list(root.glob("*.log"))
assert len(logs) == 12
print("PASS", len(logs), "processes", sum(line.startswith("PASS ") for log in logs
      for line in log.read_text(encoding="utf-8-sig").splitlines()), "logged assertions")
