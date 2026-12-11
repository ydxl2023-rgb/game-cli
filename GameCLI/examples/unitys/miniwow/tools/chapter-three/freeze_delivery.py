"""Freeze the explicitly targeted standalone product using the existing delivery manifest contract."""
import argparse
import datetime
import hashlib
import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument("output", type=Path)
args = parser.parse_args()
identity = json.loads((ROOT / "client/ProjectSettings/GameCLIProject.json").read_text(encoding="utf-8-sig"))
assert identity["projectId"] == "p-fac9bb57-0a72-4db3-9f48-7d42e95f37a3"
assert identity["unityProjectId"] == "83c29c9f-21c1-4597-9691-6707ca146fa7"
files = set()
for relative in ("client/Assets", "client/LocalPackages", "client/Packages", "client/ProjectSettings"):
    for path in (ROOT / relative).rglob("*"):
        if path.is_file() and not any(part in {".git", ".svn", "node_modules", "bin", "obj", "__pycache__"}
            for part in path.relative_to(ROOT / relative).parts):
            files.add(path)
files.update((ROOT / "config").glob("*.xlsx"))
for source_folder in ("presentation-source", "condition-source"):
    files.update(path for path in (ROOT / "tools/chapter-three" / source_folder).rglob("*")
        if path.is_file() and path.suffix in {".py", ".json"})
for relative in ("tools/chapter-three", "tools/task-config", "tools/ui-adaptation"):
    files.update(path for path in (ROOT / relative).iterdir()
        if path.is_file() and path.suffix in {".py", ".ps1", ".mjs", ".json"})
for name in ("tbguildlevel", "tbtask", "tbchaptertask", "tbitem", "tbbattle"):
    files.add(ROOT / "research/config-study/tables" / (name + ".json"))
rows = [{"path": path.relative_to(ROOT).as_posix(), "bytes": path.stat().st_size,
    "sha256": hashlib.sha256(path.read_bytes()).hexdigest()} for path in sorted(files)]
manifest = {"schemaVersion": 1, "frozenUtc": datetime.datetime.now(datetime.timezone.utc).isoformat(),
    "identity": identity, "target": str(ROOT / "client"),
    "scope": "MW-058 village level2/3 capability; MW-027 natural60321 through60432, no chapter4 business.",
    "exclusions": ["Library/Temp/Logs/UserSettings, raw evidence and mutable acceptance reports",
        "Package build caches; standalone explicit Unity target does not depend on Studio service availability"],
    "files": rows}
raw = (json.dumps(manifest, ensure_ascii=False, indent=2) + "\n").encode("utf-8")
args.output.parent.mkdir(parents=True, exist_ok=True)
with args.output.open("xb") as output:
    output.write(raw)
print(json.dumps({"manifest": str(args.output.resolve()), "files": len(rows),
    "sha256": hashlib.sha256(raw).hexdigest()}))
