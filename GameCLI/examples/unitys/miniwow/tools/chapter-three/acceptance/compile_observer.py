"""Compile existing independent observers against an explicitly frozen candidate; never operates Unity."""
import argparse
import hashlib
import json
from pathlib import Path
import subprocess
import sys

ROOT = Path(__file__).resolve().parents[3]
sys.path.insert(0, str(ROOT / "tools/multi-party-battle/acceptance"))
from s2_runner import check_manifest

parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument("--manifest", type=Path, required=True)
parser.add_argument("--output", type=Path, required=True)
args = parser.parse_args()
before = check_manifest(args.manifest)
args.output.mkdir(parents=True, exist_ok=False)
prior = json.loads((ROOT / "client/Library/GameCLI/MultiPartyBattle/acceptance/observer-party-15/compile.json")
    .read_text(encoding="utf-8"))
command = [value for value in prior["command"] if not value.startswith("/out:") and not value.lower().endswith(".cs")]
sources = [ROOT / "tools/multi-party-battle/acceptance" / name for name in
    ["PartyReviewObserver.cs", "EquipmentReviewObserver.cs", "TaskDialogueReviewObserver.cs", "TaskRewardFlowReviewObserver.cs"]]
sources.append(Path(__file__).with_name("ChapterReviewObserver.cs"))
target = args.output.resolve() / "ChapterIndependentReview.dll"
command += ["/out:" + str(target), *[str(path.resolve()) for path in sources]]
process = subprocess.run(command, cwd=ROOT, capture_output=True, encoding="utf-8", errors="replace")
record = {"command": command, "exit": process.returncode, "stdout": process.stdout, "stderr": process.stderr,
    "sources": [{"path": str(path), "sha256": hashlib.sha256(path.read_bytes()).hexdigest()} for path in sources],
    "candidateBefore": before, "candidateAfter": check_manifest(args.manifest), "unityOperated": False}
if target.exists():
    record["observerSha256"] = hashlib.sha256(target.read_bytes()).hexdigest()
(args.output / "compile.json").write_text(json.dumps(record, ensure_ascii=False, indent=2), encoding="utf-8")
print(json.dumps({"exit": process.returncode, "stdout": process.stdout, "stderr": process.stderr,
    "observer": str(target), "sha256": record.get("observerSha256")}))
raise SystemExit(process.returncode)
