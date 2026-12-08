"""Compile the existing independent observers plus the scoped read/pointer addition.

This never operates Unity or writes Assets. Run only after the candidate has compiled,
using its ScriptAssemblies and an output folder in the product's ignored Library.
"""
import argparse
import datetime
import hashlib
import json
from pathlib import Path
import subprocess

ROOT = Path(__file__).resolve().parents[3]
HERE = Path(__file__).resolve().parent


def check_manifest(path):
    raw = path.read_bytes()
    manifest = json.loads(raw)
    assert manifest["identity"] == json.loads((ROOT / "client/ProjectSettings/GameCLIProject.json")
        .read_text(encoding="utf-8-sig"))
    changed = []
    for row in manifest["files"]:
        target = ROOT / row["path"]
        actual = hashlib.sha256(target.read_bytes()).hexdigest() if target.is_file() else None
        if actual != row["sha256"]:
            changed.append(row["path"])
    return {"sha256": hashlib.sha256(raw).hexdigest(), "changed": changed, "files": len(manifest["files"])}


parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument("--base-prior", type=Path, required=True)
parser.add_argument("--purchase-prior", type=Path, required=True)
parser.add_argument("--output", type=Path, required=True)
parser.add_argument("--manifest", type=Path, required=True)
parser.add_argument("--extra-source", type=Path, action="append", default=[])
args = parser.parse_args()
assert args.output.resolve().is_relative_to((ROOT / "client/Library").resolve())
candidate_before = check_manifest(args.manifest)
assert not candidate_before["changed"], candidate_before
args.output.mkdir(parents=True, exist_ok=False)
base = json.loads(args.base_prior.read_text(encoding="utf-8-sig"))["command"]
purchase = json.loads(args.purchase_prior.read_text(encoding="utf-8-sig"))["command"]
sources = list(dict.fromkeys(value for value in base + purchase if value.lower().endswith(".cs")))
sources.extend(str((HERE / name).resolve()) for name in ["GrowthReviewObserver.cs", "GrowthBoundaryObserver.cs"])
sources.extend(str(path.resolve(strict=True)) for path in args.extra_source)
command = [value for value in base if not value.startswith("/out:") and not value.lower().endswith(".cs")]
target = args.output.resolve() / "GrowthIndependentReview.dll"
command.extend(["/out:" + str(target), *sources])
archive = args.output / "source-at-compile"
archive.mkdir()
for source in sources:
    (archive / Path(source).name).write_bytes(Path(source).read_bytes())
process = subprocess.run(command, cwd=ROOT, capture_output=True, encoding="utf-8", errors="replace")
candidate_after = check_manifest(args.manifest)
result = {"utc": datetime.datetime.now(datetime.timezone.utc).isoformat(),
    "command": command, "exit": process.returncode, "stdout": process.stdout, "stderr": process.stderr,
    "sources": [{"path": source, "sha256": hashlib.sha256(Path(source).read_bytes()).hexdigest()}
        for source in sources],
    "manifestSha256": candidate_before["sha256"],
    "candidateBefore": candidate_before, "candidateAfter": candidate_after,
    "references": [{"path": value.partition(":")[2],
        "sha256": hashlib.sha256(Path(value.partition(":")[2]).read_bytes()).hexdigest()}
        for value in command if value.startswith("/reference:")],
    "unityOperated": False, "productAcceptancePassed": False}
if target.exists():
    result["observerSha256"] = hashlib.sha256(target.read_bytes()).hexdigest()
(args.output / "compile.json").write_text(json.dumps(result, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
print(json.dumps({key: result[key] for key in ["exit", "stdout", "stderr", "unityOperated"]}))
assert not candidate_after["changed"] and candidate_after["sha256"] == candidate_before["sha256"], candidate_after
raise SystemExit(process.returncode)
