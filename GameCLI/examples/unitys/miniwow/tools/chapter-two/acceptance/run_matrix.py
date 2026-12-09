"""Serial independent reviewer orchestration; stop on any failure and preserve every raw child output."""
from pathlib import Path
import argparse
import json
import subprocess
import sys
import time


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--fixtures", type=Path, required=True)
    parser.add_argument("--group", choices=("boundaries", "supplemental", "viewports"), required=True)
    parser.add_argument("--output", type=Path, required=True)
    parser.add_argument("--start-at")
    args = parser.parse_args()
    root = Path(__file__).resolve().parents[3]
    here = Path(__file__).resolve().parent
    args.output.mkdir(parents=True, exist_ok=False)
    common = ["--manifest", "tools/chapter-two/candidate-review-01.json", "--manifest-sha",
              "573d8a56c9cda9befa433f4dc7d1c49f4ca88e856816e29820eb306ba94097bd", "--protection",
              "client/Library/GameCLI/ChapterTwo/active-protection.json", "--observer",
              "client/Library/GameCLI/ChapterTwo/acceptance/compiled-10/ChapterTwoObserver.dll", "--execute"]
    jobs = []
    if args.group == "boundaries":
        for case in ("call-insufficient", "call-fragments", "call-owned", "income-empty", "legacy-fields", "stage-invalid"):
            source = "first-call-unpaid" if case.startswith("call-") else (
                "old-road-before-gather" if case == "stage-invalid" else "second-initial-natural")
            jobs.append((case, "run_boundaries.py", ["--case", case, "--fixture",
                         str(args.fixtures / (source + "-preferences.json"))]))
    elif args.group == "supplemental":
        for case in ("income-wrong", "income-cancel", "income-service", "call-duplicate",
                     "stage-cancel", "stage-load-fail", "stage-model-fail", "dialogue-cancel",
                     "stage-wrong-stage", "income-other-building"):
            source = "second-initial-natural" if case.startswith("income-") or case == "dialogue-cancel" else (
                "first-call-unpaid" if case.startswith("call-") else "old-road-before-gather")
            jobs.append((case, "run_supplemental.py", ["--case", case, "--fixture",
                         str(args.fixtures / (source + "-preferences.json"))]))
    else:
        for height in (1920, 2160, 2340, 2400):
            for safe in (False, True):
                label = str(height) + ("-safe" if safe else "-full")
                extra = ["--height", str(height), "--fixture-root", str(args.fixtures)] + (["--safe"] if safe else [])
                jobs.append((label, "run_viewports.py", extra))
    if args.start_at:
        index = next(index for index, job in enumerate(jobs) if job[0] == args.start_at)
        jobs = jobs[index:]
    results = []
    for label, runner, extra in jobs:
        command = [sys.executable, "-X", "utf8", str(here / runner), *common,
                   "--output", str(args.output / label), *extra]
        print(json.dumps({"starting": label, "at": time.time()}), flush=True)
        with (args.output / (label + ".stdout.log")).open("w", encoding="utf-8") as stream:
            result = subprocess.run(command, cwd=root, stdout=stream, stderr=subprocess.STDOUT, text=True)
        results.append({"label": label, "command": command, "exit": result.returncode})
        (args.output / "matrix-results.json").write_text(json.dumps(results, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
        print(json.dumps({"completed": label, "exit": result.returncode}), flush=True)
        if result.returncode:
            raise SystemExit(result.returncode)


if __name__ == "__main__":
    main()
