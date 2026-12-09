"""Compile external R observers; preview is not frozen-candidate acceptance and never operates Unity."""
import argparse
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
    parser.error("External compiled observers belong only inside this client's ignored Library.")
args.output.mkdir(parents=True, exist_ok=False)
prior = json.loads(args.prior.read_text(encoding="utf-8"))
command = [value for value in prior["command"] if not value.startswith("/out:") and not value.lower().endswith(".cs")]
core_reference = next(value for value in command if value.endswith("UnityEngine.CoreModule.dll"))
imgui_reference = str(Path(core_reference.removeprefix("/reference:")).with_name("UnityEngine.IMGUIModule.dll"))
if "/reference:" + imgui_reference not in command:
    command.append("/reference:" + imgui_reference)
sources = [Path(value) for value in prior["command"] if value.lower().endswith(".cs")]
for name in ["HeroActivationReviewObserver.cs", "StageListReviewObserver.cs", "WidgetInspectorReviewObserver.cs",
             "FixedBattleReviewObserver.cs", "HeroRewardLifecycleObserver.cs"]:
    path = Path(__file__).with_name(name).resolve()
    if path not in [existing.resolve() for existing in sources]:
        sources.append(path)
target = args.output.resolve() / "ChapterIndependentReview.dll"
command += ["/out:" + str(target), *[str(path.resolve()) for path in sources]]
manifest_before = hashlib.sha256(args.manifest.read_bytes()).hexdigest() if args.manifest else None
process = subprocess.run(command, cwd=ROOT, capture_output=True, encoding="utf-8", errors="replace")
manifest_after = hashlib.sha256(args.manifest.read_bytes()).hexdigest() if args.manifest else None
assert manifest_before == manifest_after
record = {"command": command, "exit": process.returncode, "stdout": process.stdout, "stderr": process.stderr,
    "sources": [{"path": str(path), "sha256": hashlib.sha256(path.read_bytes()).hexdigest()} for path in sources],
    "manifestSha256": manifest_before, "previewOnly": args.manifest is None,
    "frozenCandidateContentCheckedByThisCompiler": False, "unityOperated": False}
if target.exists():
    record["observerSha256"] = hashlib.sha256(target.read_bytes()).hexdigest()
(args.output / "compile.json").write_text(json.dumps(record, ensure_ascii=False, indent=2), encoding="utf-8")
print(json.dumps({key: record[key] for key in ["exit", "stdout", "stderr", "previewOnly", "unityOperated"]}))
raise SystemExit(process.returncode)
