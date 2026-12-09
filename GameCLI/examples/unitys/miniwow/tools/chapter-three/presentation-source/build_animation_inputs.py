"""Derive data-only native Unity animation inputs from the retained original FGUI tracks."""
from pathlib import Path
import json, math, hashlib, struct
ROOT = Path(__file__).resolve().parent
source = json.loads((ROOT / "original-components.json").read_text(encoding="utf8"))
main = next(row for row in source["components"] if row["name"] == "GuildUpgradePage")
panel = next(row for row in source["components"] if row["name"] == "RewardPanel")
local = json.loads((ROOT / "UIHomeSettlementUpgrade.local.json").read_text(encoding="utf8"))
GEOMETRY = {}
def index(node, parent=None, path=""):
    path = (path + "/" if path else "") + node["name"]
    GEOMETRY[path.removeprefix("UIHomeSettlementUpgrade/")] = (node, parent)
    for child in node.get("children", []):
        index(child, node, path)
index(local["nodes"][0])
NAMES = {"rankIcon": "Rank", "levelIcon": "Level", "n35": "RewardPanel", "iconList": "BenefitList", "descList": "DescriptionList", "n19": "CloseHint", "n8": "UnlockTitle"}
DURATION = max(row["time"] + row.get("duration", 0) for row in main["transitions"][0]["items"] if row["kind"] != 5)
FPS = 120
OUTPUT = ROOT.parents[2] / "client/Library/GameCLI/ChapterThree/animation-inputs"
OUTPUT.mkdir(exist_ok=True)

def ease(kind, value):
    if kind == 0: return value
    if kind == 5: return 1 - (1 - value) ** 2
    if kind == 26: return 1 + 2.70158 * (value - 1) ** 3 + 1.70158 * (value - 1) ** 2
    if kind == 29:
        if value < 1 / 2.75: return 7.5625 * value * value
        if value < 2 / 2.75: return 7.5625 * (value - 1.5 / 2.75) ** 2 + .75
        if value < 2.5 / 2.75: return 7.5625 * (value - 2.25 / 2.75) ** 2 + .9375
        return 7.5625 * (value - 2.625 / 2.75) ** 2 + .984375
    raise ValueError(kind)

def channel(tracks, time, read, default):
    eligible = [(idx, row) for idx, row in enumerate(tracks) if row["time"] <= time + 1e-7]
    if not eligible: return default
    _, row = max(eligible, key=lambda item: (item[1]["time"], item[0]))
    if "value" in row: return read(row["value"])
    ratio = min(1, max(0, (time - row["time"]) / row["duration"]))
    return read(row["from"]) + (read(row["to"]) - read(row["from"])) * ease(row["ease"], ratio)

def f32(value):
    return struct.unpack("f", struct.pack("f", value))[0]

def make_curve(path, component, prop, tracks, evaluate, duration=DURATION):
    times = {0., duration}
    times.update(min(duration, idx / FPS) for idx in range(math.ceil(duration * FPS) + 1))
    for row in tracks:
        times.add(min(duration, row["time"]))
        times.add(min(duration, row["time"] + row.get("duration", 0)))
    # Unity stores Keyframe.time/value as System.Single. Deduplicate after that exact conversion.
    ordered = sorted({f32(time) for time in times})
    values = [f32(evaluate(time)) for time in ordered]
    keys = []
    for idx, (time, value) in enumerate(zip(ordered, values)):
        prev = (value - values[idx - 1]) / (time - ordered[idx - 1]) if idx else 0
        next_slope = (values[idx + 1] - value) / (ordered[idx + 1] - time) if idx + 1 < len(ordered) else 0
        keys.append(dict(time=time, value=value, inSlope=prev, outSlope=next_slope, inWeight=0, outWeight=0, weightedMode=0, tangentMode=0))
    for row in tracks:
        time = f32(row["time"])
        if time <= 0 or time > duration: continue
        at = ordered.index(time)
        if abs(evaluate(time) - evaluate(time - 1e-6)) > 1e-3:
            keys[at - 1]["outSlope"] = "Infinity"
            keys[at]["inSlope"] = "Infinity"
    # Remove only mathematically identical constant/collinear Hermite pieces.
    # No epsilon, smoothing, resampling, or source value change is permitted.
    compressed = []
    for key in keys:
        compressed.append(key)
        while len(compressed) >= 3:
            first, middle, last = compressed[-3:]
            slope1 = (middle["value"] - first["value"]) / (middle["time"] - first["time"])
            slope2 = (last["value"] - middle["value"]) / (last["time"] - middle["time"])
            tangents = [first["outSlope"], middle["inSlope"], middle["outSlope"], last["inSlope"]]
            if slope1 != slope2 or any(isinstance(value, str) or value != slope1 for value in tangents):
                break
            compressed.pop(-2)
    return dict(path=path, component=component, property=prop, preWrapMode=1, postWrapMode=1, keys=compressed)

def anchored_base(path, axis):
    node, parent = GEOMETRY[path]
    rect, outer = node["rect"], parent["rect"]
    x, y, w, h, pw, ph = [rect["x"], rect["y"], rect["width"], rect["height"], outer["width"], outer["height"]]
    # Exact ChooseAnchor/ApplyRect from installed UnityCliWebVisualUguiPrefabService.
    ax = .5 if abs(x + w / 2 - pw / 2) <= max(8, pw * .03) else 1 if pw - x - w < x * .5 else 0
    ay = .5 if abs(y + h / 2 - ph / 2) <= max(8, ph * .03) else 0 if ph - y - h < y * .5 else 1
    return x + w / 2 - pw * ax if axis == 0 else -y - h / 2 + ph * (1 - ay)

