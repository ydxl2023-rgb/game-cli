"""Run the reviewed native feedback authoring in M's exclusive Unity lease, never during acceptance."""
import argparse
import hashlib
import json
import os
from pathlib import Path
import subprocess
import time

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
CLIENT = ROOT / "client"
CLI = CLIENT / "Library/UnityCLI/UnityCLI.exe"
parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument("phase", choices=["animation", "native", "metadata"])
parser.add_argument("--execute", action="store_true")
parser.add_argument("--output", type=Path)
args = parser.parse_args()
output = args.output or CLIENT / "Library/GameCLI/GrowthCapability" / ("feedback-author-" + str(time.time_ns()))
output = output.resolve()
assert output.is_relative_to((CLIENT / "Library").resolve())
assert args.execute, "Read HANDOFF.md, integrate exact sources and acquire M's exclusive Unity lease first."
output.mkdir(parents=True, exist_ok=False)
sequence = 0


def cli(*arguments):
    global sequence
    environment = dict(os.environ, UNITYCLI_REQUEST_TIMEOUT_SECONDS="180")
    process = subprocess.run([str(CLI), "--project", str(CLIENT), "--format", "json", *arguments],
        cwd=ROOT, capture_output=True, text=True, encoding="utf-8", timeout=240, env=environment)
    sequence += 1
    value = json.loads(process.stdout)
    (output / f"{sequence:03}-cli.json").write_text(json.dumps({"arguments": arguments, "exit": process.returncode,
        "response": value, "stderr": process.stderr}, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    assert process.returncode == 0 and value.get("ok"), value
    print(json.dumps({"command": arguments[:3], "status": value["status"]}), flush=True)
    return value["data"]


def formal(*arguments):
    cli(*arguments, "--dry-run")
    return cli(*arguments)


def native(dry_run, previous=None):
    request = CLIENT / "Library/GameCLI/GrowthCapability/battle-ui.request.json"
    result = CLIENT / "Library/GameCLI/GrowthCapability/battle-ui.result.json"
    assert not request.exists(), "Another native author request is queued; retain it and release this operation."
    if result.exists():
        result.unlink()
    payload = {"scope": "feedback", "dryRun": dry_run}
    if previous:
        payload["planSha256"] = previous["planSha256"]
    request.write_text(json.dumps(payload), encoding="utf-8")
    deadline = time.monotonic() + 180
    while not result.exists():
        if time.monotonic() >= deadline:
            raise TimeoutError("Native feedback request did not complete; retain it and investigate.")
        time.sleep(.2)
    value = json.loads(result.read_text(encoding="utf-8-sig"))
    assert "error" not in value, value
    return value


state = cli("run", "status")
assert not state["isPlaying"] and not state["isPaused"] and not state["isPlayingOrWillChangePlaymode"], state
clip = "Assets/Data/Widgets/Common/Micros/GrowthFeedback/GrowthFeedbackIn.anim"
controller = "Assets/Data/Widgets/Common/Micros/GrowthFeedback/GrowthFeedback.controller"
if args.phase == "animation":
    asset = json.loads((HERE / "manifest.json").read_text(encoding="utf-8"))["assets"][0]
    source = ROOT / asset["source"]
    assert hashlib.sha256(source.read_bytes()).hexdigest() == asset["sha256"]
    target = CLIENT / asset["destination"]
    if target.exists():
        assert hashlib.sha256(target.read_bytes()).hexdigest() == asset["sha256"]
    else:
        cli("asset", "import", "--src", str(source), "--dst", asset["destination"])
    formal("animator", "clip", "import-json", "--clip", clip, "--json",
        str(HERE / "GrowthFeedbackIn.animation.json"))
    formal("animator", "controller", "create", "--controller", controller)
    formal("animator", "state", "add", "--controller", controller,
        "--state", "GrowthFeedbackIn", "--clip", clip)
elif args.phase == "native":
    preview = native(True)
    (output / "native-preview.json").write_text(json.dumps(preview, ensure_ascii=False, indent=2), encoding="utf-8")
    applied = native(False, preview)
    (output / "native-applied.json").write_text(json.dumps(applied, ensure_ascii=False, indent=2), encoding="utf-8")
else:
    for widget, prefab in [
        ("UIExploreLevel", "Assets/Data/Widgets/Explore/UIExploreLevel.prefab"),
        ("UIExploreHorn", "Assets/Data/Widgets/Explore/UIExploreHorn.prefab"),
        ("UIBlacksmith", "Assets/Data/Widgets/Blacksmith/UIBlacksmith.prefab"),
        ("UIHomeHospital", "Assets/Data/Widgets/Hospital/UIHomeHospital.prefab"),
        ("UIBlacksmithConfirm", "Assets/Data/Widgets/Blacksmith/UIBlacksmithConfirm.prefab"),
    ]:
        formal("widget-metadata", widget, "--vm", widget.replace("UI", "VM", 1),
            "--prefab", prefab, "--path", widget)
cli("console", "--type", "error", "--count", "80")
print(json.dumps({"evidence": str(output), "phase": args.phase, "acceptancePassed": False}), flush=True)
