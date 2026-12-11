"""Copy original repair effect dependency closure without changing source serialization."""
import hashlib
import json
import pathlib
import re
import shutil

ROOT = pathlib.Path(__file__).resolve().parents[2]
SOURCE = ROOT.parent / 'miniwow/client/Assets'
TARGET = ROOT / 'client/Assets'
DESTINATION = TARGET / 'Data/Effects/FacilityRepair/Source'
OUT = ROOT / 'runs/20261211-facility-repair'


def index(root):
    result = {}
    for path in root.rglob('*.meta'):
        match = re.search(r'^guid: (\w+)', path.read_text(errors='ignore'), re.M)
        if match:
            result[match[1]] = path.with_suffix('')
    return result


source_index = index(SOURCE)
target_index = index(TARGET)
pending = [SOURCE / 'Data/Scenes/Home/Opening/Recovered/e_jianzhu_jiesuo_priest_smoke_1.prefab']
closure = set()
while pending:
    path = pending.pop()
    if path in closure:
        continue
    closure.add(path)
    for file in [path, pathlib.Path(str(path) + '.meta')]:
        for guid in re.findall(r'guid: ([a-f0-9]{32})', file.read_text(errors='ignore')):
            if guid.startswith('000000'):
                continue
            if guid not in source_index:
                raise ValueError('Unresolved dependency ' + guid)
            pending.append(source_index[guid])

records = []
for path in sorted(closure):
    destination = DESTINATION / path.name
    meta = pathlib.Path(str(path) + '.meta')
    guid = re.search(r'^guid: (\w+)', meta.read_text(), re.M)[1]
    if guid in target_index and target_index[guid] != destination:
        raise ValueError('Existing GUID collision: ' + str(target_index[guid]))
    if path.suffix == '.cs':
        raise ValueError('Unexpected runtime script dependency: ' + str(path))
    records.append(dict(source=str(path), destination=str(destination), guid=guid,
                        sha256=hashlib.sha256(path.read_bytes()).hexdigest()))

DESTINATION.mkdir(parents=True, exist_ok=True)
OUT.mkdir(parents=True, exist_ok=True)
for item in records:
    shutil.copy2(item['source'], item['destination'])
    shutil.copy2(item['source'] + '.meta', item['destination'] + '.meta')
    assert hashlib.sha256(pathlib.Path(item['destination']).read_bytes()).hexdigest() == item['sha256']
(OUT / 'source-copy.json').write_text(json.dumps(dict(count=len(records), guidCollisions=[],
    unresolved=[], files=records), indent=2), encoding='utf-8')
print(json.dumps(dict(copied=len(records), guidCollisions=0, unresolved=0)))