curves = []
canvas_groups = []
positions = []
for component, prefix, rename in [(main, "ResultContent/", lambda name: NAMES.get(name, name)), (panel, "ResultContent/RewardPanel/", lambda name: "Reward" + name)]:
    items = component["transitions"][0]["items"]
    for child in component["children"]:
        name = child["name"]
        path = prefix + rename(name)
        tracks = [row for row in items if row["name"] == name]
        alpha = [row for row in tracks if row["kind"] == 4]
        visible = [row for row in tracks if row["kind"] == 8]
        if alpha or visible:
            canvas_groups.append(path)
            curves.append(make_curve(path, "UnityEngine.CanvasGroup", "m_Alpha", alpha + visible,
                lambda time, alpha=alpha, visible=visible: channel(alpha, time, float, 1) * channel(visible, time, lambda value: 1 if value else 0, 1)))
        scale = [row for row in tracks if row["kind"] == 2]
        for axis in range(2):
            if scale:
                curves.append(make_curve(path, "UnityEngine.Transform", "m_LocalScale." + "xy"[axis], scale,
                    lambda time, scale=scale, axis=axis: channel(scale, time, lambda value: value[axis], 1)))
        position = [row for row in tracks if row["kind"] == 0]
        for axis in range(2):
            if not position: continue
            axis_name = "xy"[axis]
            if not any((row.get("from") or row.get("value"))[axis_name + "Enabled"] for row in position): continue
            base = anchored_base(path, axis)
            original = child[axis_name]
            read = lambda value, axis_name=axis_name, original=original: value[axis_name] if value[axis_name + "Enabled"] else original
            curves.append(make_curve(path, "UnityEngine.RectTransform", "m_AnchoredPosition." + axis_name, position,
                lambda time, position=position, read=read, original=original, base=base, axis=axis: base + (channel(position, time, read, original) - original) * (1.5 if axis == 0 else -1.5)))
            positions.append(dict(path=path, axis=axis_name, base=base, sourceBase=original))

clips = {"entry": dict(schemaVersion="animation-clip/1", frameRate=60, loop=False, curves=curves)}
for key, duration, angle, kind in [("backdrop-spin", 10, -360, 0), ("star-spin", 1, -180, 5)]:
    tracks = [dict(time=0, duration=duration)]
    curve = make_curve("", "UnityEngine.Transform", "localEulerAnglesRaw.z", tracks, lambda time, duration=duration, angle=angle, kind=kind: angle * ease(kind, time / duration), duration)
    clips[key] = dict(schemaVersion="animation-clip/1", frameRate=60, loop=True, curves=[curve])
assets = []
for key, clip in clips.items():
    (OUTPUT / (key + ".json")).write_text(json.dumps(clip, separators=(",", ":")), encoding="utf8")
    filename = {"entry": "HomeSettlementUpgradeOpen", "backdrop-spin": "HomeSettlementUpgradeBackdropSpin", "star-spin": "HomeSettlementUpgradeStarSpin"}[key]
    base = "Assets/Data/Widgets/Home/SettlementUpgrade/" + filename
    state = "Open" if key == "entry" else "Spin"
    controller = dict(schemaVersion="animation-controller/1", parameters=[], layers=[dict(name="Base Layer", defaultState="default", states=[dict(id="default", name=state, clipPath=base + ".anim", speed=1, writeDefaultValues=False, transitions=[])])])
    (OUTPUT / (key + "-controller.json")).write_text(json.dumps(controller, indent=2), encoding="utf8")
    hosts = [""] if key == "entry" else ["ResultContent/n0"] if key == "backdrop-spin" else ["ResultContent/n" + str(index) for index in range(24, 34)]
    assets.append(dict(key=key, clipInput=key + ".json", controllerInput=key + "-controller.json", clipPath=base + ".anim", controllerPath=base + ".controller", animatorHosts=hosts, defaultState=state))
setup = dict(sourceComponentsSha256=hashlib.sha256((ROOT / "original-components.json").read_bytes()).hexdigest(), entryDuration=DURATION, samplingHz=FPS, keyTimePrecision="IEEE754 float32 before unique sort and slope derivation", assets=assets, canvasGroups=canvas_groups, positionBaselines=positions, notes=["Data derived offline; import-json dry-run then formal import by M. Controller JSON import requires a previously unused controller path; keep GUID via native edits on future iteration.", "Controller writeDefaultValues=false prevents nested rotation Animator from overriding alpha/scale owned by root entry Animator.", "All static geometry keeps the service's centered pivots, suitable for native rotation. Root entry Open is restarted by existing UISystem NotifyOpenWidget.", "Easing0/5/26/29 confirmed against retained independent-public Tween-EaseType/EaseManager; public support source is not the original app DLL implementation. Original package numeric times/values are retained.", "Clip baking uses linear samples at120Hz plus exact source boundaries; this is deterministic native-curve approximation, not a claim of byte-identical FGUI runtime interpolation."])
(OUTPUT / "native-setup.json").write_text(json.dumps(setup, indent=2), encoding="utf8")
print(json.dumps({"duration": DURATION, "entryCurves": len(curves), "canvasGroups": len(canvas_groups), "assets": len(assets), "positionBaselines": positions}))
