"""Seal current candidate and compile evidence-only assemblies outside Assets."""
from pathlib import Path
import hashlib
import json
import subprocess
import zipfile

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[4]
manifest = ROOT / "tools/first-battle/fidelity/exact/CANDIDATE-native-final19.json"
expected = "21a86c46ee8bac0946c2845c84342f8364b1ffdb19104f2710f8fdeb02daa386"
assert hashlib.sha256(manifest.read_bytes()).hexdigest() == expected
candidate = json.loads(manifest.read_text(encoding="utf8"))
assert len(candidate["files"]) == 3048
changed = [row["path"] for row in candidate["files"] if not (ROOT / row["path"]).is_file()
           or hashlib.sha256((ROOT / row["path"]).read_bytes()).hexdigest() != row["sha256"]]
(HERE / "candidate-before.json").write_text(json.dumps({"files": 3048, "sha256": expected, "changed": changed}, indent=2), encoding="utf8")
assert not changed, changed
old = json.loads((manifest.parent / "CANDIDATE-native-final18.json").read_text(encoding="utf8"))
old = {row["path"]: row["sha256"] for row in old["files"]}
delta = [row["path"] for row in candidate["files"] if old.get(row["path"]) != row["sha256"]]
(HERE / "candidate-delta.json").write_text(json.dumps(delta, indent=2), encoding="utf8")
with zipfile.ZipFile(HERE / "frozen-reviewed-sources.zip", "w", zipfile.ZIP_DEFLATED) as archive:
    archive.write(manifest, manifest.relative_to(ROOT).as_posix())
    for path in delta:
        archive.write(ROOT / path, path)

record = json.loads((HERE.parent / "independent-final16-entrance/compile-observer.json").read_text(encoding="utf8"))
base = [item for item in record["command"] if not item.startswith("/out:") and not item.lower().endswith(".cs")]
base.append("/reference:" + str(ROOT / "client/Assets/Plugins/DOTween/DOTween.dll"))
names = ["IndependentRoomFlow19", "IndependentHitAudit19", "IndependentEntranceAudit19", "IndependentSpeedAudit19",
         "IndependentLoadingAudit19", "IndependentEffectOwner19", "IndependentBossHud19", "IndependentLegacyLoad19", "IndependentLegacy19"]
for name in names:
    command = base + ["/out:" + str(HERE / (name + ".dll")), str(HERE / (name + ".cs"))]
    if name == "IndependentLegacy19":
        command.append("/reference:" + str(HERE / "IndependentRoomFlow19.dll"))
    result = subprocess.run(command, cwd=ROOT, capture_output=True, encoding="utf8", errors="replace")
    (HERE / ("compile-" + name + ".json")).write_text(json.dumps({"command": command, "exit": result.returncode,
        "stdout": result.stdout, "stderr": result.stderr}, indent=2), encoding="utf8")
    print(json.dumps({"observer": name, "exit": result.returncode, "stdout": result.stdout, "stderr": result.stderr}))
    assert result.returncode == 0, result.stdout + result.stderr
print(json.dumps({"frozen": 3048, "changed": changed, "delta": len(delta), "observers": len(names)}))
