"""Retain actual native presentation/HUD/full authoring results and compare all scoped resource hashes."""
from pathlib import Path
import hashlib
import importlib.util
import json
import sys

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[3]
spec = importlib.util.spec_from_file_location('requests', HERE.parent / 'exact/editor_request.py')
requests = importlib.util.module_from_spec(spec)
spec.loader.exec_module(requests)
destination = HERE / (sys.argv[1] if len(sys.argv) > 1 else 'native-authoring19')
if destination.resolve().parent != HERE.resolve():
    raise RuntimeError('Evidence folder must be a direct child of this source study')
destination.mkdir(exist_ok=False)


def snapshot():
    result = {}
    for folder in ('client/Assets/Data/Widgets/BattleEntry', 'client/Assets/Data/Scenes/FirstBattle'):
        for path in (ROOT / folder).rglob('*'):
            if path.is_file():
                result[path.relative_to(ROOT).as_posix()] = hashlib.sha256(path.read_bytes()).hexdigest()
    return result


before = snapshot()
(destination / 'before.json').write_text(json.dumps(before, indent=2), encoding='utf8')
steps = []
for index, operation in enumerate(('presentation-native', 'hud-plan', 'hud', 'hud', 'full-plan', 'full', 'full')):
    result = requests.request(operation, destination / (str(index) + '-' + operation + '.json'))
    after = snapshot()
    changed = [path for path in sorted(before.keys() | after.keys()) if before.get(path) != after.get(path)]
    step = {'operation': operation, 'index': index, 'resourceFiles': len(after),
            'changedFiles': changed, 'changedCount': len(changed)}
    steps.append(step)
    (destination / (str(index) + '-hashes.json')).write_text(json.dumps(after, indent=2), encoding='utf8')
    (destination / 'comparison.json').write_text(json.dumps(steps, indent=2), encoding='utf8')
    print(json.dumps(step), flush=True)
    if index in (0, 1, 3, 4, 6) and changed:
        raise RuntimeError('A repeated or planning native operation changed resources: ' + operation)
    before = after
