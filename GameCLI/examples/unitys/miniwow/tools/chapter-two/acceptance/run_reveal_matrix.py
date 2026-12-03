"""Serial independent regression jobs for a specified frozen candidate."""
from pathlib import Path
import argparse
import json
import subprocess
import sys
import time


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--manifest", required=True)
    parser.add_argument("--manifest-sha", required=True)
    parser.add_argument("--observer", required=True)
    parser.add_argument("--output", type=Path, required=True)
    parser.add_argument("--group", choices=("reveal", "viewports"), required=True)
    parser.add_argument("--start-at")
    args = parser.parse_args()
    root = Path(__file__).resolve().parents[3]
    here = Path(__file__).resolve().parent
    args.output.mkdir(parents=True, exist_ok=False)
    common = ["--manifest", args.manifest, "--manifest-sha", args.manifest_sha, "--observer", args.observer,
              "--protection", "client/Library/GameCLI/ChapterTwo/active-protection.json", "--execute"]
    fixtures = "tools/chapter-two/acceptance/legacy-02/"
    if args.group == "reveal":
        jobs = [(case, "run_calling_independent.py", ["--case", case, "--fixture", fixtures+"first-call-unpaid-preferences.json"])
                for case in ("skip", "interrupt", "full-stop")]
        jobs += [("lifecycle", "run_supplemental.py", ["--case", "lifecycle", "--fixture", fixtures+"first-call-unpaid-preferences.json"])]
        jobs += [(case, "run_boundaries.py", ["--case", case, "--fixture", fixtures+"first-call-unpaid-preferences.json"])
                 for case in ("call-insufficient", "call-owned", "call-fragments")]
    else:
        jobs = []
        for height in (1920,2160,2340,2400):
            for safe in (False,True):
                label = str(height)+("-safe" if safe else "-full")
                jobs.append((label,"run_viewports.py",["--height",str(height),"--fixture-root",fixtures]+(["--safe"] if safe else [])))
    if args.start_at:
        jobs = jobs[next(index for index, job in enumerate(jobs) if job[0] == args.start_at):]
    results = []
    for label, runner, extra in jobs:
        command = [sys.executable,"-X","utf8",str(here/runner),*common,"--output",str(args.output/label),*extra]
        print(json.dumps({"starting":label,"at":time.time()}),flush=True)
        with (args.output/(label+".stdout.log")).open("w",encoding="utf-8") as stream:
            result = subprocess.run(command,cwd=root,stdout=stream,stderr=subprocess.STDOUT,text=True)
        results.append({"label":label,"command":command,"exit":result.returncode})
        (args.output/"matrix-results.json").write_text(json.dumps(results,indent=2)+"\n",encoding="utf-8")
        print(json.dumps({"completed":label,"exit":result.returncode}),flush=True)
        if result.returncode:
            raise SystemExit(result.returncode)


if __name__ == "__main__":
    main()
