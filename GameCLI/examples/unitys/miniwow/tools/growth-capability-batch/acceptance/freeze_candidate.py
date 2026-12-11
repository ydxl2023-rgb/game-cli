"""Reuse the existing formal-product freezer, adding only growth scope and explicit authoring inputs.

M runs this after its final native authoring/compile/Console checks. It never operates
Unity or player storage and never overwrites an existing manifest.
"""
import argparse
import hashlib
import json
from pathlib import Path
import subprocess
import sys

ROOT = Path(__file__).resolve().parents[3]
parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument("output", type=Path)
parser.add_argument("--include", action="append", default=[])
parser.add_argument("--release-inputs", action="append", default=[])
args = parser.parse_args()
output = args.output.resolve()
assert output.is_relative_to((ROOT / "client/Library").resolve())
assert not output.exists(), "Choose a new candidate, preserving all previous freeze evidence."
base_path = output.with_name("base-product-input-manifest.json")
assert not base_path.exists()
tool = ROOT / "tools/equipment-purchase/freeze.py"
process = subprocess.run([sys.executable, str(tool), str(base_path)], cwd=ROOT, capture_output=True,
    text=True, encoding="utf-8", check=True)
record = json.loads(base_path.read_text(encoding="utf-8"))
files = {row["path"]: row for row in record["files"]}
extra = set(args.include)
for source in args.release_inputs:
    path = (ROOT / source).resolve(strict=True)
    assert path.is_relative_to(ROOT)
    extra.add(path.relative_to(ROOT).as_posix())
    release = json.loads(path.read_text(encoding="utf-8-sig"))
    extra.update(row["path"] for row in release["nativeInputs"])
for relative in sorted(extra):
    path = (ROOT / relative).resolve(strict=True)
    assert path.is_relative_to(ROOT) and not path.is_relative_to(ROOT / "client/Library")
    key = path.relative_to(ROOT).as_posix()
    files[key] = {"path": key, "bytes": path.stat().st_size,
        "sha256": hashlib.sha256(path.read_bytes()).hexdigest()}
record["scope"] = "MW-032 manual area exploration level and required continuous loop; MW-033 generic zero-time building upgrades, original green weapons/trades and green201002."
record["baseProductFreeze"] = {"path": base_path.relative_to(ROOT).as_posix(),
    "sha256": hashlib.sha256(base_path.read_bytes()).hexdigest(),
    "tool": tool.relative_to(ROOT).as_posix(), "toolSha256": hashlib.sha256(tool.read_bytes()).hexdigest(),
    "stdout": process.stdout}
record["files"] = [files[key] for key in sorted(files)]
record["explicitAuthoringInputs"] = sorted(extra)
raw = (json.dumps(record, ensure_ascii=False, indent=2) + "\n").encode("utf-8")
with output.open("xb") as stream:
    stream.write(raw)
print(json.dumps({"manifest": str(output), "sha256": hashlib.sha256(raw).hexdigest(),
    "files": len(record["files"]), "unityOperated": False, "playerStorageOperated": False}))
