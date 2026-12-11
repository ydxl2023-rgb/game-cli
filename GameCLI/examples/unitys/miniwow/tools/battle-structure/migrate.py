"""One-shot Battle structural migration. Unity asset moves use the native bridge."""
import datetime
import hashlib
import importlib.util
import json
from pathlib import Path
import re
import subprocess
import sys

from openpyxl import load_workbook

ROOT = Path(__file__).resolve().parents[2]
HERE = Path(__file__).resolve().parent
CLIENT = ROOT / 'client'
WORK = CLIENT / 'Library/GameCLI/BattleStructure'
OLD = 'Assets/Data/Widgets/BattleEntry/'
NEW = 'Assets/Data/Widgets/Battle/'


def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def save(name, value):
    (HERE / name).write_text(json.dumps(value, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')


def cli(*args):
    command = [str(CLIENT / 'Library/UnityCLI/UnityCLI.exe'), '--project', str(CLIENT), '--format', 'json', *args]
    process = subprocess.run(command, capture_output=True, encoding='utf-8', timeout=220)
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


def migrate():
    assert (HERE / 'USER-PROTECTION.json').is_file()
    assert not (HERE / 'MIGRATION-BASELINE.json').exists(), 'One-shot migration already has an immutable baseline.'
    old_sources = CLIENT / 'Assets/Scripts/Systems/BattleEntry'
    old_assets = CLIENT / 'Assets/Data/Widgets/BattleEntry'
    baseline = []
    for base in [old_sources, old_assets]:
        for path in [base.with_suffix('.meta'), *sorted(base.rglob('*'))]:
            if not path.is_file():
                continue
            relative = path.relative_to(CLIENT).as_posix()
            target = relative.replace('/Systems/BattleEntry', '/Systems/Battle').replace(OLD, NEW)
            if target == 'Assets/Data/Widgets/BattleEntry.meta':
                target = 'Assets/Data/Widgets/Battle.meta'
            target = target.replace('BattleEntrySystem.cs', 'BattleSystem.cs')
            row = {'old': relative, 'new': target, 'sha256': sha(path)}
            if path.suffix == '.meta':
                row['guid'] = re.search(r'^guid: (.+)$', path.read_text(encoding='utf-8-sig'), re.M).group(1)
            baseline.append(row)
    save('MIGRATION-BASELINE.json', {'head': subprocess.check_output(['git', 'rev-parse', 'HEAD'], cwd=ROOT, text=True).strip(), 'files': baseline})
    cli('asset', 'move', '--src', 'Assets/Scripts/Systems/BattleEntry', '--dst', 'Assets/Scripts/Systems/Battle')
    cli('asset', 'move', '--src', 'Assets/Scripts/Systems/Battle/BattleEntrySystem.cs', '--dst', 'Assets/Scripts/Systems/Battle/BattleSystem.cs')
    cli('asset', 'move', '--src', 'Assets/Data/Widgets/BattleEntry', '--dst', 'Assets/Data/Widgets/Battle')
    edits = []
    # Only current implementation and authoring sources; historical snapshots stay immutable.
    for path in (CLIENT / 'Assets').rglob('*.cs'):
        original = path.read_bytes()
        changed = original.replace(OLD.encode(), NEW.encode()).replace(b'BattleEntrySystem', b'BattleSystem')
        if changed != original:
            path.write_bytes(changed)
            edits.append(path.relative_to(ROOT).as_posix())
    system = CLIENT / 'Assets/Scripts/Systems/Battle/BattleSystem.cs'
    system.write_bytes(system.read_bytes().replace(b'Owns the unlocked first-stage entry without fabricating combat results.',
        b'Coordinates battle entry, deployment, gathering, playback settlement and return.'))
    report = CLIENT / 'Assets/Scripts/Systems/Battle/FightReport.cs'
    content = report.read_bytes()
    start = content.index(b'/// <summary>Generates the versioned local report before presentation starts.</summary>')
    end = content.index(b'/// <summary>One attack and its post-action state.', start)
    legacy = content[start:end]
    (report.parent / 'FightResolver.Legacy.cs').write_bytes(b'using System;\r\nusing System.Linq;\r\nusing Newtonsoft.Json;\r\n\r\n'
        + legacy.rstrip(b'\r\n') + b'\r\n')
    report.write_bytes(content[:start] + content[end:])
    save('RESOLVER-EXTRACTION.json', {'source': 'FightReport.cs', 'destination': 'FightResolver.Legacy.cs',
        'unchangedBlockSha256': hashlib.sha256(legacy).hexdigest(), 'bytes': len(legacy)})
    # Excel is the maintained input. Generated C# and bytes are changed only by e2cs.
    cells = []
    for path in sorted((ROOT / 'config').glob('*.xlsx')):
        book = load_workbook(path)
        for sheet in book:
            for row in sheet:
                for cell in row:
                    value = cell.value
                    if not isinstance(value, str):
                        continue
                    updated = value.replace(OLD, NEW).replace('BattleEntrySystem', 'BattleSystem')
                    if updated != value:
                        cells.append({'book': path.name, 'sheet': sheet.title, 'cell': cell.coordinate,
                            'old': value, 'new': updated})
        book.close()
    save('EXCEL-MAPPING.json', cells)
    for row in cells:
        column, number = re.fullmatch(r'([A-Z]+)([0-9]+)', row['cell']).groups()
        args = ['excel', 'set', '--file', str(ROOT / 'config' / row['book']), '--sheet', row['sheet'],
            '--row', number, '--col', column, '--value', row['new']]
        preview = cli(*args, '--dry-run')
        assert not preview['modified'] and not preview['issues'], preview
        actual = cli(*args)
        assert actual['modified'] and not actual['issues'], actual
    # The deployment prefab contains four serialized string arrays; GUID references need no edits.
    path = CLIENT / 'Assets/Data/Widgets/Battle/UIBattleDeployment.prefab'
    text = path.read_text(encoding='utf-8-sig')
    for name in ['bodyPaths', 'halfPaths', 'cardFramePaths', 'nameBackingPaths']:
        values = re.search(r'^  ' + name + r':\n((?:  - .+\n)+)', text, re.M).group(1).splitlines()
        for index, row in enumerate(values):
            value = row.strip()[2:].replace(OLD, NEW)
            cli('modify', '--asset', 'Assets/Data/Widgets/Battle/UIBattleDeployment.prefab', '--path',
                'UIBattleDeployment', '--component', 'UIBattleDeployment', '--property',
                f'{name}.Array.data[{index}]', '--value', value)
    save('SOURCE-EDITS.json', edits)


if __name__ == '__main__':
    {'protect': protect, 'migrate': migrate}[sys.argv[1]]()
