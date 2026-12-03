"""Run the remaining independent cases serially; stop on any failed command for review."""
from pathlib import Path
import argparse
import datetime
import json
import subprocess
import sys

HERE = Path(__file__).resolve().parent


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    for name in ("manifest", "protection", "output", "battle-observer", "opening-observer"):
        parser.add_argument("--" + name, type=Path, required=True)
    parser.add_argument("--manifest-sha", required=True)
    parser.add_argument("--execute", action="store_true")
    parser.add_argument("--only", nargs="*", help="Explicit case labels to run from this plan.")
    args = parser.parse_args()
    if not args.execute:
        raise SystemExit("Execute only after current frozen independent handoff and completed fresh run.")
    args.output.mkdir(parents=True, exist_ok=False)
    common = ["--manifest", str(args.manifest.resolve()), "--manifest-sha", args.manifest_sha,
              "--protection", str(args.protection.resolve()), "--execute"]
    battle = ["--observer", str(args.battle_observer.resolve())]
    opening = ["--observer", str(args.opening_observer.resolve())]
    plan = [("features", "run_features.py", battle), ("opening", "run_opening.py", opening),
            ("strong-weak", "run_battle.py", [])]
    plan += [(case, "run_extended_battle.py", battle + ["--case", case]) for case in
             ("contracts", "swapped1", "multi1", "multi2", "historical", "historical2", "historicalweak1", "historicalweak2", "boundaries", "health", "loading", "model", "legacy", "aba", "current1", "current2")]
    plan += [("viewport-" + str(height) + ("-safe" if safe else "-full"), "run_viewports.py",
              battle + ["--height", str(height)] + (["--safe"] if safe else []))
             for height in (1920, 2160, 2340, 2400) for safe in (False, True)]
    plan += [("marker-authoring", "run_marker_authoring.py", [])]
    if args.only:
        assert set(args.only) <= {label for label, _, _ in plan}
        plan = [row for row in plan if row[0] in args.only]
    records = []
    for label, source, additional in plan:
        command = [sys.executable, str(HERE / source), *common, "--output", str((args.output / label).resolve()), *additional]
        record = {"case": label, "command": command, "started": datetime.datetime.now(datetime.timezone.utc).isoformat(), "status": "running"}
        records.append(record)
        (args.output / "execution.json").write_text(json.dumps(records, indent=2) + "\n", encoding="utf-8")
        print(json.dumps({"case": label, "status": "running"}), flush=True)
        with (args.output / (label + ".stdout.txt")).open("w", encoding="utf-8") as stdout, (args.output / (label + ".stderr.txt")).open("w", encoding="utf-8") as stderr:
            result = subprocess.run(command, stdout=stdout, stderr=stderr, timeout=900)
        record.update({"exit": result.returncode, "status": "command-completed" if result.returncode == 0 else "failed",
                       "ended": datetime.datetime.now(datetime.timezone.utc).isoformat()})
        (args.output / "execution.json").write_text(json.dumps(records, indent=2) + "\n", encoding="utf-8")
        print(json.dumps({"case": label, "exit": result.returncode}), flush=True)
        if result.returncode:
            raise SystemExit(result.returncode)
    (args.output / "commands-completed.json").write_text(json.dumps({"completed": len(records), "wholeAcceptanceComplete": False,
        "note": "Review per-case incomplete statuses, actual raw evidence and independent offline frame audits before sign-off."}, indent=2) + "\n", encoding="utf-8")


if __name__ == "__main__":
    main()
