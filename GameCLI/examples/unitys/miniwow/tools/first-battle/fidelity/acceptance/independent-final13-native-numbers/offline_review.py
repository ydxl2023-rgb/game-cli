"""Verify retained independent output against frozen original inputs without further Unity access."""
from pathlib import Path
from collections import Counter, defaultdict
import hashlib
import json
import math
import re
import statistics
import zipfile

import numpy as np

HERE = Path(__file__).resolve().parent
frozen = zipfile.ZipFile(HERE / "frozen-reviewed-sources.zip")
native = json.loads(frozen.read("tools/first-battle/fidelity/battle-text-source/native-inputs.json"))
original_glyphs = {g["character"]: g for g in native["font"]["glyphs"]}


def read(path):
    return json.loads(path.read_text(encoding="utf-8-sig"))


def sha(path):
    result = hashlib.sha256()
    with path.open("rb") as stream:
        for block in iter(lambda: stream.read(8 * 1024 * 1024), b""):
            result.update(block)
    return result.hexdigest()


def maximum(a, b):
    return float(np.max(np.abs(np.array(a, dtype=float) - np.array(b, dtype=float))))


asset_read = read(HERE / "assets-actual-prefab-bindings.json")
bindings = []
for component in asset_read:
    graphic = component["graphics"][0]
    assert graphic["canvasRenderer"] and not graphic["raycastTarget"]
    if graphic["type"] == "BattleBitmapText":
        assert graphic["sourceSize"] == 36 and graphic["formatSize"] == 30 and graphic["letterSpacing"] == -4 and graphic["units"] == 1.5
        assert graphic["textureSize"] == [2048, 2048]
        assert hashlib.sha256(frozen.read("client/" + graphic["texture"])).hexdigest() == native["font"]["originalAtlas"]["sha256"]
        for glyph in graphic["glyphs"]:
            source = original_glyphs[glyph["character"]]
            rect = source["originalAtlasRectTopLeft"]
            expected_uv = [rect[0] / 2048, 1 - (rect[1] + rect[3]) / 2048, rect[2] / 2048, rect[3] / 2048]
            assert maximum(glyph["bounds"], [source[k] for k in ["x", "y", "width", "height"]]) < 1e-6
            assert maximum(glyph["uv"], expected_uv) < 1e-7
            assert glyph["advance"] == source["advance"] and glyph["lineHeight"] == source["lineHeight"]
        expected_color = [254, 63, 63, 255] if component["style"] == "BattleText_Damage" else [145, 220, 64, 255]
        assert graphic["color"] == expected_color
        bindings.append({"style": component["style"], "actualGlyphsVerified": len(graphic["glyphs"]), "actualAtlas": graphic["texture"], "originalAtlasFileEqual": True, "actualColor": graphic["color"]})
    else:
        assert graphic["type"] == "RawImage" and graphic["textureSize"] == [256, 256] and graphic["rectSize"] == [91.5, 49.5]
        assert hashlib.sha256(frozen.read("client/" + graphic["texture"])).hexdigest() == native["dodge"]["sha256"]
        prefab = frozen.read("client/Assets/Data/Widgets/BattleEntry/Numbers/BattleText_Common.prefab").decode()
        match = re.search(r"m_UVRect:\s+serializedVersion: 2\s+x: ([\d.]+)\s+y: ([\d.]+)\s+width: ([\d.]+)\s+height: ([\d.]+)", prefab)
        uv = list(map(float, match.groups()))
        x, y, w, h = native["dodge"]["rect"]
        assert maximum(uv, [x / 256, 1 - (y + h) / 256, w / 256, h / 256]) < 1e-7
        bindings.append({"style": component["style"], "actualGraphic": "RawImage", "actualNaturalSize": graphic["rectSize"], "originalAtlasFileEqual": True, "actualUv": uv})

