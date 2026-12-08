"""Serialize this batch's formal CLI imports and previewed native authoring operations."""
import argparse
import hashlib
import json
import os
from pathlib import Path
import subprocess
import time

ROOT = Path(__file__).resolve().parents[3]
CLIENT = ROOT / 'client'
CLI = CLIENT / 'Library/UnityCLI/UnityCLI.exe'
WORK = CLIENT / 'Library/GameCLI/GrowthCapability'
parser = argparse.ArgumentParser()
parser.add_argument('operation', choices=['imports', 'result-prefabs', 'native', 'metadata'])
parser.add_argument('--scope')
args = parser.parse_args()
OUTPUT = WORK / ('author-' + str(time.time_ns()))
OUTPUT.mkdir()
sequence = 0


def save(label, value):
    global sequence
    sequence += 1
    (OUTPUT / f'{sequence:03}-{label}.json').write_text(json.dumps(value, ensure_ascii=False, indent=2), encoding='utf8')


def cli(*arguments):
    environment = dict(os.environ, UNITYCLI_REQUEST_TIMEOUT_SECONDS='180')
    process = subprocess.run([str(CLI), '--project', str(CLIENT), '--format', 'json', *arguments],
        capture_output=True, encoding='utf8', timeout=240, env=environment)
    value = json.loads(process.stdout)
    save('cli', dict(arguments=arguments, exit=process.returncode, response=value, stderr=process.stderr))
    if process.returncode or not value.get('ok'):
        raise RuntimeError(value)
    print(json.dumps(dict(command=arguments[:2], status=value.get('status'))), flush=True)
    return value


def native(scope, dry, previous=None):
    request = WORK / 'battle-ui.request.json'
    result = WORK / 'battle-ui.result.json'
    assert not request.exists(), 'Another explicit native request is still queued.'
    if scope == 'backdrop' and not dry:
        for path, expected in previous['prefabHashes'].items():
            assert hashlib.sha256((CLIENT / path).read_bytes()).hexdigest() == expected, path
    if result.exists():
        result.unlink()
    value = dict(previous or {}, scope=scope, dryRun=dry)
    request.write_text(json.dumps(value), encoding='utf8')
    deadline = time.monotonic() + 180
    while not result.exists():
        if time.monotonic() >= deadline:
            raise TimeoutError('Native author request did not finish; preserve its request and investigate.')
        time.sleep(.2)
    response = json.loads(result.read_text(encoding='utf-8-sig'))
    if scope == 'backdrop' and dry and 'error' not in response:
        response['prefabHashes'] = {row['path']: hashlib.sha256((CLIENT / row['path']).read_bytes()).hexdigest()
                                  for row in response['pages']}
    save(scope + ('-preview' if dry else '-apply'), dict(request=value, response=response))
    if isinstance(response, dict) and 'error' in response:
        raise RuntimeError(response)
    print(json.dumps(dict(scope=scope, dryRun=dry, result=response)), flush=True)
    return response


def metadata(widget, prefab, path=None):
    arguments = ['widget-metadata', widget, '--vm', widget.replace('UI', 'VM'), '--prefab', prefab]
    if path:
        arguments.extend(['--path', path])
    cli(*arguments, '--dry-run')
    cli(*arguments)


if args.operation == 'imports':
    rows = json.loads((ROOT / 'tools/growth-capability-batch/b/imports.json').read_text(encoding='utf8'))
    for row in rows:
        source = ROOT / row['source']
        assert hashlib.sha256(source.read_bytes()).hexdigest() == row['sha256']
        target = CLIENT / row['destination']
        if target.exists():
            assert hashlib.sha256(target.read_bytes()).hexdigest() == row['sha256'], str(target)
        else:
            cli('asset', 'import', '--src', str(source.resolve()), '--dst', row['destination'])
    isolated = ROOT / 'tools/growth-capability-batch/b/isolated/client'
    for source in (isolated / 'Assets/Data/Widgets/Common/Micros/BuildingUpgradeEffects').glob('*.png'):
        cli('asset', 'import', '--src', str(source.resolve()), '--dst', source.relative_to(isolated).as_posix())
elif args.operation == 'result-prefabs':
    directory = ROOT / 'tools/growth-capability-batch/b'
    for widget, target in [
        ('UIBlacksmithUpgradeEntry', 'Assets/Data/Widgets/Common/Micros/UIBlacksmithUpgradeEntry.prefab'),
        ('UIBlacksmithUpgrade', 'Assets/Data/Widgets/Blacksmith/UIBlacksmithUpgrade.prefab')]:
        arguments = ['ugui', widget, '--json', str(directory / (widget + '.json')), '--manifest',
            str(directory / (widget + '.materials.json')), '--prefab', target, '--no-scene-replace']
        cli(*arguments, '--dry-run')
        cli(*arguments)
        if widget == 'UIBlacksmithUpgradeEntry':
            cli('components', 'add', '--asset', target, '--path', widget, '--component', widget)
            metadata(widget, target)
elif args.operation == 'native':
    assert args.scope, 'Select the one concrete reviewed native operation.'
    previous = native(args.scope, True)
    native(args.scope, False, previous if isinstance(previous, dict) else None)
elif args.operation == 'metadata':
    for widget, prefab in [
        ('UIBlacksmith', 'Assets/Data/Widgets/Blacksmith/UIBlacksmith.prefab'),
        ('UIBlacksmithEntry', 'Assets/Data/Widgets/Common/Micros/UIBlacksmithEntry.prefab'),
        ('UIBlacksmithConfirm', 'Assets/Data/Widgets/Blacksmith/UIBlacksmithConfirm.prefab'),
        ('UIBlacksmithHero', 'Assets/Data/Widgets/Common/Micros/UIBlacksmithHero.prefab'),
        ('UIBlacksmithUpgradeEntry', 'Assets/Data/Widgets/Common/Micros/UIBlacksmithUpgradeEntry.prefab'),
        ('UIBlacksmithUpgrade', 'Assets/Data/Widgets/Blacksmith/UIBlacksmithUpgrade.prefab')]:
        metadata(widget, prefab, widget)

print(str(OUTPUT), flush=True)
