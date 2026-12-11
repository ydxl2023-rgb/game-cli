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
# The delivered starter six and hero 138 share six concurrent original exploration places.
assert set(heroes) == {"125", "127", "129", "133", "138", "139", "143"}
assert len({row["ActorID"] for row in heroes.values()}) == 7
assert heroes["125"]["ActorID"] == table("VillageSetting")["1"]["ActorID"]
for identity in ("127", "129", "133", "138", "139", "143"):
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
                  "heroScope": "Delivered starter six and hero 138; six concurrent journeys, not every original hero",
                  "representativeHero138": True,
                  "scope": "Configuration only; full exploration source validation owns hunting and region output."}))
