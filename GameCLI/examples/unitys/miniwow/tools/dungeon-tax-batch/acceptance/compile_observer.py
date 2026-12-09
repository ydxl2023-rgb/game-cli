"""Compile R's external observer against current installed assemblies without operating Unity."""
import argparse
import datetime
import hashlib
import json
from pathlib import Path
import subprocess

ROOT = Path(__file__).resolve().parents[3]
parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument("--prior", type=Path, required=True)
parser.add_argument("--output", type=Path, required=True)
parser.add_argument("--manifest", type=Path)
args = parser.parse_args()
if not args.output.resolve().is_relative_to((ROOT / "client/Library").resolve()):
    parser.error("External compilation output must stay in this client's ignored Library.")
args.output.mkdir(parents=True, exist_ok=False)
prior = json.loads(args.prior.read_text(encoding="utf-8-sig"))
command = [item for item in prior["command"] if not item.startswith("/out:") and not item.lower().endswith(".cs")]
core_reference = next(item for item in command if item.lower().endswith("unityengine.coremodule.dll"))
module_directory = Path(core_reference.split(":", 1)[1]).parent
for module_name in ["UnityEngine.VideoModule.dll", "UnityEngine.AudioModule.dll"]:
    if not any(item.lower().endswith(module_name.lower()) for item in command):
        command.append("/reference:" + str(module_directory / module_name))
sources = [Path(item).resolve() for item in prior["command"] if item.lower().endswith(".cs")]
for name in ["DungeonTaxReviewObserver.cs", "DungeonTaxBoundaryObserver.cs", "DungeonTaxResourceBoundary.cs"]:
    extra = Path(__file__).with_name(name).resolve()
    if extra not in sources:
        sources.append(extra)
target = args.output.resolve() / "DungeonIndependentReview.dll"
command.extend(["/out:" + str(target), *[str(source) for source in sources]])
before = hashlib.sha256(args.manifest.read_bytes()).hexdigest() if args.manifest else None
process = subprocess.run(command, cwd=ROOT, capture_output=True, encoding="utf-8", errors="replace")
after = hashlib.sha256(args.manifest.read_bytes()).hexdigest() if args.manifest else None
assert before == after
record = {"checkedUtc": datetime.datetime.now(datetime.timezone.utc).isoformat(), "command": command,
    "exit": process.returncode, "stdout": process.stdout, "stderr": process.stderr,
    "sources": [{"path": str(source), "sha256": hashlib.sha256(source.read_bytes()).hexdigest()} for source in sources],
    "manifestSha256": before, "previewOnly": args.manifest is None,
    "unityOperated": False, "productAcceptancePassed": False}
if target.exists():
    record["observerSha256"] = hashlib.sha256(target.read_bytes()).hexdigest()
(args.output / "compile.json").write_text(json.dumps(record, ensure_ascii=False, indent=2), encoding="utf-8")
print(json.dumps({key: record[key] for key in ["exit", "stdout", "stderr", "previewOnly", "unityOperated"]}))
raise SystemExit(process.returncode)
