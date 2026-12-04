"""Independently compare original PNG profiles; never connect to Unity or edit inputs."""
from pathlib import Path
import hashlib
import json
import shutil
import zipfile

import numpy as np
import PIL
from PIL import Image, ImageDraw

HERE = Path(__file__).resolve().parent
ACCEPTANCE = HERE.parent
PAIR = ACCEPTANCE / "dev-native-resolution-pair"
ROUTE = ACCEPTANCE / "dev-native1080-route"
REFERENCE = Path("D:/sv_client/game-cli/.ai-debug/video-analysis/参考视频/deep/20261201-232020/full-frame-000244000ms.png")


def sha(path):
    result = hashlib.sha256()
    with path.open("rb") as stream:
        for block in iter(lambda: stream.read(8 * 1024 * 1024), b""):
            result.update(block)
    return result.hexdigest()


def read(path):
    return json.loads(path.read_text(encoding="utf-8-sig"))


inputs = [REFERENCE, *sorted(PAIR.glob("*.png")), *sorted(PAIR.glob("*.json")), PAIR / "run.py", PAIR / "resolution.jsonl", *sorted(ROUTE.glob("*.png")), ROUTE / "derived-images.json", ROUTE / "summary.json", ROUTE / "original-frames.zip", ROUTE / "timestamps.tsv", ROUTE / "native1080.jsonl", ROUTE / "run.py"]
before = {str(path): sha(path) for path in inputs}
originals = HERE / "original-inputs"
originals.mkdir(exist_ok=True)
shutil.copyfile(REFERENCE, originals / "reference-244000ms.png")
for filename in ["resolution-720-map.png", "native1080-map.png", "resolution-720-items.json", "resolution-1080-items.json", "comparison.json", "resolution.jsonl", "run.py"]:
    shutil.copyfile(PAIR / filename, originals / filename)

reference = Image.open(REFERENCE).convert("RGB")
native720 = Image.open(PAIR / "resolution-720-map.png").convert("RGB")
native1080 = Image.open(PAIR / "native1080-map.png").convert("RGB")
assert reference.size == native720.size == (720, 1600)
assert native1080.size == (1080, 2400)
profiles = {"native720": native720}
derivative_checks = {}
for label, method in [("bilinear", Image.Resampling.BILINEAR), ("bicubic", Image.Resampling.BICUBIC), ("lanczos", Image.Resampling.LANCZOS)]:
    derived = native1080.resize(reference.size, method)
    derived.save(HERE / f"independent-1080-to720-{label}.png")
    provided = Image.open(PAIR / f"1080-to720-{label}.png").convert("RGB")
    difference = np.abs(np.array(derived, dtype=float) - np.array(provided, dtype=float))
    derivative_checks[label] = {"rgbExact": derived.tobytes() == provided.tobytes(), "rgbMae": float(difference.mean()), "maximumChannelDifference": float(difference.max()), "note": "Independent Pillow build may round/filter differently; supplied and independently derived profiles measured separately"}
    profiles[label] = derived
    profiles["provided-" + label] = provided

# Fixed source/output pixel coordinates; no search, translation, exposure, recolor or local warp.
regions = {"caption": [8, 428, 72, 457], "tier": [10, 462, 37, 478], "allItems": [8, 462, 72, 646], "firstItem": [8, 462, 72, 522]}
metrics = {}
developer_comparison = read(PAIR / "comparison.json")
developer_names = {"native720": "resolution-720-map.png", "bilinear": "1080-to720-bilinear.png", "bicubic": "1080-to720-bicubic.png", "lanczos": "1080-to720-lanczos.png"}
for profile, image in profiles.items():
    metrics[profile] = {}
    for name, box in regions.items():
        actual = np.array(image.crop(box), dtype=np.float64)
        source = np.array(reference.crop(box), dtype=np.float64)
        delta = np.abs(actual - source)
        # Reproduce declared RGB and signed-gradient metrics independently.
        signed_gradient = sum(float(np.abs(np.diff(actual, axis=axis) - np.diff(source, axis=axis)).mean()) for axis in (0, 1)) / 2
        # Additional simple metric: Rec709 luma absolute difference; no fitting parameters.
        luma_weights = np.array([0.2126, 0.7152, 0.0722])
        luma_delta = np.abs((actual - source) @ luma_weights)
        result = {"rgbMae": float(delta.mean()), "rgbMedianAbsoluteError": float(np.median(delta)), "rgbP90AbsoluteError": float(np.quantile(delta, 0.9)), "signedGradientMae": signed_gradient, "rec709LumaMae": float(luma_delta.mean())}
        if profile == "native720" or profile.startswith("provided-"):
            declared = developer_comparison["profiles"][developer_names[profile.replace("provided-", "")]][name]
            assert abs(result["rgbMae"] - declared["rgbMeanAbsoluteDifference"]) < 1e-10
            assert abs(result["signedGradientMae"] - declared["gradientMeanAbsoluteDifference"]) < 1e-10
        metrics[profile][name] = result

