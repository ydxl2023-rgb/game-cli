"""Run native Editor authoring sequentially and preserve results after the request is consumed."""
from pathlib import Path
import hashlib
import json
import sys
import time

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[4]
bridge = ROOT / 'client/Library/MW024'
results = []
operations = tuple(sys.argv[1:]) or ('transition-native-plan', 'transition-native', 'map-reward', 'map-reward')
output_name = 'author-' + '-'.join(operations) + '.json' if sys.argv[1:] else 'author-sequence.json'
for operation in operations:
    started = time.time_ns()
    (bridge / 'rebuild.request').write_text(operation, encoding='utf8')
    result = bridge / 'rebuild.result'
    deadline = time.monotonic() + 50
    while time.monotonic() < deadline:
        if not (bridge / 'rebuild.request').exists() and result.exists() and result.stat().st_mtime_ns >= started:
            try:
                text = result.read_text(encoding='utf8')
                value = {'status': 'ok'} if text.strip() == 'ok' else json.loads(text)
                break
            except (OSError, json.JSONDecodeError):
                pass
        time.sleep(.1)
    else:
        raise RuntimeError('Native author did not complete: ' + operation)
    record = {'operation': operation, 'result': value,
              'mapSha256': hashlib.sha256((ROOT / 'client/Assets/Data/Widgets/BattleEntry/UIBattleEntry.prefab').read_bytes()).hexdigest(),
              'fightSha256': hashlib.sha256((ROOT / 'client/Assets/Data/Widgets/BattleEntry/UIFight.prefab').read_bytes()).hexdigest()}
    results.append(record)
    (HERE / f'{output_name}.{len(results)}.prefab-snapshot.txt').write_bytes(
        (ROOT / 'client/Assets/Data/Widgets/BattleEntry/UIBattleEntry.prefab').read_bytes())
    (HERE / output_name).write_text(json.dumps(results, indent=2), encoding='utf8')
    print(json.dumps(record), flush=True)
if len(results) >= 2 and operations[-1] == operations[-2]:
    assert results[-1]['mapSha256'] == results[-2]['mapSha256'], 'Repeated author changed prefab identity'
