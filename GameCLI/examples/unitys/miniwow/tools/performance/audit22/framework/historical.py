"""Recompute archived Editor runs using only frame JSON, logs and historical fingerprints."""
import csv
import hashlib
import json
from pathlib import Path
import math
import re
import sys


ROOT = Path(__file__).resolve().parent
ARCHIVE = ROOT.parents[3] / "outputs/sqlite-save"
LOGS = Path(sys.argv[1] if len(sys.argv) > 1 else "D:/MWBuild-20261222")
RUNS = {"before": "172037", "after": "171856", "before-late": "172235", "after-late": "172416",
        "before-trade": "173107", "after-trade": "172821", "before-recovery": "173807", "after-recovery": "173950"}
inputs = json.loads((ARCHIVE / "frame-inputs.json").read_bytes())
summary = []
outliers = []
logs = []
present = []
history = list(csv.DictReader((ARCHIVE / "frames.csv").open(encoding="utf-8-sig")))


def percentile(values, p):
    return sorted(values)[math.ceil(len(values) * p / 100) - 1]


def save(name, rows):
    with (ROOT / name).open("w", newline="", encoding="utf-8") as out:
        writer = csv.DictWriter(out, rows[0])
        writer.writeheader()
        writer.writerows(rows)


for label, serial in RUNS.items():
    group = label.split("-")[0]
    run = LOGS / (group + "-20261222-" + serial)
    source = (ARCHIVE / (label + "-frames.json")).read_bytes()
    assert source == (run / "frames.json").read_bytes()
    data = json.loads(source)
    assert [data[k] for k in ("width", "height", "targetFrameRate", "quality")] == inputs[label][:4]
    assert inputs[label] == inputs["after" + label[len(group):]]
    log = (run / "editor.log").read_bytes()
    text = log.decode("utf-8", "replace").split("\n")
    for line, row in enumerate(text, 1):
        if re.match(r"^\[Performance\] (Application\.(Idle|Tick)|EditorApplication.update: FrameRun.Tick|GameView.Paint)\s+:", row):
            logs.append(dict(run=run.name, label=label, line=line, evidence=" ".join(row.split())))
    rows = data["frames"]
    assert all(a["number"] + 1 == b["number"] for a, b in zip(rows, rows[1:]))
    phases = list(dict.fromkeys(r["phase"] for r in rows))
    prior = [h for h in history if h["build"] == label]
    assert len(prior) == len(phases)
    present.append(dict(run=run.name, label=label, n=len(rows), frame_sha256=hashlib.sha256(source).hexdigest(),
                        editor_log_sha256=hashlib.sha256(log).hexdigest()))
    for phase, expected in zip(phases, prior):
        window = [r for r in rows if r["phase"] == phase]
        name = expected["scenario"]
        intervals = [r["ms"] for r in window]
        fps = len(intervals) * 1000 / sum(intervals)
        assert round(fps, 3) == float(expected["fps"]) and len(intervals) == int(expected["n"])
        for p in (50, 95, 99):
            assert round(percentile(intervals, p), 3) == float(expected[f"p{p}_ms"])
        assert sum(r["allocated"] for r in window) == int(expected["gc_bytes"])
        quantized = lambda center: sum(abs(t - center) <= 5 for t in intervals)
        summary.append(dict(label=label, phase=phase, name=name, frames=len(intervals), fps=round(fps, 3),
                            median_ms=round(percentile(intervals, 50), 3), p95_ms=round(percentile(intervals, 95), 3),
                            peak_ms=round(max(intervals), 3), approx_100_ms=quantized(100), approx_200_ms=quantized(200),
                            under_10_ms=sum(t < 10 for t in intervals),
                            **{f"gt_{n}": sum(t > n for t in intervals) for n in (50, 100, 500, 1000)}))
    for i, r in enumerate(rows):
        if r["ms"] <= 50:
            continue
        outliers.append(dict(label=label, phase=r["phase"], frame=r["number"], ms=round(r["ms"], 4),
                             main_last_ms=r["main"] / 1e6, alloc_last_bytes=r["allocated"],
                             collections_delta=(r["gc"] - rows[i-1]["gc"]) if i else "",
                             nearest_main_max_ms=max(f["main"] for f in rows[max(0, i-1):i+2]) / 1e6))
save("history.csv", summary)
save("historical_long_frames.csv", outliers)
save("idle_evidence.csv", logs)
save("history_inputs.csv", present)
print("checked windows", len(summary), "frames", sum(r["n"] for r in present))
for label in RUNS:
    print(label, *(sum(s[f"gt_{n}"] for s in summary if s["label"] == label) for n in (50, 100, 500, 1000)))
