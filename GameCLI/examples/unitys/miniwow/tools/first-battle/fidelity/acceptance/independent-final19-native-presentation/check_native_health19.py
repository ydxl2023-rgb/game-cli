"""Independent original geometry/linear/UI-time checks on passive external final19 observations."""
from pathlib import Path
from collections import defaultdict
import hashlib
import json
import struct
import sys

folder = Path(sys.argv[1]).resolve()
counts = defaultdict(int)
maximum_errors = defaultdict(float)
failures = []

def check(name, error, tolerance, frame, identity):
    counts[name] += 1
    maximum_errors[name] = max(maximum_errors[name], abs(error))
    if abs(error) > tolerance:
        failures.append({"check": name, "error": error, "tolerance": tolerance, "frame": frame, "id": identity})

def f32(value):
    return struct.unpack("<f", struct.pack("<f", value))[0]

source = folder / "independent-boss-hud-frames.json"
frames = json.loads(source.read_text(encoding="utf8"))
previous = {}
geometry = {"expl_bg_12_1": (34, 6, 192, 26), "expl_bg_12": (61, 29, 365, 31),
            "expl_bg_12_2": (61, 29, 365, 31), "expl_bg_12_0": (61, 29, 365, 31),
            "expl_bg_24": (5, 15, 52, 52), "monster_head_3": (5, 15, 52, 51), "expl_bg_23": (0, 0, 68, 76)}
prebinding = 0
for frame in frames:
    if "observerError" in frame:
        failures.append(frame)
        continue
    lanes = {lane["displayOrder"]: lane for lane in frame["lanes"] if not lane["closed"]}
    for passage in frame["passages"]:
        for bar in passage["bars"]:
            for meter in bar["meters"]:
                identity = meter["id"]
                if meter["maximum"] <= 0:
                    prebinding += 1
                    continue
                lane = lanes.get(bar["displayOrder"])
                if not lane or not lane["boss"]:
                    continue
                counts["boundBossObservations"] += 1
                check("immediateRedMatchesLane", meter["red"] - lane["health"], 1e-6, frame["frame"], identity)
                check("immediateRedMatchesCurrent", meter["red"] - max(0, min(1, meter["current"] / meter["maximum"])), 1e-6, frame["frame"], identity)
                check("trailUsesDisplayed", meter["trail"] - max(0, min(1, meter["displayed"] / meter["maximum"])), 1e-6, frame["frame"], identity)
                old = previous.get(identity)
                if old and meter["current"] != old["current"]:
                    check("notificationSameUiFrame", meter["changedAtUi"] - frame["uiTime"], 1e-6, frame["frame"], identity)
                previous[identity] = meter
                tween = meter["transition"]
                if tween and tween["active"]:
                    counts["activeBossLinearObservations"] += 1
                    check("bossHalfSecondDuration", tween["duration"] - .5, 1e-7, frame["frame"], identity)
                    check("bossUiSpeedIndependent", tween["speed"] - 1, 0, frame["frame"], identity)
                    if frame["uiTime"] - meter["changedAtUi"] >= tween["duration"]:
                        counts["completedActiveBossHandles"] += 1
                    else:
                        counts["transientBossLinearObservations"] += 1
                    check("bossUiClock", tween["elapsed"] - min(tween["duration"], f32(frame["uiTime"] - meter["changedAtUi"])), 1e-6, frame["frame"], identity)
                    check("bossTargetFromReport", tween["endValue"] - meter["current"], 0, frame["frame"], identity)
                    expected = tween["startValue"] + (tween["endValue"] - tween["startValue"]) * min(1, tween["elapsed"] / .5)
                    check("bossLinearDisplayed", meter["displayed"] - expected, 1e-5, frame["frame"], identity)
                check("bossComponentWidth", bar["size"][0] - 426 * 1.5, 1e-5, frame["frame"], identity)
                check("bossComponentHeight", bar["size"][1] - 76 * 1.5, 1e-5, frame["frame"], identity)
                check("bossSourceCenterOffset", bar["anchored"][0] - 17 * 1.5, 1e-5, frame["frame"], identity)
                check("bossSourceTop", bar["anchored"][1] + (21 + 76 / 2) * 1.5, 1e-5, frame["frame"], identity)
                for image in bar["images"]:
                    if image["spriteName"] not in geometry:
                        continue
                    x, y, width, height = geometry[image["spriteName"]]
                    check("nativeImageSize", max(abs(image["size"][0] - width * 1.5), abs(image["size"][1] - height * 1.5)), 1e-5, frame["frame"], image["id"])
                    delta = [image["corners"][1][axis] - bar["corners"][1][axis] for axis in (0, 1)]
                    check("nativeImagePosition", max(abs(delta[0] - x * 1.5), abs(delta[1] + y * 1.5)), .0003, frame["frame"], image["id"])
                    if image["spriteName"] in ("expl_bg_12_2", "expl_bg_12_0"):
                        check("nativeHorizontalFill", float(image["imageType"] != "Filled" or image["fillMethod"] != "Horizontal" or image["fillOrigin"] != 0), 0, frame["frame"], image["id"])
                for text in bar["nativeText"]:
                    check("nativeTitleSize", text["formatSize"] - 20, 0, frame["frame"], identity)
                    check("nativeTitleOutline", text["outlineWidth"] - 2, 0, frame["frame"], identity)
                    check("nativeTitleOrigin", max(abs(text["anchored"][0] - 65 * 1.5), abs(text["anchored"][1] + 1.5)), 1e-5, frame["frame"], identity)
                    glyphs_present = all(glyph["present"] for glyph in text["glyphs"])
                    if bar["active"]:
                        check("nativeGlyphsPresent", float(not glyphs_present), 0, frame["frame"], identity)
                    elif not glyphs_present:
                        counts["hiddenGlyphsNotResident"] += 1

