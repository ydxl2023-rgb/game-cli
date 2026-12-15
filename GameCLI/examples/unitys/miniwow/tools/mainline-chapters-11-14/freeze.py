"""Freeze formal product inputs and immutable authoring evidence for one reviewable candidate."""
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
for relative in ['tools/dungeon-tax-batch/map-source.json', 'tools/dungeon-tax-batch/hero-projection-source.json',
                 'tools/dungeon-tax-batch/configuration-source.json', 'tools/dungeon-tax-batch/a/random-ui-source.json']:
    files.add(ROOT / relative)
directory = Path(__file__).resolve().parent
files.update(p for p in (directory.parent/'mainline-chapters-01-10').rglob('*.py') if 'cache' not in p.parts)
files.update(p for p in directory.rglob("*") if p.is_file() and p.suffix in {".py",".csv",".json",".cs",".ps1"} and not {"tickets","cache","independent","results"}.intersection(p.relative_to(directory).parts))
rows = [dict(path=path.relative_to(ROOT).as_posix(), bytes=path.stat().st_size,
             sha256=hashlib.sha256(path.read_bytes()).hexdigest()) for path in sorted(files)]
record = dict(schemaVersion=1, frozenUtc=datetime.datetime.now(datetime.timezone.utc).isoformat(),
              identity=json.loads((ROOT / 'client/ProjectSettings/GameCLIProject.json').read_text(encoding='utf-8-sig')),
              target=str(ROOT / 'client'), scope='MW-054, MW-034, MW-078 chapters 1-14 joint candidate',
              exclusions=['Library/raw evidence/test inputs/user archives/mutable review reports', 'Package build caches'], files=rows)
raw = (json.dumps(record, ensure_ascii=False, indent=2) + '\n').encode('utf8')
args.output.parent.mkdir(parents=True, exist_ok=True)
with args.output.open('xb') as stream:
    stream.write(raw)
print(json.dumps(dict(manifest=str(args.output.resolve()), files=len(rows), sha256=hashlib.sha256(raw).hexdigest())))



