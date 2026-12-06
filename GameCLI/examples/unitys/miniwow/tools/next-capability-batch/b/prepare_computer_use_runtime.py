"""Copy unmodified installed packages into an ignored, correctly scoped runtime."""
import hashlib
import json
from pathlib import Path
import shutil
import subprocess

HERE = Path(__file__).resolve().parent
REPO = HERE.parents[5]
CLIENT = REPO / "examples/unitys/miniwow/client"
SOURCE = Path("D:/ai/my_git/codex-hack/portable/codex-26.1117.4957.0/app/resources/cua_node/bin/node_modules")
RUNTIME = CLIENT / "Library/tools-runtime/computer-use"
MODULES = RUNTIME / "node_modules"
RUNTIME.mkdir(parents=True, exist_ok=True)
manifest = {"source": str(SOURCE), "runtime": str(RUNTIME), "packages": [],
            "policy": "Unmodified installed package copies; no Sky import or desktop/helper action."}
for source_name, target_name in [("%40oai/sky", "@oai/sky"),
                                 ("%40statsig/js-client", "@statsig/js-client"),
                                 ("%40statsig/client-core", "@statsig/client-core")]:
    source = SOURCE / source_name
    target = MODULES / target_name
    assert not target.exists(), str(target)
    shutil.copytree(source, target)
    package = json.loads((source / "package.json").read_text(encoding="utf-8"))
    files = []
    for item in sorted(source.rglob("*")):
        if not item.is_file():
            continue
        relative = item.relative_to(source)
        original_hash = hashlib.sha256(item.read_bytes()).hexdigest()
        assert original_hash == hashlib.sha256((target / relative).read_bytes()).hexdigest()
        files.append({"path": relative.as_posix(), "sha256": original_hash})
    manifest["packages"].append({"name": package["name"], "version": package["version"],
                                  "source": str(source), "target": str(target), "files": files})

(RUNTIME / "package.json").write_text(json.dumps({"name": "miniwow-computer-use-runtime",
                                                 "private": True, "type": "module"}, indent=2),
                                      encoding="utf-8")
(RUNTIME / "source-manifest.json").write_text(json.dumps(manifest, indent=2), encoding="utf-8")
script = r'''import { createRequire } from 'node:module';
import { writeFileSync } from 'node:fs';
const root = createRequire(import.meta.url);
const sky = root.resolve('@oai/sky');
const skyRequire = createRequire(sky);
const statsig = skyRequire.resolve('@statsig/js-client');
const statsigRequire = createRequire(statsig);
const core = statsigRequire.resolve('@statsig/client-core');
const result = {sky, statsig, core, mode:'resolve-only; no package code imported'};
writeFileSync(new URL('./resolution.json', import.meta.url), JSON.stringify(result,null,2));
console.log(JSON.stringify(result,null,2));
'''
(RUNTIME / "resolve-only.mjs").write_text(script, encoding="utf-8")
result = subprocess.run(["node", str(RUNTIME / "resolve-only.mjs")], capture_output=True,
                        encoding="utf-8")
(RUNTIME / "resolution.log").write_text(result.stdout + result.stderr, encoding="utf-8")
print(result.stdout)
print(result.stderr)
assert result.returncode == 0
