"""Run the formal native author and retain current-delta results and stable asset hashes."""
from pathlib import Path
import hashlib
import json
import sys
import time

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[3]
BRIDGE = ROOT / 'client/Library/MW024'
records = []
for operation in sys.argv[1:] or ['battle-numbers-plan', 'battle-numbers', 'battle-numbers']:
    started = time.time_ns()
    (BRIDGE / 'rebuild.request').write_text(operation, encoding='utf8')
    deadline = time.monotonic() + 50
    result = BRIDGE / 'rebuild.result'
    while time.monotonic() < deadline:
        if not (BRIDGE / 'rebuild.request').exists() and result.exists() and result.stat().st_mtime_ns >= started:
            try:
                value = json.loads(result.read_text(encoding='utf8'))
                break
            except (OSError, json.JSONDecodeError):
                pass
        time.sleep(.1)
    else:
        raise RuntimeError('Native author did not finish: ' + operation)
    paths = [ROOT / 'client/Assets/Data/Widgets/BattleEntry/UIFight.prefab',
             ROOT / 'client/Assets/Data/Scenes/FirstBattle/map_0.prefab']
    paths += sorted((ROOT / 'client/Assets/Data/Widgets/BattleEntry/Numbers').glob('*'))
    files = {path.relative_to(ROOT).as_posix(): hashlib.sha256(path.read_bytes()).hexdigest()
             for path in paths if path.is_file()}
    record = {'operation': operation, 'result': value, 'files': files}
    records.append(record)
    (HERE / 'author-results.json').write_text(json.dumps(records, ensure_ascii=False, indent=2) + '\n', encoding='utf8')
    print(json.dumps({'operation': operation, 'files': len(files), 'result': value}), flush=True)
if len(records) > 1 and records[-1]['operation'] == records[-2]['operation']:
    assert records[-1]['files'] == records[-2]['files'], 'Repeated native author changed serialized assets'