geometry = []
low = read(PAIR / "resolution-720-items.json")
high = read(PAIR / "resolution-1080-items.json")
assert len(low) == len(high)
for a, b in zip(low, high):
    for key in ("name", "active", "text", "sprite", "font", "fontSize"):
        assert a[key] == b[key], (a["name"], key)
    maximum = float(np.max(np.abs(np.array(a["corners"]) - np.array(b["corners"]) / 1.5)))
    geometry.append({"name": a["name"], "maximumOutputPixelError": maximum})
assert max(item["maximumOutputPixelError"] for item in geometry) < 0.001

route_derivatives = []
for item in read(ROUTE / "derived-images.json"):
    path = ROUTE / item["native"]
    assert sha(path) == item["nativeSha256"]
    native = Image.open(path)
    review_name = item["native"].replace("-native1080.png", "-review720.png")
    supplied = Image.open(ROUTE / review_name)
    assert native.size == (1080, 2400) and supplied.size == (720, 1600)
    expected = native.resize((720, 1600), Image.Resampling.BILINEAR)
    delta = np.abs(np.array(expected.convert("RGBA"), dtype=float) - np.array(supplied.convert("RGBA"), dtype=float))
    route_derivatives.append({"native": item["native"], "review": review_name, "nativeSha256": sha(path), "independentBilinearPixelMae": float(delta.mean()), "maximumChannelDifference": float(delta.max())})
route_summary = read(ROUTE / "summary.json")
assert sha(ROUTE / "original-frames.zip") == route_summary["rawZipSha256"]
with zipfile.ZipFile(ROUTE / "original-frames.zip") as archive:
    frame_names = [name for name in archive.namelist() if name.endswith(".jpg")]
    assert len(frame_names) == route_summary["frames"] == 1520
    stamps = archive.read("frames.tsv")
    assert stamps == (ROUTE / "timestamps.tsv").read_bytes()
    assert Image.open(archive.open(frame_names[0])).size == (720, 1600)

# A separately authored fixed-crop inspection sheet, enlarged with nearest solely for readability.
box = (0, 420, 105, 680)
sheet = Image.new("RGB", (420 * 3, 1040 + 40), "#eeeeee")
draw = ImageDraw.Draw(sheet)
for index, (label, image) in enumerate([("reference244s", reference), ("actual native720", native720), ("actual1080 ->720 bilinear", profiles["bilinear"]) ]):
    draw.text((index * 420 + 5, 12), label, fill="black")
    sheet.paste(image.crop(box).resize((420, 1040), Image.Resampling.NEAREST), (index * 420, 40))
sheet.save(HERE / "independent-fixed-roi-pair.png")
after = {str(path): sha(path) for path in inputs}
assert before == after
result = {"method": "Independent PNG resize, fixed-coordinate metrics and geometry normalization; no Unity calls", "pillowVersion": PIL.__version__, "referenceSize": reference.size, "nativeSizes": [native720.size, native1080.size], "regions": regions, "profiles": metrics, "providedResizeComparison": derivative_checks, "normalizedGeometry": geometry, "routeNativePngDerivatives": route_derivatives, "developerRouteArchiveVerified": route_summary, "runtimeRouteIsDevelopmentEvidence": True, "inputsUnchanged": before == after, "recommendation": "Use1080x2400 internal render with explicitly derived720x1600 comparison output", "originalRenderMetadataRecovered": False, "wholeGoalAccepted": False}
(HERE / "measurements.json").write_text(json.dumps(result, indent=2) + "\n", encoding="utf-8")
(HERE / "input-sha256.json").write_text(json.dumps(before, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")
print(json.dumps({"metrics": metrics, "maxGeometryError": max(item["maximumOutputPixelError"] for item in geometry), "inputsUnchanged": True, "routePngDerivatives": len(route_derivatives)}, indent=2))
