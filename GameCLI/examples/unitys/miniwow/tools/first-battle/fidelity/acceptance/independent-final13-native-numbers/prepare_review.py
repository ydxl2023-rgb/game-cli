"""Verify the frozen candidate and compile a tools-only independent observer."""
from pathlib import Path
import hashlib
import json
import subprocess
import zipfile

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[4]
manifest = ROOT / "tools/first-battle/fidelity/exact/CANDIDATE-native-final13.json"
expected = "69dacd75f38cdde720fad0c03c3fff0a8cc9ba02b8f87b29373a83c47a211b2a"
assert hashlib.sha256(manifest.read_bytes()).hexdigest() == expected
candidate = json.loads(manifest.read_text(encoding="utf8"))
assert len(candidate["files"]) == 1974
changed = [row["path"] for row in candidate["files"] if not (ROOT / row["path"]).is_file() or hashlib.sha256((ROOT / row["path"]).read_bytes()).hexdigest() != row["sha256"]]
(HERE / "candidate-before.json").write_text(json.dumps({"files": len(candidate["files"]), "sha256": expected, "changed": changed}, indent=2) + "\n", encoding="utf8")
assert not changed, changed
old = json.loads((manifest.parent / "CANDIDATE-native-final12.json").read_text(encoding="utf8"))
old = {row["path"]: row["sha256"] for row in old["files"]}
delta = [row["path"] for row in candidate["files"] if row["sha256"] != old.get(row["path"])]
(HERE / "candidate-delta.json").write_text(json.dumps(delta, indent=2) + "\n", encoding="utf8")
with zipfile.ZipFile(HERE / "frozen-reviewed-sources.zip", "w", zipfile.ZIP_DEFLATED) as archive:
    archive.write(manifest, manifest.relative_to(ROOT).as_posix())
    for path in delta:
        if path.startswith("client/") or path.startswith("tools/first-battle/fidelity/battle-text-source/"):
            archive.write(ROOT / path, path)
compile_record = json.loads((HERE.parent / "independent-final12-items-transition/compile-boundary.json").read_text(encoding="utf8"))
command = [part for part in compile_record["command"] if not part.startswith("/out:") and not part.lower().endswith(".cs")]
command += ["/reference:D:/Program Files/Unity 2022.3.61f1/Editor/Data/Managed/UnityEngine/UnityEngine.AnimationModule.dll"]
command += ["/out:" + str(HERE / "IndependentNumberAudit.dll"), str(HERE / "IndependentNumberAudit.cs")]
run = subprocess.run(command, cwd=ROOT, text=True, capture_output=True, encoding="utf8")
(HERE / "compile-observer.json").write_text(json.dumps({"command": command, "exit": run.returncode, "stdout": run.stdout, "stderr": run.stderr}, indent=2) + "\n", encoding="utf8")
assert run.returncode == 0, run.stdout + run.stderr
print(json.dumps({"frozenFiles": len(candidate["files"]), "changes": len(changed), "deltaFiles": len(delta), "observerCompile": "passed"}))