del frames
small_source = folder / "independent-room-flow-frames.json"
frames = json.loads(small_source.read_text(encoding="utf8"))
for frame in frames:
    if "observerError" in frame:
        failures.append(frame)
        continue
    for room in frame.get("rooms", []):
        if room["closed"]:
            check("closedBossCallbackCleared", float(room["bossHealthCallbackAttached"]), 0, frame["frame"], room["id"])
            continue
        if room["boss"]:
            check("noBossSmallInstance", room["enemySmallBarInstances"], 0, frame["frame"], room["id"])
        for health in room["healthComponents"]:
            if health["instance"] is None or not health["attached"]:
                continue
            identity = health["instance"]
            counts["smallHealthObservations"] += 1
            check("smallRootPivot", max(abs(health["pivot"][0] - .5), abs(health["pivot"][1])), 0, frame["frame"], identity)
            check("smallOriginalSize", max(abs(health["imageSize"][0] - 59 * 1.5), abs(health["imageSize"][1] - 13 * 1.5)), 1e-5, frame["frame"], identity)
            denominator = max(health["maximum"], health["displayedHealth"])
            expected = max(0, min(1, health["displayedHealth"] / denominator)) if denominator > 0 else 0
            check("smallContinuousFill", health["fill"] - expected, 1e-6, frame["frame"], identity)
            check("sourceZeroShieldCombinedFill", health["shieldFill"] - health["fill"], 0, frame["frame"], identity)
            for key, born_key in (("healthTween", "healthChangedAtUi"), ("fadeTween", "fadeChangedAtUi")):
                tween = health[key]
                if tween and tween["active"]:
                    if frame["uiTime"] - health[born_key] >= tween["duration"]:
                        counts["completedActiveSmallHandles"] += 1
                    check("smallUiClock", tween["elapsed"] - min(tween["duration"], f32(frame["uiTime"] - health[born_key])), 1e-6, frame["frame"], identity)
                    check("smallUiSpeedIndependent", tween["speed"] - 1, 0, frame["frame"], identity)
                    if key == "healthTween":
                        check("smallSourcePointOneDuration", tween["duration"] - .1, 1e-7, frame["frame"], identity)
if not counts["activeBossLinearObservations"] or not counts["smallHealthObservations"]:
    failures.append({"check": "requiredPositiveCoverage", "counts": dict(counts)})
result = {"passed": not failures, "counts": dict(counts), "maximumErrors": dict(maximum_errors),
          "prebindingZeroMaximumObservations": prebinding, "failures": failures,
          "inputs": {str(path): hashlib.sha256(path.read_bytes()).hexdigest() for path in (source, small_source)},
          "scope": "Native source geometry and UI-clock assertions, not original-video pixel identity"}
(folder / "independent-native-health-comparison.json").write_text(json.dumps(result, indent=2), encoding="utf8")
print(json.dumps({"passed": result["passed"], "counts": result["counts"], "failures": len(failures)}))
