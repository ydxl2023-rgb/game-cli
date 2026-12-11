"""Freeze the current formal product and exact original purchase authoring inputs."""
import argparse
import datetime
import hashlib
import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument('output', type=Path)
args = parser.parse_args()
files = set()
for relative in ['client/Assets', 'client/LocalPackages', 'client/Packages', 'client/ProjectSettings']:
    for path in (ROOT / relative).rglob('*'):
        if path.is_file() and not any(part in {'.git', '.svn', 'node_modules', 'bin', 'obj', '__pycache__'}
                                      for part in path.relative_to(ROOT / relative).parts):
            files.add(path)
files.update((ROOT / 'config').glob('*.xlsx'))
for relative in ['tools/equipment-purchase/a/source-ui.json', 'tools/equipment-purchase/a/imports.json',
                 'tools/equipment-purchase/a/equipment-source.json', 'tools/equipment-purchase/a/sprite-layout.json',
                 'tools/equipment-purchase/configuration-source.json']:
    files.add(ROOT / relative)
files.update((ROOT / 'tools/equipment-purchase/a/ui-assets').glob('*.png'))
rows = [dict(path=path.relative_to(ROOT).as_posix(), bytes=path.stat().st_size,
             sha256=hashlib.sha256(path.read_bytes()).hexdigest()) for path in sorted(files)]
record = dict(schemaVersion=1, frozenUtc=datetime.datetime.now(datetime.timezone.utc).isoformat(),
              identity=json.loads((ROOT / 'client/ProjectSettings/GameCLIProject.json').read_text(encoding='utf-8-sig')),
              target=str(ROOT / 'client'), scope='Original equipment purchase reservation, world route, counter exchange and feedback.',
              exclusions=['Library, raw test evidence, user archives, mutable acceptance reports', 'Package build caches'],
              files=rows)
raw = (json.dumps(record, ensure_ascii=False, indent=2) + '\n').encode('utf8')
args.output.parent.mkdir(parents=True, exist_ok=True)
with args.output.open('xb') as stream:
    stream.write(raw)
print(json.dumps(dict(manifest=str(args.output.resolve()), files=len(rows), sha256=hashlib.sha256(raw).hexdigest())))
