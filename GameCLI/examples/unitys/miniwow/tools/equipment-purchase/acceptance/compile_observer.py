"""Compile only the external read/pointer observer; never operates Unity or writes Assets."""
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
assert args.output.resolve().is_relative_to((ROOT / "client/Library").resolve())
args.output.mkdir(parents=True, exist_ok=False)
prior = json.loads(args.prior.read_text(encoding="utf-8-sig"))
command = [value for value in prior["command"] if not value.startswith("/out:") and not value.lower().endswith(".cs")]
source = Path(__file__).with_name("EquipmentPurchaseReviewObserver.cs").resolve()
target = args.output.resolve() / "EquipmentPurchaseIndependentReview.dll"
extra_sources = [Path(__file__).with_name(name).resolve() for name in
    ("EquipmentPurchaseBoundaryFixture.cs", "EquipmentPurchaseHospitalFixture.cs", "EquipmentPurchaseDisplayFixture.cs",
        "EquipmentPurchaseOrderBoundary.cs")]
source_archive = args.output / "source-at-compile"
source_archive.mkdir()
for path in [source, *extra_sources]:
    (source_archive / path.name).write_bytes(path.read_bytes())
command.extend(["/out:" + str(target), str(source), *[str(path) for path in extra_sources]])
process = subprocess.run(command, cwd=ROOT, capture_output=True, encoding="utf-8", errors="replace")
result = {"utc": datetime.datetime.now(datetime.timezone.utc).isoformat(), "command": command,
    "exit": process.returncode, "stdout": process.stdout, "stderr": process.stderr,
    "source": str(source), "sourceSha256": hashlib.sha256(source.read_bytes()).hexdigest(),
    "extraSources": [{"path": str(path), "sha256": hashlib.sha256(path.read_bytes()).hexdigest()} for path in extra_sources],
    "manifestSha256": hashlib.sha256(args.manifest.read_bytes()).hexdigest() if args.manifest else None,
    "previewOnly": args.manifest is None, "unityOperated": False, "productAcceptancePassed": False}
if target.exists():
    result["observerSha256"] = hashlib.sha256(target.read_bytes()).hexdigest()
(args.output / "compile.json").write_text(json.dumps(result, ensure_ascii=False, indent=2), encoding="utf-8")
print(json.dumps({name: result[name] for name in ["exit", "stdout", "stderr", "previewOnly", "unityOperated"]}))
raise SystemExit(process.returncode)
