"""Compare retained native samples with literal public CustomEase and conventional bisect."""
from pathlib import Path
import bisect
import hashlib
import json
import shutil

import numpy as np

HERE = Path(__file__).resolve().parent
OUT = HERE / "independent-audit/custom-ease"
OUT.mkdir(exist_ok=True)
source = json.loads((HERE / "source.json").read_text(encoding="utf8"))
native = json.loads((HERE / "native-audit.json").read_text(encoding="utf8"))
shutil.copyfile(HERE / "native-audit.json", OUT / "native-audit.json")
shutil.copyfile(HERE / "compare_native.py", OUT / "developer-compare_native.py.txt")
root = HERE.parents[3]
shutil.copyfile(root / "client/Assets/Editor/MiniwowBattleMapSetup.cs", OUT / "reviewed-MiniwowBattleMapSetup.cs.txt")
shutil.copyfile(root / "client/Assets/Editor/MiniwowBattleNumberSetup.cs", OUT / "reviewed-MiniwowBattleNumberSetup.cs.txt")
cache = {}


def points(track, use_float32, public_gpath=False):
    key = (json.dumps(track["customEase"]), use_float32, public_gpath)
    if key in cache:
        return cache[key]
    f = np.float32 if use_float32 else float
    spec = track["customEase"]
    p0, p1, p2, p3 = [np.array(value, dtype=np.float32 if use_float32 else np.float64) for value in [spec[0]["point"], spec[0]["control1"], spec[0]["control2"], spec[1]["point"]]]
    result = []
    for i in range(201):
        t = f(f(i) / f(200))
        if public_gpath and i < 200:
            delta = p3 - p0
            length = f(np.sqrt(f(f(delta[0] * delta[0]) + f(delta[1] * delta[1]))))
            remaining = f(f(t * length) - length)
            t = f(f(1) + f(remaining / length))
        u = f(f(1) - t)
        result.append(u * u * u * p0 + f(3) * u * u * t * p1 + f(3) * u * t * t * p2 + t * t * t * p3)
    result[0] = np.array([0, 0], dtype=p0.dtype)
    result[-1] = np.array([1, 1], dtype=p0.dtype)
    result.sort(key=lambda point: point[0])
    cache[key] = result
    return result


def custom(track, progress, method, use_float32=False):
    f = np.float32 if use_float32 else float
    progress = f(progress)
    if progress <= 0:
        return f(0), 0
    if progress >= 1:
        return f(1), 200
    samples = points(track, use_float32, method == "public-gpath")
    if method == "bisect":
        current = max(0, min(199, bisect.bisect_right([point[0] for point in samples], progress) - 1))
    else:
        low, high, current = 0, 200, 0
        while low != high:
            current = low + (high - low) // 2
            x = samples[current][0]
            if progress == x:
                break
            if progress > x:
                if low == current:
                    current = high
                    break
                low = current
            else:
                if high == current:
                    current = low
                    break
                high = current
    a = samples[current]
    b = np.array([1, 1], dtype=a.dtype) if current == 200 else samples[current + 1]
    with np.errstate(invalid="ignore", divide="ignore"):
        slope = f(f(b[1] - a[1]) / f(b[0] - a[0])) if b[0] != a[0] else f(0)
    if np.isnan(slope):
        slope = f(0)
    return f(a[1] + f(progress - a[0]) * slope), current


def expected(tracks, time, kind, coordinate, method, use_float32):
    f = np.float32 if use_float32 else float
    time = f(time)
    applicable = [item for item in tracks if item["kind"] == kind and f(item["time"]) <= time + f(1e-8)]
    item = applicable[-1]
    read = lambda value: f(value if coordinate is None else value[coordinate])
    if "value" in item:
        return float(read(item["value"]))
    progress = f(min(f(1), max(f(0), f(f(time - f(item["time"])) / f(item["duration"])))))
    factor = f(f(1) - f(f(1) - progress) * f(f(1) - progress)) if item["ease"] == 5 else custom(item, progress, method, use_float32)[0]
    return float(f(read(item["from"]) + f(read(item["to"]) - read(item["from"])) * factor))


comparisons = []
for row in native:
    original = next(item for item in source["components"] if item["name"] == row["name"])
    tracks = original["transitions"][0]["items"]
    report = {"name": row["name"], "nativeSamples": len(row["samples"]), "comparisons": {}}
    for mode in [("bisect-double", "bisect", False), ("public-double", "public", False), ("public-float32-direct-cubic", "public", True), ("public-float32-single-GPath", "public-gpath", True)]:
        label, method, single = mode
        maxima = dict(x=0.0, y=0.0, scale=0.0, alpha=0.0)
        worst = {}
        for sample in row["samples"]:
            t = sample["time"]
            errors = {"x": abs(sample["xy"][0] - expected(tracks, t, 0, "x", method, single) * 1.5), "y": abs(sample["xy"][1] + expected(tracks, t, 0, "y", method, single) * 1.5), "alpha": abs(sample["alpha"] - expected(tracks, t, 4, None, method, single)), "scale": max(abs(sample["scale"][c] - expected(tracks, t, 2, c, method, single)) for c in range(2))}
            for channel, error in errors.items():
                if error > maxima[channel]:
                    maxima[channel] = error
                    worst[channel] = {"time": t, "error": error}
        report["comparisons"][label] = {"maximumAbsoluteError": maxima, "worst": worst}
    comparisons.append(report)

common = next(item for item in source["components"] if item["name"] == "BattleText_Common")
demonstrations = []
for index, track in enumerate(common["transitions"][0]["items"]):
    if track.get("ease") != 31:
        continue
    samples = points(track, False)
    # A point within an interval makes the segment-selection difference explicit.
    j = 80
    progress = float((samples[j][0] + samples[j + 1][0]) / 2)
    pub, upper = custom(track, progress, "public")
    conventional, lower = custom(track, progress, "bisect")
    near_one = float((samples[199][0] + 1) / 2)
    public_end, last = custom(track, near_one, "public")
    bisect_end, _ = custom(track, near_one, "bisect")
    demonstrations.append({"trackIndex": index, "kind": track["kind"], "time": track["time"], "duration": track.get("duration"), "interiorInput": progress, "publicSelectedSegment": [upper, upper + 1], "conventionalSelectedSegment": [lower, lower + 1], "publicValue": float(pub), "conventionalValue": float(conventional), "lastIntervalInput": near_one, "publicLastIntervalValue": float(public_end), "conventionalLastIntervalValue": float(bisect_end), "publicLastIntervalSelectedIndex": last})

result = {"status": "offline retained-native-sample comparison; no Unity execution", "nativeAuditSha256": hashlib.sha256((HERE / "native-audit.json").read_bytes()).hexdigest(), "publicCustomEaseSha256": hashlib.sha256((HERE / "independent-public/Tween-EaseType.cs.txt").read_bytes()).hexdigest(), "findings": ["Public Evaluate chooses upper sample then successor except exact sample hits, unlike conventional lower/upper interpolation", "Public Evaluate therefore can have small right-side jumps at sample knots and holds1 over the last open interval", "Direct-cubic float32 mode approximates target arithmetic, not full original-DLL/GPath identity", "Continuous native AnimationCurve baking may introduce another residual and cannot represent jumps exactly"], "components": comparisons, "segmentDemonstrations": demonstrations}
(OUT / "comparison.json").write_text(json.dumps(result, indent=2) + "\n", encoding="utf8")
print(json.dumps(result, indent=2))
