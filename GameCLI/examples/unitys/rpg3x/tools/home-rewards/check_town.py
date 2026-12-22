"""Validate the opening campaign, seasonal encounters and every shop's supply route after e2cs."""
import json
from pathlib import Path

root = Path(__file__).resolve().parents[2]


def table(name):
    filename = name + "Config.bytes"
    raw = (root / "config/data/json" / filename).read_bytes()
    assert raw == (root / "client/Assets/Data/Jsons/Excels" / filename).read_bytes(), filename
    return json.loads(raw.decode("utf-8-sig"))["data"]


tasks = table("Task")
chapters = table("TaskChapter")
rules = list(table("TaskDirector").values())
lang = table("Language")
sites = table("Facility")
groups = table("WorldSpawn")
params = {int(k): json.loads(row["Parameters"] or "{}") for k, row in tasks.items()}
ids = [t for ch in chapters.values() for t in ch["TaskIDs"]]
assert len(set(ids)) == len(ids)
for k in ids:
    assert tasks[str(k)]["Description"] in lang, k
    for follow in params[k].get("followUps", []):
        assert follow in ids, (k, follow)

days = [rule for rule in rules if rule["Mode"] == "Day"]
assert [d["Condition"] for d in days] == [f"day >= {i}" for i in range(2, 15)]
story = []
for day in days:
    start = day["TaskId"]
    story.extend([start] + params[start]["followUps"])
assert story == chapters["1"]["TaskIDs"]
assert [params[k]["levelNumber"] for k in story if "levelNumber" in params[k]] == list(range(1, 11))
shops = next(p["businesses"] for p in params.values() if p.get("businesses"))
materials = {s["materialId"]: s["facilityId"] for s in shops if s["materialId"]}
assert len(materials) == 4 and len(shops) == 5
for shop in shops:
    assert str(shop["facilityId"]) in sites and shop["price"] > 0 and shop["intervalMinutes"] > 0
restocks = set()
for rule in rules:
    p = params[rule["TaskId"]]
    if rule["Mode"] == "Restock":
        item = p["materialId"]
        assert p["facilityId"] == materials[item] and f"Stock({item})" in rule["Condition"]
        assert params[p["followUps"][0]]["materialId"] == item
        restocks.add(item)
assert restocks == set(materials)
for k in ids:
    row = tasks[str(k)]
    if row["Condition"] == "Expedition":
        item = params[k]["materialId"]
        assert item in materials and any(r["Id"] == item and r["Num"] > 0 for r in row["Rewards"]), k
        assert sites[str(params[k]["facilityId"])]["UnlockTask"] in story
        assert params[k]["supplyTaskId"] in story
    if row["Condition"] == "DefendVillage":
        assert str(params[k]["raidGroupId"]) in groups
for season in range(1, 5):
    rule, = [r for r in rules if f"season == {season} && finalDay" in r["Condition"]]
    assert groups[str(params[rule["TaskId"]]["raidGroupId"])]["Count"] == 1
print(f"PASS 14 days, {len(story)} timed objectives, 10 levels, 4 seasons, {len(shops)} shops, {len(restocks)} restocks")
