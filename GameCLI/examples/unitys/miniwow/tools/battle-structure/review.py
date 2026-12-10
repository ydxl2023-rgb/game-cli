"""Serial migration regression runner. Protected input and raw CLI results stay separate."""
import base64
import datetime
import hashlib
import importlib.util
import json
from pathlib import Path
import subprocess
import sys
import time

from migrate import ROOT, HERE, CLIENT, WORK
sys.path.insert(0, str(ROOT / 'tools/editor-background'))
from window_recording import record_command

OUT = WORK / 'runtime-review'
OUT.mkdir(exist_ok=True)


def save(name, value):
    (OUT / (name + '.json')).write_text(json.dumps(value, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
    return value


def cli(*args):
    process = subprocess.run([str(CLIENT / 'Library/UnityCLI/UnityCLI.exe'), '--project', str(CLIENT),
        '--format', 'json', *args], capture_output=True, encoding='utf-8', timeout=220)
    with (OUT / 'unity.jsonl').open('a', encoding='utf-8') as stream:
        stream.write(json.dumps({'utc': datetime.datetime.now(datetime.timezone.utc).isoformat(),
            'args': args, 'exit': process.returncode, 'stdout': process.stdout, 'stderr': process.stderr}, ensure_ascii=False) + '\n')
    result = json.loads(process.stdout)
    assert process.returncode == 0 and result['ok'], result
    return result['data']


def call(owner, member, *args):
    return cli('call', '--invoke-type', owner, '--invoke-member', member,
        '--args-json', json.dumps(args, ensure_ascii=False))['returnSummary']


def parsed(member, *args):
    return json.loads(call('BattleStructureReview', member, *args))


def wait(predicate, description, timeout=90):
    deadline = time.monotonic() + timeout
    while time.monotonic() < deadline:
        value = predicate()
        if value:
            return value
        time.sleep(.25)
    raise RuntimeError(description)


def snap(name):
    return save(name, parsed('Snapshot'))


def click(owner, button):
    if owner != 'UILogin':
        wait(lambda: any(row['name'] == button and row['top'] and row['interactable']
            for row in parsed('Snapshot')['buttons']), 'native top-raycast readiness ' + button, 45)
    value = parsed('Click', owner, button)
    save('pointer-' + str(time.monotonic_ns()) + '-' + owner + '-' + button, value)
    assert value['accepted'], value
    return value


def brief(value):
    return {'runtime': value['runtime'], 'ready': value['ready'], 'rooms': value['rooms'],
        'pages': value['pages'], 'buttons': [b['name'] for b in value['buttons'] if b['top'] and b['interactable']],
        'report': {key: (value.get('report') or {}).get(key) for key in ['stageId', 'attemptId', 'won']}}


def begin():
    wait(lambda: cli('run', 'status')['isPlaying'], 'Play startup', 180)
    call('System.Reflection.Assembly', 'LoadFrom', str(WORK / 'BattleStructureReview.dll'))
    call('BattleStructureReview', 'Environment')
    wait(lambda: call('MiniwowPrebattleProbe', 'IsLoginReady').lower() == 'true', 'Login ready', 120)
    call('MiniwowHomeProbe', 'SetResolution', 1080, 1920)
    source = CLIENT / 'Library/GameCLI/MultiPartyBattle/acceptance/20261206-184623-party-dungeon-natural/337-60756-claimed-natural-preferences.json'
    save('input-origin', {'path': str(source), 'sha256': hashlib.sha256(source.read_bytes()).hexdigest(),
        'kind': 'unmodified previously earned legal chapter-six checkpoint; no injected fields or seed selection'})
    call('MiniwowPrebattleProbe', 'RestoreUser', str(source))
    assert json.loads(call('MiniwowChapterProbe', 'CapturePreferences')) == json.loads(source.read_text(encoding='utf-8'))
    click('UILogin', 'EnterClick')
    wait(lambda: any(row['state'] == 'Ready' for row in
        json.loads(call('MiniwowRuntimeProbe', 'Snapshot'))['instances']), 'Home runtime')
    time.sleep(2)
    contracts = save('contracts', parsed('Contracts'))
    assert contracts['configuredType'] == contracts['actualType'] == 'BattleSystem'
    assert contracts['active'] and contracts['oldTypeAbsent']
    assert all(row['missing'] == 0 and not row['unresolvedStrings'] for row in contracts['assets'])
    old = save('old-report-json-capture', parsed('CaptureReport'))
    assert old['equal']
    assert save('old-report-detached-duplicate', parsed('DuplicateFinished'))['unchanged']
    print(json.dumps(brief(snap('initial-home'))))


def record(label):
    print(json.dumps(record_command(cli, OUT, label)))


def restore():
    spec = importlib.util.spec_from_file_location('protection', ROOT / 'tools/inn-system/acceptance/protect_current_user.py')
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    protection = json.loads((HERE / 'USER-PROTECTION.json').read_text())
    source = Path(protection['source'])
    for name, expected in protection['files'].items():
        assert hashlib.sha256((source / name).read_bytes()).hexdigest() == expected
        assert (source / name).read_bytes() == (Path(protection['mirror']) / name).read_bytes()
    native = json.loads((source / 'native.json').read_text(encoding='utf-8'))
    typed = json.loads((source / 'typed.json').read_text(encoding='utf-8'))
    status = cli('run', 'status')
    assert status['isPlaying']
    if status['isPaused']:
        cli('run', 'resume')
    call('MiniwowTaskProbe', 'Return')
    wait(lambda: call('MiniwowPrebattleProbe', 'IsLoginReady').lower() == 'true', 'Normal Return to Login', 120)
    wait(lambda: not json.loads(call('MiniwowRuntimeProbe', 'Snapshot'))['instances'], 'Normal runtime shutdown')
    save('test-checkpoint-before-user-restore', json.loads(call('MiniwowChapterProbe', 'CapturePreferences')))
    call('MiniwowPrebattleProbe', 'RestoreUser', str(source / 'typed.json'))
    for name in set(module.namespace()) - set(native):
        call('UnityEngine.PlayerPrefs', 'DeleteKey', name.rsplit('_h', 1)[0])
    for name, row in native.items():
        key = name.rsplit('_h', 1)[0]
        if key in typed:
            continue
        if row['type'] == 3:
            call('UnityEngine.PlayerPrefs', 'SetString', key, base64.b64decode(row['value']).rstrip(b'\0').decode('utf-8'))
        elif row['type'] == 4:
            call('UnityEngine.PlayerPrefs', 'SetInt', key, row['value'])
        else:
            raise RuntimeError('Unexpected protected native type')
    call('UnityEngine.PlayerPrefs', 'Save')
    assert json.loads(call('MiniwowChapterProbe', 'CapturePreferences')) == typed
    cli('run', 'stop')
    final = wait(lambda: state if not (state := cli('run', 'status'))['isPlaying']
        and not state['isPlayingOrWillChangePlaymode'] else None, 'Stopped after restore')
    if final['isPaused']:
        cli('run', 'resume')
        final = cli('run', 'status')
    actual = module.namespace()
    errors = cli('console', '--type', 'error', '--count', '80')
    result = {'exactNativeRestored': actual == native, 'nativeCount': len(actual), 'typedCount': len(typed),
        'namespaceCanonicalSha256': module.digest(module.canonical(actual)), 'stopped': final,
        'consoleErrorCount': errors['totalCount'], 'activeBackup': (CLIENT / 'Library/MW024-player-backup.json').exists(),
        'source': str(source), 'nativePerValueEqual': {name: row == actual.get(name) for name, row in native.items()}}
    save('restoration-summary', result)
    (HERE / 'USER-RESTORATION.json').write_text(json.dumps(result, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
    assert result['exactNativeRestored'] and not result['activeBackup'] and not final['isPaused']
    assert errors['totalCount'] == 0, 'Resolve the archived Console errors before signing restoration.'
    print(json.dumps(result))


if __name__ == '__main__':
    action = sys.argv[1]
    if action == 'begin': begin()
    elif action == 'snapshot': print(json.dumps(brief(snap(sys.argv[2]))))
    elif action == 'click': print(json.dumps(click(sys.argv[2], sys.argv[3])))
    elif action == 'record': record(sys.argv[2])
    elif action == 'record-end': print(json.dumps(record_command(cli, OUT)))
    elif action == 'call': print(call(sys.argv[2], sys.argv[3], *[json.loads(arg) for arg in sys.argv[4:]]))
    elif action == 'restore': restore()
