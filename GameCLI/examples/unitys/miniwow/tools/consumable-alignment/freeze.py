"""Freeze the existing product inputs plus the shared recipe-alignment authoring inputs."""
import argparse
import hashlib
import json
from pathlib import Path
import subprocess
import sys


ROOT = Path(__file__).resolve().parents[2]
parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument("output", type=Path)
args = parser.parse_args()
output = args.output.resolve()
assert output.is_relative_to((ROOT / "client/Library").resolve()) and not output.exists()
output.parent.mkdir(parents=True, exist_ok=True)
base = output.with_name("base-product-manifest.json")
assert not base.exists()
subprocess.run([sys.executable, str(ROOT / "tools/equipment-purchase/freeze.py"), str(base)],
    capture_output=True, text=True, encoding="utf-8", check=True)
record = json.loads(base.read_text(encoding="utf-8"))
files = {row["path"]: row for row in record["files"]}
inputs = ["tools/consumable-alignment/freeze.py", "tools/consumable-alignment/install.ps1",
    "tools/consumable-alignment/ORIGINAL-LIST-RULES.json"]
for relative in inputs:
    path = ROOT / relative
    files[relative] = {"path": relative, "bytes": path.stat().st_size,
        "sha256": hashlib.sha256(path.read_bytes()).hexdigest()}
policies = [ROOT / "AGENTS.md", ROOT / "skills/miniwow-project/SKILL.md",
    ROOT.parents[2] / "AGENTS.md", ROOT.parents[2] / "skills/oathx/development-rules/SKILL.md"]
for system in ["inn", "hospital"]:
    for role in ["development", "acceptance"]:
        policies.append(ROOT.parents[2] / f"skills/oathx/system/{system}/{role}/SKILL.md")
record.update(scope="Shared inn/hospital recipe-list alignment only; no economic or saved-data change.",
    independentAcceptanceClaimed=False, explicitAlignmentInputs=inputs,
    baseProductFreeze={"path": base.relative_to(ROOT).as_posix(),
        "sha256": hashlib.sha256(base.read_bytes()).hexdigest()},
    files=[files[key] for key in sorted(files)],
    policyDependencies=[{"path": str(path.resolve()), "bytes": path.stat().st_size,
        "sha256": hashlib.sha256(path.read_bytes()).hexdigest()} for path in policies])
raw = (json.dumps(record, ensure_ascii=False, indent=2) + "\n").encode("utf-8")
with output.open("xb") as stream:
    stream.write(raw)
print(json.dumps({"manifest": str(output), "files": len(files), "policies": len(policies),
    "sha256": hashlib.sha256(raw).hexdigest(), "unityOperated": False, "playerStorageOperated": False}))
