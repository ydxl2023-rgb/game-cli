"""Re-read original binary at independently observed float32 clip times; never touches Unity."""
from pathlib import Path
import hashlib
import json
import struct
import subprocess
import sys

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[4]
case = Path(sys.argv[1]).resolve()
source = case / "independent-boss-hud-frames.json"
frames = json.loads(source.read_text(encoding="utf8"))
observations = [(frame["frame"], graphic) for frame in frames for passage in frame.get("passages", [])
                for graphic in passage["warnings"] if graphic["active"]]
times = sorted({struct.unpack("<f", struct.pack("<f", graphic["animationTime"]))[0] for _, graphic in observations})
times_path = case / "original-warning-input-times.json"
times_path.write_text(json.dumps(times), encoding="utf8")
pose_path = case / "original-warning-at-observed-times.json"
assert not pose_path.exists(), "Preserve prior output"
executable = ROOT / "tools/first-battle/fidelity/presentation-source/bin/Debug/net10.0/WarningPose.dll"
command = ["dotnet", str(executable), str(ROOT), str(times_path), str(pose_path)]
result = subprocess.run(command, capture_output=True, encoding="utf8", errors="replace")
(case / "original-warning-reader-command.json").write_text(json.dumps({"command": command,
    "exit": result.returncode, "stdout": result.stdout, "stderr": result.stderr,
    "readerAssemblySha256": hashlib.sha256(executable.read_bytes()).hexdigest()}, indent=2), encoding="utf8")
assert result.returncode == 0, result.stderr
original = json.loads(pose_path.read_text(encoding="utf8"))
poses = {struct.pack("<f", pose["time"]): {slot["name"]: slot for slot in pose["slots"]} for pose in original["poses"]}
failures = []
births = {}
slot_count = 0
rgba_error = scale_error = 0
for frame, graphic in observations:
    births.setdefault(graphic["id"], {"frame": frame, "trackTime": graphic["trackTime"], "source": graphic["source"]})
    error = max(abs(value - 234) for value in graphic["localEffectiveScale"])
    scale_error = max(scale_error, error)
    if error > .0001 or graphic["speed"] != 1:
        failures.append({"frame": frame, "kind": "sourceScaleOrIndependentSpeed", "graphic": graphic["id"]})
    pose = poses[struct.pack("<f", graphic["animationTime"])]
    for slot in graphic["slots"]:
        expected = pose[slot["name"]]
        error = max(abs(a - b) for a, b in zip(slot["rgba"], expected["rgba"]))
        rgba_error = max(rgba_error, error)
        slot_count += 1
        if error > 2e-6 or slot["attachment"] != expected["attachment"]:
            failures.append({"frame": frame, "kind": "originalSlotPose", "slot": slot, "expected": expected})
if len(births) != 3 or any(value["trackTime"] != 0 for value in births.values()):
    failures.append({"kind": "threeNativeZeroTimeBirths", "births": births})
output = {"passedWithinScope": bool(slot_count and not failures), "sourceSha256": hashlib.sha256(source.read_bytes()).hexdigest(),
          "originalBinarySha256": original["binarySha256"], "observations": len(observations), "uniqueFloat32Times": len(times),
          "slotChecks": slot_count, "maximumRgbaError": rgba_error, "maximumScaleError": scale_error,
          "births": births, "failures": failures,
          "scope": "Actual supplied original binary poses and derived native conversion; not external original engine bodies or video pixel equivalence"}
(case / "independent-warning-comparison.json").write_text(json.dumps(output, indent=2), encoding="utf8")
print(json.dumps({key: output[key] for key in ("passedWithinScope", "observations", "slotChecks", "maximumRgbaError", "maximumScaleError")}))