mesh_checks = []
for file in ["strong-actual-damage-1x.json", "strong-actual-damage-2x.json", "strong-synthetic-before-speed-toggle.json", "strong-synthetic-at2x.json"]:
    snapshot = read(HERE / "strong" / file)
    for item in snapshot["items"]:
        if not item["active"] or item["style"] == "BattleText_Common" or item["meshVertices"] == 0:
            continue
        text = item["value"]
        width = (sum(round(original_glyphs[ord(ch)]["advance"] * 30 / 36) for ch in text) - 4 * (len(text) - 1) + 4) * 1.5
        assert item["size"] == [width, 51]
        uv = []
        positions = []
        cursor = -width / 2 + 3
        for ch in text:
            glyph = original_glyphs[ord(ch)]
            x, y, w, h = glyph["originalAtlasRectTopLeft"]
            u0, v0, u1, v1 = x / 2048, 1 - (y + h) / 2048, (x + w) / 2048, 1 - y / 2048
            uv += [[u0, v0], [u0, v1], [u1, v1], [u1, v0]]
            left = cursor + glyph["x"] * 30 / 36 * 1.5
            top = 51 / 2 - 3 + ((glyph["lineHeight"] - glyph["y"]) * 30 / 36 - 30) * 1.5
            right = left + glyph["width"] * 30 / 36 * 1.5
            bottom = top - glyph["height"] * 30 / 36 * 1.5
            positions += [[left, bottom, 0], [left, top, 0], [right, top, 0], [right, bottom, 0]]
            cursor += (round(glyph["advance"] * 30 / 36) - 4) * 1.5
        assert item["meshVertices"] == len(text) * 4
        assert maximum(item["meshUv"], uv) < 1e-7
        assert maximum(item["meshPositions"], positions) < 2e-5
        tint = [254, 63, 63, 255] if item["style"] == "BattleText_Damage" else [145, 220, 64, 255]
        assert all(color == tint for color in item["meshColors"])
        mesh_checks.append({"snapshot": file, "id": item["id"], "value": text, "glyphs": len(text), "uvMaximumError": maximum(item["meshUv"], uv), "positionMaximumError": maximum(item["meshPositions"], positions), "colorExact": True})

pool = read(HERE / "strong/strong-synthetic-pool-exercise.json")
assert pool["status"] == "complete" and pool["syntheticOnly"]
samples = pool["samples"]
first_frame = next(row for row in samples if row["instances"])
assert first_frame["frame"] - pool["firstStartFrame"] == 2
for item in first_frame["instances"]:
    expected = next(row for row in pool["expected"] if row["value"] == item["value"])
    assert maximum(item["screenAnchor"], expected["expectedScreenAnchor"]) < .001
before_idle = next(row for row in samples if row["frame"] == pool["reuseStartFrame"] - 1)
assert not before_idle["idle"] and not any(item["active"] for item in before_idle["instances"])
borrowed = next(row for row in samples if row["frame"] == pool["reuseStartFrame"] + 1)
assert [item["id"] for item in borrowed["instances"] if item["active"]] == pool["expectedFifoIds"]
assert [item["value"] for item in borrowed["instances"] if item["active"]] == ["+11", "+22", "+33"]
new = next(row for row in samples if row["frame"] == pool["reuseStartFrame"] + 2)
assert len([item for item in new["instances"] if item["active"]]) == 4
assert next(item for item in new["instances"] if item["value"] == "+44")["id"] not in pool["expectedFifoIds"]

cases = {}
for case in ["strong", "boundary"]:
    frames = read(HERE / case / "independent-number-frames.json")
    groups = {}
    for frame in frames:
        active = set()
        for item in frame["items"]:
            key = (item["id"], item["born"])
            group = groups.setdefault(key, {"id": item["id"], "born": item["born"], "style": item["style"], "value": item["value"], "birthSpeed": frame["speed"], "activeTimes": [], "speeds": set(), "end": None})
            if item["active"]:
                group["activeTimes"].append(frame["uiTime"])
                group["speeds"].add(frame["speed"])
                active.add(key)
        for key, group in groups.items():
            if group["activeTimes"] and group["end"] is None and key not in active:
                group["end"] = frame["uiTime"]
    groups = [row for row in groups.values() if row["activeTimes"]]
    lifetimes = []
    for row in groups:
        row["speeds"] = sorted(row["speeds"])
        row["firstObservedAge"] = row["activeTimes"][0] - row["born"]
        row["lifetimeToFirstInactiveObservation"] = None if row["end"] is None else row["end"] - row["born"]
        duration = 1.29166672 if row["style"] == "BattleText_Heal" else 1.45833343
        row["censoredOrExplicitlyClosedEarly"] = row["end"] is None or row["lifetimeToFirstInactiveObservation"] < duration - .03
        del row["activeTimes"]
        lifetimes.append(row)
    summary = {}
    for style in sorted({row["style"] for row in lifetimes}):
        summary[style] = {}
        for speed in [1, 2]:
            values = [row["lifetimeToFirstInactiveObservation"] for row in lifetimes if row["style"] == style and row["birthSpeed"] == speed and row["speeds"] == [speed] and not row["censoredOrExplicitlyClosedEarly"]]
            summary[style][str(speed)] = {"count": len(values), "minimum": min(values) if values else None, "maximum": max(values) if values else None, "median": statistics.median(values) if values else None}
    (HERE / case / "independent-lifetimes.json").write_text(json.dumps(lifetimes, indent=2) + "\n", encoding="utf8")
    cases[case] = {"rawNumbersFrames": len(frames), "checkoutCounts": dict(Counter(row["style"] for row in groups)), "lifetimes": summary, "crossSpeedCheckouts": [row for row in lifetimes if len(row["speeds"]) > 1], "censoredCheckouts": [row for row in lifetimes if row["censoredOrExplicitlyClosedEarly"]], "capture": read(HERE / case / "summary.json")}
    if case == "strong":
        report = read(HERE / case / "strong-report.json")
        expected = Counter()
        dodges = 0
        for lane in report["formation"]:
            for encounter in lane["encounters"]:
                for round in encounter["rounds"]:
                    for action in round["actions"]:
                        for effect in action["effects"]:
                            for target in effect["targets"]:
                                if target["evaded"]:
                                    dodges += 1
                                elif target["delta"]:
                                    expected[str(target["delta"]) if target["delta"] < 0 else "+" + str(target["delta"])] += 1
        actual = Counter(row["value"] for row in groups if row["style"] == "BattleText_Damage" and row["value"] != "-888")
        assert actual == expected
        assert sum(row["style"] == "BattleText_Common" for row in groups) == dodges + 2
        cases[case]["realReportNumericValues"] = dict(expected)
        cases[case]["actualRealNumericValuesMatchReport"] = True
        cases[case]["realReportDodges"] = dodges

