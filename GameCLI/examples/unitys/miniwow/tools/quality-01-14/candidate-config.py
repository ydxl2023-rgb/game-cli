"""Stage Q16 maximum-attribute projections. No edits to live workbooks or Unity assets."""
from pathlib import Path
import hashlib
import json
import shutil
import sys

root = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(root / 'tools/multi-party-battle'))
import configure

out = root / 'client/Library/GameCLI/Quality/Q16'
out.mkdir(parents=True, exist_ok=True)
configure.OUT = out
source = root / 'config/propHero.xlsx'
stage = out / 'input' / source.name
stage.parent.mkdir(exist_ok=True)
source_hash = hashlib.sha256(source.read_bytes()).hexdigest()
values = {}
for hero in json.loads((root / 'research/config-study/tables/tbhero.json').read_bytes()):
    stats = hero['MaxAttribute'][:3]
    assert [s['AttributeID'] for s in stats] == [4100, 4107, 4101]
    values[hero['ID']] = [s['AttributeValue'] for s in stats]
fields, rows = configure.read_rows(source, 'HeroGrowth')
assert 'MaxAttribute' not in fields and len(rows) == len(values)
shutil.copy2(source, stage)
configure.extend_schema(stage, 'HeroGrowth', [('MaxAttribute', 'List<int>')])
for row in rows:
    configure.upsert(stage, 'HeroGrowth', {'ID': row['ID'], 'MaxAttribute': values[row['ID']]})
assert source_hash == hashlib.sha256(source.read_bytes()).hexdigest()
print(stage, len(rows), source_hash)
