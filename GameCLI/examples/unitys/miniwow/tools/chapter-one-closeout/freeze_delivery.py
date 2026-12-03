"""Freeze the current product and explicit authoring inputs for an independent review."""
import argparse
import datetime
import hashlib
import json
from pathlib import Path
import urllib.request

ROOT = Path(__file__).resolve().parents[2]
parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument("output", type=Path)
args = parser.parse_args()
identity = json.loads((ROOT / "client/ProjectSettings/GameCLIProject.json").read_text(encoding="utf-8-sig"))
url = "http://localhost:18091/api/studio/projects/" + identity["projectId"] + "/unity-binding"
with urllib.request.urlopen(url, timeout=20) as response:
    binding = json.load(response)
assert binding["status"] == "verified"
assert Path(binding["path"]).resolve() == (ROOT / "client").resolve()
assert binding["projectId"] == identity["projectId"] and binding["unityProjectId"] == identity["unityProjectId"]

files = set()
for relative in ("client/Assets", "client/LocalPackages", "client/Packages", "client/ProjectSettings"):
    for path in (ROOT / relative).rglob("*"):
        if path.is_file() and not any(part in {".git", ".svn", "node_modules", "bin", "obj", "__pycache__"}
                                      for part in path.relative_to(ROOT / relative).parts):
            files.add(path)
files.update((ROOT / "config").glob("*.xlsx"))
for folder in ("tools/chapter-one-closeout", "tools/hospital-ui", "tools/task-config"):
    files.update(path for path in (ROOT / folder).iterdir() if path.is_file() and path.suffix in {".py", ".ps1", ".mjs"})
for relative in (
        "tools/hospital-ui/UIHomeHospitalEntry.json", "tools/hospital-ui/UIHomeHospitalEntry.materials.json",
        "tools/hospital-ui/UIHomeHospital.json", "tools/hospital-ui/UIHomeHospital.materials.json",
        "tools/hospital-ui/npc-entrances.json", "tools/ui-polish/slice-borders.json",
        "tools/hospital-ui/configuration-source.json", "research/config-study/tables/tbitem.json",
        "tools/ui-adaptation/layout-rules.json",
        "tools/first-battle/fidelity/goal-progress19/original-world-markers.json",
        "extracted-resources/_unmapped/assets_data_scenes_building_sdc_6c9ebbdb5a4bd3e3c8f4d0cec71c420f/BoxCollider/2180__d3122182dd0c.json",
        "extracted-resources/assets/data/effects/prefabs/_subassets/ParticleSystem/8209274776750613049__dc4fcf016c25.json",
        "extracted-resources/fairygui/Building/images/hub_bg_4.png",
        "extracted-resources/fairygui/Building/images/hub_bg_26.png",
        "extracted-resources/fairygui/Building/images/hub_icon_14.png"):
    files.add(ROOT / relative)
rows = []
for path in sorted(files):
    data = path.read_bytes()
    rows.append({"path": path.relative_to(ROOT).as_posix(), "bytes": len(data),
                 "sha256": hashlib.sha256(data).hexdigest()})
manifest = {"schemaVersion": 1, "frozenUtc": datetime.datetime.now(datetime.timezone.utc).isoformat(),
            "identity": identity, "binding": binding,
            "scope": "Current first-stage v2/report4, passive markers, opening video, first-chapter feature gates and chapter1-to2 boundary.",
            "exclusions": ["Library, Temp, Logs, UserSettings, local backups and mutable test reports",
                           "Package build caches (.git/.svn/node_modules/bin/obj/__pycache__)",
                           "Second-chapter gameplay and original-server/full-video identity claims"],
            "files": rows}
raw = (json.dumps(manifest, indent=2, ensure_ascii=False) + "\n").encode("utf-8")
args.output.parent.mkdir(parents=True, exist_ok=True)
with args.output.open("xb") as output:
    output.write(raw)
print(json.dumps({"manifest": str(args.output.resolve()), "files": len(rows), "bytes": sum(row["bytes"] for row in rows),
                  "sha256": hashlib.sha256(raw).hexdigest()}))
