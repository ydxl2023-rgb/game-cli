"""Home responsibility migration using native Unity asset operations."""
import datetime
import hashlib
import importlib.util
import json
from pathlib import Path
import re
import subprocess
import sys

ROOT = Path(__file__).resolve().parents[2]
HERE = Path(__file__).resolve().parent
CLIENT = ROOT / 'client'
WORK = CLIENT / 'Library/GameCLI/HomeStructure'
WORK.mkdir(parents=True, exist_ok=True)


def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def save(name, value):
    (HERE / name).write_text(json.dumps(value, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')


def cli(*args):
    process = subprocess.run([str(CLIENT / 'Library/UnityCLI/UnityCLI.exe'), '--project', str(CLIENT),
        '--format', 'json', *args], capture_output=True, encoding='utf-8', timeout=220)
    with (HERE / 'migration-cli.jsonl').open('a', encoding='utf-8') as stream:
        stream.write(json.dumps({'utc': datetime.datetime.now(datetime.timezone.utc).isoformat(),
            'args': args, 'exit': process.returncode, 'stdout': process.stdout, 'stderr': process.stderr}) + '\n')
    result = json.loads(process.stdout)
    assert process.returncode == 0 and result['ok'], result
    return result['data']


def protect():
    # The existing inn helper assumes Play mode. A stopped editor needs no lifecycle mutation.
    spec = importlib.util.spec_from_file_location('current_protection', ROOT / 'tools/inn-system/acceptance/protect_current_user.py')
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    status = cli('run', 'status')
    assert not status['isPlaying'] and not status['isPlayingOrWillChangePlaymode'], status
    native = module.namespace()
    typed = module.typed_native(native)
    assert len(typed) == 3
    token = datetime.datetime.now(datetime.timezone.utc).strftime('%Y%m%d-%H%M%SZ')
    output = WORK / (token + '-user-protected')
    mirror = WORK / 'protection-mirror' / output.name
    for directory in [output, mirror]:
        directory.mkdir(parents=True, exist_ok=False)
        for name, value in [('native.json', native), ('typed.json', typed)]:
            (directory / name).write_text(json.dumps(value, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
    assert module.namespace() == native
    record = {'source': str(output), 'mirror': str(mirror), 'nativeCount': len(native),
        'typedCount': len(typed), 'namespaceCanonicalSha256': module.digest(module.canonical(native)),
        'files': {name: sha(output / name) for name in ['native.json', 'typed.json']}, 'editor': status,
        'identity': json.loads((CLIENT / 'ProjectSettings/GameCLIProject.json').read_text(encoding='utf-8-sig'))}
    for name in record['files']:
        assert (output / name).read_bytes() == (mirror / name).read_bytes()
    save('USER-PROTECTION.json', record)
    print(json.dumps(record))
