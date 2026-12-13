"""Validate source-owned dispatch configuration before normal e2cs outputs can be installed."""
from pathlib import Path
import argparse
import json
import math

ROOT = Path(__file__).resolve().parents[4]
parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument("--output", required=True)
args = parser.parse_args()
output = Path(args.output) / "json"


def table(name):
    return json.loads((output / (name + "Config.bytes")).read_text(encoding="utf8"))["data"]


native = json.loads((ROOT / "research/config-study/tables/tbglobal.json").read_text(encoding="utf8"))[0]
events = {row["ID"]: row for row in json.loads((ROOT / "research/config-study/tables/tbadventureevent.json").read_text(encoding="utf8"))}
settings = table("ExploreDispatchSetting")
assert set(settings) == {"1"}
setting = settings["1"]
assert setting["RequiredTaskID"] == 60110 and str(setting["RequiredTaskID"]) in table("Task")
assert setting["AreaID"] == 1
assert setting["MaxHeroes"] == native["AreaMaxHeroNum"] == 6
assert setting["InitialPower"] == native["AdventureInitPower"] == 5
assert setting["EventPowerCost"] == 1, "Explicit local rule must not silently change"
assert setting["MapMoveSpeed"] == 15 and setting["MapReturnSpeed"] == 100
scene = json.loads((ROOT / "tools/main-scene/scene.json").read_text(encoding="utf8"))
for prefix, name in (("Exit", "ExplorePoint"), ("Transfer", "TransferPoint")):
    point = next(row["position"] for row in scene["nodes"] if row["name"] == name)
    for axis in "XYZ":
        assert math.isclose(setting[prefix + axis], point[axis.lower()], abs_tol=.0001)
heroes = table("ExploreDispatchHero")
# World readiness extends the roster while preserving the original six-place capacity.
readiness = table("HeroResource")
assert set(heroes) == {identity for identity, row in readiness.items() if row["WorldReady"]}
assert {"125", "127", "129", "133", "138", "139", "143"} <= set(heroes)
assert len({row["ActorID"] for row in heroes.values()}) == len(heroes)
main = table("VillageSetting")["1"]
main_id = str(main["HeroID"])
assert heroes[main_id]["ActorID"] == main["ActorID"]
for identity in set(heroes) - {main_id}:
    assert heroes[identity]["ActorID"] == table("RecruitHero")[identity]["ActorID"]
    for axis in "XYZ":
        assert math.isclose(heroes[identity]["Return" + axis], table("RecruitHero")[identity]["End" + axis], abs_tol=.000001)
definitions = table("ExploreDispatchEvent")
assert set(definitions) == {str(identity) for identity in events}
for row in definitions.values():
    source = events[row["ID"]]
    assert row["AreaID"] == source["AreaId"]
    assert row["EventType"] == source["EventType"]["value"]
    assert row["Weight"] == source["Weight"] > 0
    assert math.isclose(row["ExecuteSeconds"], native["AdventureEventExecuteTime"][source["EventType"]["name"]] / 1000, abs_tol=.000001)
print(json.dumps({"passed": True, "sourceHeroes": len(heroes), "configuredEvents": len(definitions),
                  "nativeCapacity": 6, "nativeInitialPower": 5, "offlineEventPowerCost": 1,
                  "heroScope": "Explicit world-ready heroes; six concurrent journeys, not every original hero",
                  "representativeHero138": True,
                  "scope": "Configuration only; full exploration source validation owns hunting and region output."}))
