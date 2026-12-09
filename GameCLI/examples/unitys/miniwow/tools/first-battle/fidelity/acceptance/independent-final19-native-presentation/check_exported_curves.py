"""Independently compare retained native samples with decoded source alpha semantics."""
import hashlib
import json
from pathlib import Path
import sys

HERE = Path(__file__).resolve().parent
STUDY = HERE.parent.parent / "room-flow-source"
ROOT = HERE.parents[4]
source_path = STUDY / "source.json"
samples_path = STUDY / "native-curve-samples-final17.json"
if len(sys.argv) > 1:
    samples_path = Path(sys.argv[1]).resolve()
source = json.loads(source_path.read_text(encoding="utf8"))
clips = json.loads(samples_path.read_text(encoding="utf8"))
over = {item["name"]: item for item in source["overTransition"]["items"] if "duration" in item}
boss = source["bossTransition"]["items"][0]
assert over["n184"] == {**over["n185"], "target": 13, "name": "n184"}
assert source["routeShade"]["fillColor"] == [0, 0, 0, 153]
rows = []
for clip in clips:
    for channel in clip["channels"]:
        binding = channel["path"]
        if clip["path"].endswith("BossReveal.anim"):
            track, maximum, duration = boss, 1.0, .25
            assert channel["type"] == "UnityEngine.CanvasGroup"
            assert channel["property"] == "m_Alpha" and binding == ""
        else:
            track = over["n186" if binding.startswith("Shade") else "n184"]
            maximum = 153 / 255 if binding.startswith("Shade") else 1.0
            duration = .75
            assert channel["type"] == "UnityEngine.UI.Image"
            assert channel["property"] == "m_Color.a"
            assert binding.startswith(("Shade", "ResultSeal"))
        assert track["ease"] == 5 and track["from"] == 0 and track["to"] == 1
        assert not track["repeat"] and not track["yoyo"] and not track["path"]
        assert abs(clip["length"] - duration) < 1e-6
        errors = []
        for time, actual in channel["samples"]:
            phase = max(0.0, min(1.0, (time - track["time"]) / track["duration"]))
            expected = maximum * (1 - (1 - phase) ** 2)
            errors.append(abs(actual - expected))
        assert len(errors) == 1001
        rows.append({"clip": clip["path"], "binding": binding, "points": len(errors),
                     "maxError": max(errors), "passed": max(errors) <= 1e-6})
assert len(rows) == 7
result = {
    "scope": "Independent offline math on retained developer-exported native samples; no fresh Unity sample or runtime binding/clock/pixel acceptance claimed",
    "passed": all(row["passed"] for row in rows),
    "inputHashes": {path.name: hashlib.sha256(path.read_bytes()).hexdigest()
                    for path in (source_path, samples_path)},
    "samples": sum(row["points"] for row in rows),
    "rows": rows,
}
target = HERE / (samples_path.parent.name + "-fresh-curve-comparison.json") if len(sys.argv) > 1 else HERE / "independent-exported-curve-comparison.json"
target.write_text(
    json.dumps(result, indent=2), encoding="utf8")
print(json.dumps({"passed": result["passed"], "samples": result["samples"],
                  "maxError": max(row["maxError"] for row in rows)}))
