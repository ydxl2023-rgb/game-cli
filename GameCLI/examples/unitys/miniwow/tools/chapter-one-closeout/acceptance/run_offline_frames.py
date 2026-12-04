"""Reuse independent frame comparators on current evidence, without calling Unity."""
from pathlib import Path
import argparse
import hashlib
import json
import subprocess
import sys

HERE = Path(__file__).resolve().parent
OLD = HERE.parents[1] / "first-battle/fidelity/acceptance/independent-final19-native-presentation"


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--case", type=Path, required=True)
    parser.add_argument("--label", required=True)
    parser.add_argument("--speed", type=int, choices=(1, 2), default=1)
    parser.add_argument("--multi", action="store_true")
    args = parser.parse_args()
    folder = args.case.resolve() / args.label
    report = args.case.resolve() / (args.label + "-report.json")
    archive = folder / "offline-auditor-sources"
    archive.mkdir(exist_ok=False)
    records = []

    def run(name, command):
        process = subprocess.run(command, capture_output=True, encoding="utf-8", errors="replace")
        (folder / (name + "-stdout.txt")).write_text(process.stdout, encoding="utf-8")
        (folder / (name + "-stderr.txt")).write_text(process.stderr, encoding="utf-8")
        records.append({"name": name, "command": command, "exit": process.returncode})
        (folder / "offline-execution.json").write_text(json.dumps(records, indent=2), encoding="utf-8")
        print(json.dumps({"name": name, "exit": process.returncode, "stdout": process.stdout.strip()}), flush=True)
        assert process.returncode == 0, name

    playback = HERE / "audit_playback.py"
    (archive / playback.name).write_bytes(playback.read_bytes())
    run("ordered-playback", [sys.executable, str(playback), "--frames", str(folder / "independent-room-flow-frames.json"),
        "--report", str(report), "--output", str(folder / "ordered-playback-audit.json"), "--speed", str(args.speed)]
        + (["--multi"] if args.multi else []))
    for name in ("check_passive_speed.py", "check_native_health19.py"):
        source = OLD / name
        (archive / name).write_bytes(source.read_bytes())
        run(source.stem, [sys.executable, str(source), str(folder)])

    source = OLD / "check_warning19.py"
    original = source.read_text(encoding="utf-8")
    report_data = json.loads(report.read_text(encoding="utf-8"))
    model_path = HERE.parents[2] / "client/Assets/Data/Jsons/Excels/FightModelConfig.bytes"
    models = json.loads(model_path.read_text(encoding="utf-8-sig"))["data"]
    births = sum(any(person["isBoss"] if person.get("isBoss") is not None else models[str(person["modelId"])]["IsBoss"]
                     for person in encounter["enemies"])
                 for lane in report_data["formation"] for encounter in lane["encounters"])
    assert births > 0
    before = "if len(births) != 3 or"
    after = "if len(births) != " + str(births) + " or"
    assert original.count(before) == 1
    (archive / source.name).write_text(original, encoding="utf-8")
    wrapper = archive / "warning-birth-requirement-adapter.py"
    wrapper.write_text("__file__ = " + repr(str(source)) + "\n" + original.replace(before, after), encoding="utf-8")
    (archive / "warning-birth-requirement.json").write_text(json.dumps({"expectedBossBirths": births,
        "source": str(source), "sourceSha256": hashlib.sha256(source.read_bytes()).hexdigest(),
        "frozenModelConfigSha256": hashlib.sha256(model_path.read_bytes()).hexdigest(),
        "before": before, "after": after,
        "reason": "A weak lane can die before its Boss encounter. Require one actual zero-time birth for every Boss encounter present in the supplied report; native pose, scale and speed comparisons remain unchanged."}, indent=2), encoding="utf-8")
    run("check_warning19", [sys.executable, str(wrapper), str(folder)])

    # This old comparator writes its result beside itself. Keep its source/data lookup
    # untouched and alter only the output destination to avoid overwriting old evidence.
    source = OLD / "analyze_room_flow.py"
    original = source.read_text(encoding="utf-8")
    before = 'target = HERE / (folder.name + "-independent-source-room-flow.json")'
    after = 'target = folder / "independent-source-room-flow.json"'
    assert original.count(before) == 1
    adapted = original.replace(before, after)
    (archive / source.name).write_text(original, encoding="utf-8")
    wrapper = archive / "source-room-output-adapter.py"
    wrapper.write_text("from pathlib import Path\n" + "__file__ = " + repr(str(source)) + "\n" + adapted, encoding="utf-8")
    (archive / "adaptation.json").write_text(json.dumps({"original": str(source),
        "originalSha256": hashlib.sha256(source.read_bytes()).hexdigest(), "before": before, "after": after,
        "reason": "Only route current results into the current case; no comparator rule change."}, indent=2), encoding="utf-8")
    run("source-room", [sys.executable, str(wrapper), str(folder), "independent-room-flow-frames.json", str(report)])
    verdicts = {}
    for name, key in (("ordered-playback-audit.json", "passed"), ("independent-per-frame-speed.json", "passed"),
                      ("independent-native-health-comparison.json", "passed"),
                      ("independent-warning-comparison.json", "passedWithinScope"),
                      ("independent-source-room-flow.json", "passed")):
        verdicts[name] = json.loads((folder / name).read_text(encoding="utf-8"))[key]
    result = {"passed": all(verdicts.values()), "verdicts": verdicts, "wholeAcceptanceComplete": False}
    (folder / "offline-result.json").write_text(json.dumps(result, indent=2), encoding="utf-8")
    print(json.dumps(result))


if __name__ == "__main__":
    main()
