"""Restore literal filename aliases in the task runtime without changing package bytes."""
import hashlib
import json
from pathlib import Path
import shutil
from urllib.parse import unquote

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
RUNTIME = ROOT / "client/Library/tools-runtime/computer-use"
MODULES = RUNTIME / "node_modules"
mapping = []
for encoded in sorted(MODULES.rglob("*")):
    if not encoded.is_file() or "%" not in encoded.name:
        continue
    name = unquote(encoded.name)
    if name == encoded.name:
        continue
    assert "/" not in name and "\\" not in name and name not in (".", "..")
    decoded = encoded.with_name(name)
    assert not decoded.exists()
    shutil.copyfile(encoded, decoded)
    digest = hashlib.sha256(encoded.read_bytes()).hexdigest()
    assert digest == hashlib.sha256(decoded.read_bytes()).hexdigest()
    mapping.append({"encodedSource": str(encoded), "literalAlias": str(decoded), "sha256": digest,
                    "operation": "Byte-identical filename alias; encoded original retained"})
(RUNTIME / "filename-aliases.json").write_text(json.dumps(mapping, indent=2), encoding="utf-8")
print(json.dumps(mapping, indent=2))

script = r'''import {createRequire} from 'node:module';
import {readFileSync, readdirSync, writeFileSync} from 'node:fs';
import {join} from 'node:path';
import {fileURLToPath} from 'node:url';
const root = fileURLToPath(new URL('./node_modules/', import.meta.url));
const checks = [];
function visit(directory) {
  for (const entry of readdirSync(directory, {withFileTypes:true})) {
    const path = join(directory,entry.name);
    if (entry.isDirectory()) { visit(path); continue; }
    if (!entry.isFile() || !entry.name.endsWith('.js')) continue;
    const text = readFileSync(path,'utf8');
    const dependencies = new Set();
    for (const regex of [/\brequire\s*\(\s*["']([^"']+)["']\s*\)/g,
                         /\bfrom\s*["']((?:\.{1,2}\/|@|node:)[^"']+)["']/g,
                         /\bimport\s*\(\s*["']([^"']+)["']\s*\)/g]) {
      for (const match of text.matchAll(regex)) dependencies.add(match[1]);
    }
    const require = createRequire(path);
    for (const dependency of dependencies) {
      try { checks.push({path,dependency,resolved:require.resolve(dependency)}); }
      catch(error) { checks.push({path,dependency,error:String(error)}); }
    }
  }
}
visit(root);
const failures = checks.filter(check => check.error);
const result = {mode:'Static string dependencies resolved only; no package code loaded',
                checks:checks.length,failures,details:checks};
writeFileSync(new URL('./static-resolution.json',import.meta.url),JSON.stringify(result,null,2));
console.log(JSON.stringify({checks:checks.length,failures},null,2));
'''
(RUNTIME / "static-resolve-only.mjs").write_text(script, encoding="utf-8")
