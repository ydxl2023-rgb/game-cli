"""Retain every observed live-owner speed mismatch, including control transition frames."""
from pathlib import Path
import hashlib
import json
import sys

folder = Path(sys.argv[1]).resolve()
source = folder / "independent-speed-frames.json"
frames = json.loads(source.read_text(encoding="utf8"))
failures = []
counts = {"actors": 0, "sequences": 0, "effects": 0}
retired_effects = []
for frame in frames:
    if "observerError" in frame:
        failures.append(frame)
        continue
    closed_ids = {lane["id"] for lane in frame["lanes"] if lane["closed"]}
    for lane in frame["lanes"]:
        if lane["closed"]:
            if lane["entrance"] or lane["completion"]:
                failures.append({"frame": frame["frame"], "kind": "closedNativeSequence", "id": lane["id"]})
            continue
        for actor in lane["actors"]:
            counts["actors"] += 1
            if actor["speed"] != frame["runtimeSpeed"]:
                failures.append({"frame": frame["frame"], "kind": "actor", "id": actor["id"],
                                 "actual": actor["speed"], "expected": frame["runtimeSpeed"]})
        for key in ("entrance", "completion"):
            if lane[key]:
                counts["sequences"] += 1
                if lane[key]["speed"] != frame["runtimeSpeed"]:
                    failures.append({"frame": frame["frame"], "kind": key, "id": lane["id"]})
    for effect in frame["effects"]:
        if effect["lane"] in closed_ids:
            retired_effects.append({"frame": frame["frame"], "effect": effect["id"],
                                    "lane": effect["lane"], "retainedSpeed": effect["speed"],
                                    "runtimeSpeed": frame["runtimeSpeed"], "elapsed": effect["elapsed"]})
            continue
        counts["effects"] += 1
        expected = frame["runtimeSpeed"] if effect["lane"] else 1
        if effect["speed"] != expected:
            failures.append({"frame": frame["frame"], "kind": "effect", "id": effect["id"],
                             "actual": effect["speed"], "expected": expected})
result = {"passed": not failures, "counts": counts, "failures": failures,
          "retiredEffects": retired_effects,
          "retiredEffectRule": "Closed lane has no active native sequences; deferred-destruction effects retain their last speed. No nonexistent runtime speed0 is applied.",
          "inputSha256": hashlib.sha256(source.read_bytes()).hexdigest()}
(folder / "independent-per-frame-speed.json").write_text(json.dumps(result, indent=2), encoding="utf8")
print(json.dumps({"case": folder.name, "passed": result["passed"], "counts": counts,
                  "failures": len(failures)}))
