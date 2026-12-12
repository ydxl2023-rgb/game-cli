"""Apply the reviewed battle proposal through the existing source-schema and UnityCLI mechanism.

Only integration owner A may run --apply against the unique primary project. Default mode is read-only.
"""
import argparse
import datetime
import importlib.util
import json
from pathlib import Path
import subprocess

HERE = Path(__file__).resolve().parent
SOURCE = Path("D:/sv_client/game-cli/GameCLI/examples/unitys/miniwow")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--apply", action="store_true")
    parser.add_argument("--plan", type=Path, default=HERE / "battle-source-plan.json")
    parser.add_argument("--only", help="Comma-separated source-sheet names for an early integration slice.")
    parser.add_argument("--output", type=Path)
    args = parser.parse_args()
    plan = json.loads(args.plan.read_text(encoding="utf-8"))
    if args.only:
        selected = set(args.only.split(","))
        plan["sheets"] = [entry for entry in plan["sheets"] if entry["sheet"] in selected]
        if selected != {entry["sheet"] for entry in plan["sheets"]}:
            raise ValueError("Unknown sheet in --only.")
    if args.apply:
        cli = SOURCE / "client/Library/UnityCLI/UnityCLI.exe"
        process = subprocess.run([str(cli), "--project", str(SOURCE / "client"), "--format", "json", "run", "status"],
                                 capture_output=True, encoding="utf-8", timeout=90, check=True)
        status = json.loads(process.stdout)
        assert status.get("ok") and not status["data"]["isPlaying"], "Source export requires A to hold the stopped Editor."
        library = SOURCE / "tools/explore-system/configuration/prepare_regions.py"
        spec = importlib.util.spec_from_file_location("existing_source_plan", library)
        authoring = importlib.util.module_from_spec(spec)
        spec.loader.exec_module(authoring)
        authoring.ROOT = SOURCE
        output = args.output or SOURCE / "client/Library/GameCLI/BattleSystem/configuration" / datetime.datetime.now().strftime("%Y%m%d-%H%M%S")
        output.mkdir(parents=True, exist_ok=True)
        (output / "battle-source-plan-applied.json").write_text(json.dumps(plan, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
        authoring.apply_plan(plan, output)
    print(json.dumps({"applied": args.apply, "plan": str(args.plan),
                      "counts": {entry["sheet"]: len(entry["rows"]) for entry in plan["sheets"]}}, ensure_ascii=False))


if __name__ == "__main__":
    main()
