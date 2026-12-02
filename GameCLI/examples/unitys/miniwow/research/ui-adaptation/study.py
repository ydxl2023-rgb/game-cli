"""Verify retained original UI evidence and calculate the proposed portrait viewport policy."""

import hashlib
import json
import math
from pathlib import Path


ROOT = Path(__file__).resolve().parents[2]
HERE = Path(__file__).resolve().parent
SOURCES = {}


def record(relative):
    path = ROOT / relative
    SOURCES[relative] = hashlib.sha256(path.read_bytes()).hexdigest()
    return path


def load(relative):
    return json.loads(record(relative).read_text(encoding="utf-8-sig"))


relation_names = [
    "Left_Left", "Left_Center", "Left_Right", "Center_Center", "Right_Left", "Right_Center",
    "Right_Right", "Top_Top", "Top_Middle", "Top_Bottom", "Middle_Middle", "Bottom_Top",
    "Bottom_Middle", "Bottom_Bottom", "Width", "Height", "LeftExt_Left", "LeftExt_Right",
    "RightExt_Left", "RightExt_Right", "TopExt_Top", "TopExt_Bottom", "BottomExt_Top",
    "BottomExt_Bottom", "Size",
]

decoded = load("tools/first-battle/fidelity/exact/source-ui.json")
packages = []
for package in decoded["packages"].values():
    name = package["name"].lower()
    if name not in {"level", "building", "groupbattle"}:
        continue
    relative = f"extracted-resources/assets/data/ui/atlas/{name}/{name}_fui.bytes"
    record(relative)
    assert SOURCES[relative] == package["sha256"], f"Changed original UI package: {name}"
    packages.append({"name": name, "sha256": SOURCES[relative], "matchesDecodedEvidence": True})

selected = {
    "ExploreMapPage": {"BG", "CloseBtn", "TaskCom", "ExploreLevelBtn", "DispatchList"},
    "GatherHeroPage": {"n51", "remainCount", "team0", "team1", "team2", "btnBack", "btnEnter"},
    "GroupBattleOverviewPage": {"Team0", "Team1", "Team2", "Rewards", "ReturnBtn2"},
}
components = []
for component in decoded["components"]:
    if component["name"] not in selected:
        continue
    children = []
    for child in component["children"]:
        if child["name"] not in selected[component["name"]]:
            continue
        relations = []
        for relation in child["relations"]:
            target_index = relation["target"]
            target = "parent" if target_index == -1 else component["children"][target_index]["name"]
            relations.append({"target": target, "kinds": [
                {"name": relation_names[kind], "percent": percent}
                for kind, percent in relation["kinds"]
            ]})
        children.append({"name": child["name"], "x": child["x"], "y": child["y"],
                         "size": child.get("size"), "relations": relations})
    components.append({"name": component["name"], "designSize": [component["width"], component["height"]],
                       "children": children})

for relative in [
    "research/code-study/managed/input/hotupdate.dll",
    "research/code-study/managed/decompiled/HotUpdate/Zombie/UIManager.cs",
    "research/code-study/managed/decompiled/HotUpdate/Zombie/UIExploreMapView.cs",
    "research/code-study/managed/decompiled/HotUpdate/Zombie/UIUtils.cs",
    "research/code-study/managed/decompiled/HotUpdate/Dungeon/GroupBattleGameMode.cs",
    "research/code-study/managed/decompiled/HotUpdate/Dungeon/UIGroupBattleMainView.cs",
    "research/code-study/managed/decompiled/HotUpdate/Battle/BattleUtility.cs",
    "research/ui-adaptation/original-scaler-call.il.txt",
    "research/ui-adaptation/GRoot.public-798fc47e.cs.txt",
    "research/ui-adaptation/FieldTypes.public-798fc47e.cs.txt",
    "tools/first-battle/fidelity/acceptance/independent-final19-native-presentation/UIContentScaler.798fc47e.cs.txt",
    "client/Library/PackageCache/com.unity.ugui@1.0.0/Runtime/UI/Core/Layout/CanvasScaler.cs",
]:
    record(relative)

scene = load("tools/first-battle/fidelity/presentation-source/scene-camera.json")
baseline_size = scene["camera"]["orthographic size"]
assert baseline_size == 10.5
for relative, expected in scene["sources"].items():
    if relative.startswith("extracted-resources/"):
        record(relative)
        assert SOURCES[relative] == expected


def camera_geometry(width, height):
    orthographic = baseline_size * max(1, (720 / 1560) / (width / height))
    pixels_per_unit = height / (2 * orthographic)
    return {
        "orthographicSize": orthographic,
        "worldWidth": 2 * orthographic * width / height,
        "laneHeightPixels": 5.1 * pixels_per_unit,
        "laneCentersFromTopPixels": [height / 2 - y * pixels_per_unit for y in (5.36, 0, -5.36)],
    }


reference = camera_geometry(720, 1600)
for calculated, retained in zip(reference["laneCentersFromTopPixels"], scene["rows"]):
    assert math.isclose(calculated, retained["referenceCenterFromTop"], abs_tol=1e-8)
    assert math.isclose(reference["laneHeightPixels"], retained["referenceHeight"], abs_tol=1e-8)

screens = []
for width, height in [(1080, 1920), (1080, 2160), (1080, 2340), (1080, 2400)]:
    scale = width / 1080
    screens.append({"pixels": [width, height], "scale": scale,
                    "logicalViewport": [width / scale, height / scale],
                    "sourceCameraProjection": camera_geometry(width, height)})

result = {
    "scope": "Offline source and package study; proposed UGUI policy, no Unity asset or runtime changes",
    "originalProven": {"designResolution": [720, 1560], "contentScaleCallArityFromIL": 2,
                       "rootUsesScreenDividedByScale": True, "decodedComponents": components,
                       "packages": packages},
    "supportingPublicFramework": {
        "commit": "798fc47e4349be37cd16763ee9c356e61212f0dc",
        "twoArgumentOverload": "MatchWidthOrHeight",
        "scaleFormula": "min(screenWidth/designWidth, screenHeight/designHeight)",
        "limitation": "Public framework source is supporting evidence; original native GRoot/UIContentScaler bodies are not recovered",
    },
    "proposedUGUI": {"referenceResolution": [1080, 1920], "screenMatchMode": "MatchWidthOrHeight",
                     "matchWidthOrHeight": 0, "scaleFormula": "screenWidth / 1080",
                     "layoutPolicy": "Stretch full-screen roots; anchor controls and resize flexible content areas",
                     "floatViewportRounding": "UGUI float sizes; original SetAdaptiveCom uses CeilToInt",
                     "supportedScreens": screens},
    "sourceHashes": SOURCES,
}
(HERE / "evidence.json").write_text(json.dumps(result, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
print(json.dumps({"verifiedPackages": len(packages), "components": len(components), "screens": screens}, indent=2))