# Check retained existing UI transforms against the earlier frozen accepted prefab.
old_archive = zipfile.ZipFile(HERE.parent / "independent-final12-items-transition/frozen-reviewed-sources.zip")
name = "client/Assets/Data/Widgets/BattleEntry/UIFight.prefab"


def sections(text):
    parts = re.split(r"(?m)^--- !u!(\d+) &(-?\d+)\r?\n", text.replace("\r\n", "\n"))
    return {parts[index + 1]: (int(parts[index]), parts[index + 2]) for index in range(1, len(parts), 3)}


old_objects = sections(old_archive.read(name).decode())
new_objects = sections(frozen.read(name).decode())
rects = []
changed_rects = []
graphics = []
for identity, (kind, text) in old_objects.items():
    if kind == 224:
        normalized = lambda value: re.sub(r"(?m)^  m_Children:(?: \[\])?\n(?:  - \{fileID: -?\d+\}\n)*", "", value)
        if identity not in new_objects or normalized(text) != normalized(new_objects[identity][1]):
            changed_rects.append(identity)
        rects.append(identity)
    if kind == 114 and ("  m_Color:" in text or "  m_FontData:" in text):
        assert identity in new_objects and text == new_objects[identity][1], identity
        graphics.append(identity)
assert not changed_rects, changed_rects

summary = {"candidate": read(HERE / "candidate-after.json"), "wholeGoalAccepted": False, "actualPrefabBindings": bindings, "actualMeshCrossChecks": mesh_checks, "syntheticPool": {"firstRequestFrame": pool["firstStartFrame"], "firstCreatedFrame": first_frame["frame"], "retireHiddenFrame": before_idle["frame"], "fifoAvailableFrame": pool["reuseStartFrame"], "borrowedAtOneGuard": borrowed["frame"], "additionalPoolMissAtTwoGuards": new["frame"], "fifoIds": pool["expectedFifoIds"], "snapshotProjectionMatches": True}, "cases": cases, "existingUiCarry": {"existingRectTransforms": len(rects), "changedExistingRectTransformGeometry": changed_rects, "identicalExistingGraphicComponents": len(graphics)}, "limitations": ["Sample/mesh/flow acceptance is not original DLL or whole-video frame identity", "Heal and extraDamage/Dodge explicitly synthetic", "Checkout authored-size reset, pageFIFO/coroutine phase, texture importer and1080profile remain disclosed adapters", "CurveSampler, complete attacks/hits/VFX, skill/buff text and fullEditorExit guard remain incomplete", "Original49841account unrecovered"]}
(HERE / "offline-summary.json").write_text(json.dumps(summary, indent=2) + "\n", encoding="utf8")
print(json.dumps({"assetBindings": len(bindings), "liveMeshChecks": len(mesh_checks), "pool": summary["syntheticPool"], "existingUi": summary["existingUiCarry"], "cases": {key: {"numberFrames": value["rawNumbersFrames"], "checkouts": value["checkoutCounts"], "censored": len(value["censoredCheckouts"])} for key, value in cases.items()}}, indent=2))
