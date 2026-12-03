"""Independent real-roster and explicitly synthetic star rendering verification."""
from pathlib import Path
import importlib.util
import json
import shutil
import sys
import time

sys.argv = [__file__, "stars"]
path = Path(__file__).resolve().parent.parent / "independent-final2/run.py"
spec = importlib.util.spec_from_file_location("stars_route", path)
r = importlib.util.module_from_spec(spec)
spec.loader.exec_module(r)
r.HERE = Path(__file__).resolve().parent


def snapshot(label):
    value = json.loads(r.call("IndependentMapStars", "Snapshot"))
    r.save(label, value)
    return value


def check(value, total=1):
    assert value["width"] == 720 and value["height"] == 1600
    assert len(value["owned"]) == 3
    for slot in value["slots"]:
        visible = [star for star in slot["stars"] if star["visible"]]
        if slot["index"] >= 3:
            assert not slot["occupied"] and slot["empty"] and not visible, slot
            continue
        n = total if slot["index"] == 0 else 1
        count = (n - 1) % 3 + 1
        tier = (n - 1) // 3 + 1
        assert slot["occupied"] and not slot["empty"] and len(visible) == count, slot
        for index, star in enumerate(visible):
            assert star["sprite"].endswith(f"MapStarTier{tier}.png"), star
            assert star["sourceSize"] == [40, 40] and star["authoredSize"] == [36, 36], star
            assert all(abs(a - b) < .02 for a, b in zip(star["screen"]["size"], [24, 24])), star
            assert all(abs(a - b) < .02 for a, b in zip(star["screen"]["offset"], [.4 + index * 16.8, 57.4])), star
            assert star["alpha"] > .99, star
    assert not value["durableContainsStarField"], value


r.start_play()
checkpoint = json.loads(r.probe("Backup"))
r.save("backup", checkpoint)
capture = None
try:
    r.probe("Prepare", True)
    r.call("MiniwowTaskProbe", "EnterGame")
    time.sleep(5)
    r.call("System.Reflection.Assembly", "LoadFrom", str(r.HERE / "IndependentMapStars.dll"))
    capture = r.CLIENT / r.call("MiniwowBattleVisualCapture", "Begin")
    (r.HERE / "source.txt").write_text(str(capture), encoding="utf8")
    r.click("TaskClick")
    time.sleep(.3)
    assert r.call("MiniwowTaskGuideProbe", "ClickGuide", "Main/MainPage/ExploreBtn").lower() == "true"
    time.sleep(1.3)
    baseline = snapshot("normal")
    check(baseline)
    assert all(hero["entityStar"] == hero["configStar"] == 1 for hero in baseline["owned"])
    r.shot("normal")
    legacy = json.loads(r.call("IndependentMapStars", "Legacy", str(r.HERE / "legacy-village-d4b.json")))
    r.save("legacy-d4b", legacy)
    assert not legacy["durableContainsStarField"] and legacy["gold"] == 19400 and legacy["receipts"] == 4
    assert all(hero["initialStar"] == 1 for hero in legacy["owned"])
    for total in [2, 3, 4, 24]:
        r.call("IndependentMapStars", "Sample", total)
        time.sleep(.25)
        value = snapshot("synthetic-" + str(total))
        check(value, total)
        assert value["gold"] == baseline["gold"] and value["durableJsonHash"] == baseline["durableJsonHash"]
        r.shot("synthetic-" + str(total))
    r.call("IndependentMapStars", "RestoreSample")
    time.sleep(.2)
    restored = snapshot("sample-restored")
    check(restored)
    assert restored["durableJsonHash"] == baseline["durableJsonHash"]
    r.click("CloseClick", retry=True)
    time.sleep(.2)
    r.call("MiniwowRecruitProbe", "RepeatOpen")
    time.sleep(1.2)
    check(snapshot("normal-reopened"))
    r.click("CloseClick", retry=True)
    errors = r.cli("console", "--type", "error", "--count", "12")
    r.save("console", errors)
    assert errors["totalCount"] == 0, errors
finally:
    try:
        if capture:
            r.end_capture()
            shutil.copyfile(capture / "frames.tsv", r.HERE / "frames.tsv")
    finally:
        r.restore(checkpoint)
if capture:
    spec = importlib.util.spec_from_file_location("encode", r.HERE.parent / "record.py")
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    module.encode(capture, r.HERE)
r.save("result-status", {"passed": True, "normalOwned": 3, "emptySlots": 3,
                         "syntheticDisplaySamples": [2, 3, 4, 24], "upgradeTransactionTested": False})
print("independent native star rendering passed")
