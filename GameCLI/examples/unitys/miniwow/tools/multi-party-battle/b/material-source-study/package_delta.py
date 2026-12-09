"""Package only B's construction-task hunks; never copy whole product files to main."""
import difflib
import hashlib
import json
from pathlib import Path

HERE = Path(__file__).resolve().parent
WORK = Path("D:/sv_client/miniwow-mw-b/GameCLI/examples/unitys/miniwow/client")
before = json.loads((HERE / "before-sources.json").read_text(encoding="utf-8"))
patch = ""
files = []
for relative, original in before.items():
    path = WORK / relative
    current = path.read_text(encoding="utf-8-sig")
    name = "GameCLI/examples/unitys/miniwow/client/" + relative
    patch += "".join(difflib.unified_diff(original.splitlines(keepends=True),
                                        current.splitlines(keepends=True),
                                        fromfile="a/" + name, tofile="b/" + name))
    files.append({"path": relative, "isolatedSource": str(path),
                  "beforeNormalizedSha256": hashlib.sha256(original.encode()).hexdigest(),
                  "afterSha256": hashlib.sha256(path.read_bytes()).hexdigest()})
patch_path = HERE / "construction-task-v1.patch"
patch_path.write_text(patch, encoding="utf-8", newline="\n")
manifest = {"patch": patch_path.name, "patchSha256": hashlib.sha256(patch_path.read_bytes()).hexdigest(),
            "files": files, "unityExecuted": False,
            "generatedConfig": "Awaiting M source-table export; no generated field shim or fallback used"}
(HERE / "candidate-v1.json").write_text(json.dumps(manifest, indent=2) + "\n", encoding="utf-8")
print(json.dumps(manifest))
