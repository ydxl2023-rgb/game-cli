"""Exercise the merged real UI route with pre-Play backup and shutdown-before-restore."""
from pathlib import Path
import base64
import hashlib
import importlib.util
import json
import shutil
import subprocess
import sys
import time

ROOT = Path(__file__).resolve().parents[3]
OUT = ROOT / 'client/Library/MW024Merge' / (sys.argv[1] if len(sys.argv) > 1 else 'smoke')
OUT.mkdir(exist_ok=False)


def module(name, path):
    spec = importlib.util.spec_from_file_location(name, path)
    result = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(result)
    return result


sys.argv = [sys.argv[0], 'merge-smoke']
r = module('real_route', ROOT / 'tools/first-battle/fidelity/acceptance/independent-final2/run.py')
r.HERE = OUT
guard = module('native_guard', ROOT / 'tools/first-battle/fidelity/exact/native_prefs_guard.py')
safe = module('safe', ROOT / 'tools/first-battle/fidelity/acceptance/independent-final19-native-presentation/protected19_helpers.py')
safe.install_token_refresh(r)
assert safe.quiescent(r)
backup = ROOT / 'client/Library/MW024-player-backup.json'
assert not backup.exists(), 'An earlier protected round still owns the backup.'
native = guard.values()
archive = {'purpose': 'known-current-before-merge-smoke-editor-stopped',
           'originalAccountRecovered': False, 'sid': guard.current_sid(),
           'registryPath': guard.REGISTRY_PATH, 'values': native}
raw = (json.dumps(archive, indent=2) + '\n').encode('utf-8')
for name in ('native-before.json', 'native-before-mirror.json'):
    with (OUT / name).open('xb') as output:
        output.write(raw)
prefs = {}
for name, value in native.items():
    if value['present']:
        prefs[name.rsplit('_h', 1)[0]] = (base64.b64decode(value['value']).rstrip(b'\0').decode('utf-8')
                                         if value['type'] == 3 else value['value'])
with backup.open('x', encoding='utf-8') as output:
    json.dump(prefs, output, ensure_ascii=False)
shutil.copyfile(backup, OUT / 'original-player.json')
assert native == guard.values(), 'Native state changed before Play; fixture was not installed.'
passed = False


def wait_for(label, predicate, seconds=20):
    deadline = time.monotonic() + seconds
    while time.monotonic() < deadline:
        value = predicate()
        if value:
            return value
        time.sleep(.2)
    raise RuntimeError(label + ' timed out')


def shot(label):
    name = 'merge-smoke-' + label
    r.independent('Capture', name)
    source = ROOT / 'client/Library/MW024' / (name + '.png')
    wait_for('capture ' + label, lambda: source.is_file() and source.stat().st_size)
    shutil.copyfile(source, OUT / (label + '.png'))


try:
    r.start_play()
    r.probe('Prepare', True)
    r.call('MiniwowTaskProbe', 'EnterGame')
    # Home's scene loads asynchronously after the login event. The established
    # route probe samples only once this normal scene initialization completes.
    time.sleep(5)
    baseline = r.observe()
    r.save('town', baseline)
    print('Town ready', flush=True)
    r.select()
    r.wait_depart()
    shot('gathering')
    print('Gathering ready', flush=True)
    active = r.depart()
    assert active['gold'] == 19000 and not active['passed'] and not active['attempt'], active
    shot('battle')
    result = r.settle()
    r.save('result', result)
    assert result['wins'] == 3 and result['gold'] == 19000 and not result['claimed'], result
    report = json.loads(r.probe('Report'))['battle']
    health = [lane['encounters'][-1]['rounds'][-1]['actions'][-1]['heroHp'] for lane in report['formation']]
    assert health == [65, 58, 44], health
    r.save('report', report)
    shot('settlement')
    r.click('ContinueClick', retry=True)
    returned = r.town(baseline)
    assert returned['gold'] == 19000
    shot('returned-unclaimed')
    r.click('TaskClick', retry=True)
    claimed = wait_for('manual reward', lambda: (value if (value := r.observe())['gold'] == 19400 else None))
    r.save('manual-claim', claimed)
    r.probe('RepeatClaim')
    assert r.observe()['gold'] == 19400
    errors = r.cli('console', '--type', 'error', '--count', '15')
    r.save('console', errors)
    assert errors['totalCount'] == 0, errors
    passed = True
    print('Strong65/58/44, return19000, manual19400, repeat unchanged, Console0', flush=True)
finally:
    # XApp's existing idempotent owner shutdown disposes all gameplay writers before
    # restoring preferences. OnDestroy can then only repeat the guarded shutdown.
    state = r.cli('run', 'status')
    if state['isPlaying']:
        r.call('Oathx.Core.XApp', 'ShutdownRuntime')
        r.probe('Restore')
        r.cli('run', 'stop')
        r.save('stopped', safe.wait_stopped(r))
    assert guard.values() == native, 'Post-Stop native bytes differ; immutable originals retained.'
    assert (OUT / 'native-before.json').read_bytes() == raw
    assert (OUT / 'native-before-mirror.json').read_bytes() == raw
    r.save('native-after', {'matchesBeforePlayBytes': True, 'archiveSha256': hashlib.sha256(raw).hexdigest(),
                            'originalAccountRecovered': False})
    r.save('status', {'passed': passed, 'guardPassed': True})
print('Merge smoke passed; original current native bytes restored after Stop.', flush=True)
