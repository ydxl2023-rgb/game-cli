"""Compile only R's external observer after M finishes the frozen Unity assembly; never operates Unity."""
import argparse
import datetime
import hashlib
import json
from pathlib import Path
import subprocess

ROOT = Path(__file__).resolve().parents[3]
HERE = Path(__file__).resolve().parent
parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument("--prior", type=Path, required=True)
parser.add_argument("--output", type=Path, required=True)
parser.add_argument("--manifest", type=Path)
args = parser.parse_args()
assert args.output.resolve().is_relative_to((ROOT / "client/Library").resolve())
args.output.mkdir(parents=True, exist_ok=False)
prior = json.loads(args.prior.read_text(encoding="utf-8-sig"))
command = [value for value in prior["command"] if not value.startswith("/out:") and not value.lower().endswith(".cs")]
source = HERE / "StarterRecruitReviewObserver.cs"
archive = args.output / "source-at-compile"
archive.mkdir()
(archive / source.name).write_bytes(source.read_bytes())
target = args.output.resolve() / "StarterRecruitIndependentReview.dll"
command.extend(["/out:" + str(target), str(source.resolve())])
process = subprocess.run(command, cwd=ROOT, capture_output=True, encoding="utf-8", errors="replace")
result = {"utc": datetime.datetime.now(datetime.timezone.utc).isoformat(), "command": command,
    "exit": process.returncode, "stdout": process.stdout, "stderr": process.stderr,
    "source": str(source), "sourceSha256": hashlib.sha256(source.read_bytes()).hexdigest(),
    "manifestSha256": hashlib.sha256(args.manifest.read_bytes()).hexdigest() if args.manifest else None,
    "preparationOnly": args.manifest is None,
    "referencedProductAssemblySha256": hashlib.sha256((ROOT / "client/Library/ScriptAssemblies/Assembly-CSharp.dll").read_bytes()).hexdigest(),
    "unityOperated": False, "productAcceptancePassed": False}
if target.exists():
    result["observerSha256"] = hashlib.sha256(target.read_bytes()).hexdigest()
(args.output / "compile.json").write_text(json.dumps(result, ensure_ascii=False, indent=2), encoding="utf-8")
print(json.dumps({key: result[key] for key in ("exit", "stdout", "stderr", "unityOperated")}))
raise SystemExit(process.returncode)
