"""Fit event-relative iris parameters from preserved original/current pixels; never operate Unity."""
from pathlib import Path
import json
import re
import subprocess

import numpy as np
from PIL import Image

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[3]
OUTPUT = HERE / "iris-fit"
OUTPUT.mkdir(exist_ok=True)
REFERENCE = Path("D:/sv_client/game-cli/.ai-debug/video-analysis/参考视频/deep/20261201-232020")
SOURCE_VIDEO = Path("D:/sv_client/参考视频.mp4")
FFMPEG = ROOT.parents[2] / ".codex/skills/analyze-video/bin/ffmpeg.exe"
CURRENT = ROOT / "tools/first-battle/fidelity/acceptance/dev-map-dispatch-1"


def rgb(path, flip=False):
    with Image.open(path) as image:
        image = image.convert("RGB")
        if flip:
            image = image.transpose(Image.Transpose.FLIP_TOP_BOTTOM)
        return np.asarray(image, dtype=np.float64)


def fit(before, after):
    # A black source overlay changes luminance, preserving chromaticity on static scene pixels.
    pre = before.mean(axis=2)
    post = after.mean(axis=2)
    ratio = post / np.maximum(pre, 1)
    alpha = np.clip(1 - ratio, 0, 1)
    chroma = np.max(np.abs(before / np.maximum(pre[:, :, None], 1)
                          - after / np.maximum(post[:, :, None], 1)), axis=2)
    mask = (pre > 45) & (post > 8) & (alpha > .04) & (alpha < .96) & (chroma < .10)
    mask[:65] = False
    mask[1530:] = False
    sample = np.zeros_like(mask)
    sample[::3, ::3] = True
    mask &= sample
    y, x = np.nonzero(mask)
    u_grid = np.linspace(0, 1, 10001)
    inverse = np.interp(alpha[mask], u_grid * u_grid * (3 - 2 * u_grid), u_grid)
    matrix = np.column_stack((2*x, 2*y, 400*inverse, np.ones_like(x)))
    target = x*x + y*y - 40000*inverse*inverse
    initial = np.linalg.lstsq(matrix, target, rcond=None)[0][:3]
    estimate = np.append(initial, 200.0)
    for _ in range(80):
        dx = estimate[0] - x
        dy = estimate[1] - y
        distance = np.sqrt(dx*dx + dy*dy)
        residual = distance - estimate[2] - estimate[3]*inverse
        scale = max(1.0, float(np.median(np.abs(residual))) * 1.5)
        weight = np.minimum(1, scale / np.maximum(np.abs(residual), .001))
        jacobian = np.column_stack((dx/np.maximum(distance, .001), dy/np.maximum(distance, .001),
                                    -np.ones_like(distance), -inverse))
        step = np.linalg.lstsq(jacobian * weight[:, None], -residual * weight, rcond=None)[0]
        estimate += np.clip(step, -100, 100)
        estimate[3] = np.clip(estimate[3], 10, 500)
        if np.linalg.norm(step) < .00001:
            break
    residual = np.sqrt((estimate[0]-x)**2 + (estimate[1]-y)**2) - estimate[2] - estimate[3]*inverse
    keep = np.abs(residual) < max(3, 3 * np.median(np.abs(residual)))
    return dict(centerTopLeft=[float(estimate[0]), float(estimate[1])], radius=float(estimate[2]),
                edgeWidth=float(estimate[3]),
                impliedProgress=float((1600+estimate[3]-estimate[2])/(1600+2*estimate[3])), samples=int(len(x)),
                inlierSamples=int(keep.sum()), medianRadialResidual=float(np.median(np.abs(residual))),
                p90RadialResidual=float(np.quantile(np.abs(residual), .9)),
                initial=initial.tolist())


def red_count(pixels):
    pixels = pixels[1400:1570, 180:540]
    return int(((pixels[:, :, 0] > 100) & (pixels[:, :, 1] < 85)
                & (pixels[:, :, 2] < 85) & (pixels[:, :, 0] > pixels[:, :, 1]*1.6)).sum())


