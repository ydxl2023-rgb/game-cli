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
# Hero 138 is one representative inn consumer, not the complete original roster.
assert set(heroes) == {"125", "129", "133", "138"}
assert len({row["ActorID"] for row in heroes.values()}) == 4
assert heroes["125"]["ActorID"] == table("VillageSetting")["1"]["ActorID"]
for identity in ("129", "133", "138"):
    assert heroes[identity]["ActorID"] == table("RecruitHero")[identity]["ActorID"]
for axis in "XYZ":
    assert math.isclose(heroes["138"]["Return" + axis], table("RecruitHero")["138"]["End" + axis], abs_tol=.000001)
definitions = table("ExploreDispatchEvent")
assert set(definitions) == {"2", "3", "4"}
for row in definitions.values():
    source = events[row["ID"]]
    assert row["AreaID"] == source["AreaId"] == setting["AreaID"]
    assert row["EventType"] == source["EventType"]["value"]
    assert row["Weight"] == source["Weight"] > 0
    assert math.isclose(row["ExecuteSeconds"], native["AdventureEventExecuteTime"][source["EventType"]["name"]] / 1000, abs_tol=.000001)
print(json.dumps({"passed": True, "sourceHeroes": len(heroes), "gatheringEvents": len(definitions),
                  "nativeCapacity": 6, "nativeInitialPower": 5, "offlineEventPowerCost": 1,
                  "heroScope": "Configured representative consumers, not the complete original roster",
                  "representativeHero138": True,
                  "passiveCombatAndRewardsImplemented": False}))