logs = [json.loads(line) for line in (CURRENT / "dispatch.jsonl").read_text(encoding="utf8").splitlines()]
begin = next(row for row in logs if row["args"][0] == "call" and "Begin" in row["args"])
clicked = next(row for row in logs if row["args"][0] == "call" and "Click" in row["args"]
               and any("DepartClick" in arg for arg in row["args"]))
relative_click = clicked["time"] - begin["time"]
capture = Path((CURRENT / "source.txt").read_text(encoding="utf8"))
frames = [(float(line.split("\t")[0]), line.split("\t")[1])
          for line in (capture / "frames.tsv").read_text(encoding="utf8").splitlines()]


def current_frame(time):
    stamp, name = min(frames, key=lambda row: abs(row[0]-time))
    pixels = rgb(capture/name, flip=True)
    Image.fromarray(pixels.astype(np.uint8)).save(OUTPUT / ("current-"+str(round(stamp, 5))+".png"))
    return stamp, pixels


native_base_time, native_base = current_frame(relative_click + 1.2)
results = {"method": "Black-overlay static-scene luminance ratio; invert smoothstep and independently fit center/radius/edge width",
           "clockLimit": "Current CLI completion clocks are approximate; source frame PTS and JPG cadence bound temporal precision",
           "currentClickCliSeconds": relative_click, "currentBaseSeconds": native_base_time,
           "reference": [], "current": []}
source_base = rgb(REFERENCE / "full-frame-000255393ms.png")
for timestamp in (255.924, 256.05):
    data = fit(source_base, rgb(REFERENCE / ("full-frame-" + str(round(timestamp*1000)).zfill(9) + "ms.png")))
    data.update(frameTime=timestamp, inferredIrisStart=timestamp-data["impliedProgress"])
    results["reference"].append(data)
for target in (relative_click+1.7, relative_click+1.85):
    timestamp, pixels = current_frame(target)
    data = fit(native_base, pixels)
    data.update(frameTime=timestamp, inferredIrisStart=timestamp-data["impliedProgress"],
                inferredIrisDelayFromCliClick=timestamp-data["impliedProgress"]-relative_click)
    results["current"].append(data)

# Determine reference button disappearance using native-frame cropped evidence near the transition.
button_directory = OUTPUT / "reference-button"
button_directory.mkdir(exist_ok=True)
command = [str(FFMPEG), "-hide_banner", "-y", "-ss", "253.95", "-i", str(SOURCE_VIDEO), "-t", "0.5",
           "-vf", "crop=360:170:180:1400,showinfo", "-vsync", "0", str(button_directory/"%05d.png")]
run = subprocess.run(command, capture_output=True, encoding="utf8", errors="replace")
(OUTPUT / "reference-button-ffmpeg.log").write_text(run.stderr, encoding="utf8")
run.check_returncode()
pts = [float(value) for value in re.findall(r"pts_time:([0-9.]+)", run.stderr)]
paths = sorted(button_directory.glob("*.png"))
button_samples = []
for path, delta in zip(paths, pts):
    pixels = rgb(path)
    count = int(((pixels[:, :, 0] > 100) & (pixels[:, :, 1] < 85) & (pixels[:, :, 2] < 85)
                 & (pixels[:, :, 0] > pixels[:, :, 1]*1.6)).sum())
    button_samples.append(dict(file=path.name, sourceTime=253.95+delta, redPixels=count))
maximum = max(sample["redPixels"] for sample in button_samples)
first_hidden = next(index for index, sample in enumerate(button_samples) if sample["redPixels"] < maximum*.2)
results["referenceDepartWindow"] = [button_samples[max(0, first_hidden-1)]["sourceTime"],
                                    button_samples[first_hidden]["sourceTime"]]
results["referenceButtonSamples"] = button_samples
for data in results["reference"]:
    data["delayFromReferenceClickWindow"] = [data["inferredIrisStart"]-time
                                              for time in reversed(results["referenceDepartWindow"])]
(OUTPUT / "fit.json").write_text(json.dumps(results, indent=2), encoding="utf8")
print(json.dumps({key: value for key, value in results.items() if key != "referenceButtonSamples"}))
