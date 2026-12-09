"""Native asset renames plus mechanically equivalent source and tool references."""
import json
import re
import time
from pathlib import Path
from migrate import ROOT, HERE, CLIENT, WORK, cli, save, sha

mapping = json.loads((HERE / 'MAPPING.json').read_text())


def call(owner, method, *args):
    return cli('call', '--invoke-type', owner, '--invoke-member', method,
        '--args-json', json.dumps(args))['returnSummary']


records = []
# Each CLI asset operation owns the native AssetDatabase transaction.
try:
    for old, new in mapping['moves'].items():
        baseline = {item['path'].removeprefix('client/'): item['sha256'] for item in json.loads((HERE / 'BASELINE.json').read_text())['files']}
        before = {ext: baseline.get(old + ext, sha(CLIENT / ((old if (CLIENT / old).exists() else new) + ext))) for ext in ['', '.meta']}
        if (CLIENT / old).exists():
            try:
                result = cli('asset', 'move', '--src', old, '--dst', new)
            except (AssertionError, json.JSONDecodeError):
                assert (CLIENT / new).exists() and not (CLIENT / old).exists(), old
                time.sleep(2)
        records.append({'old': old, 'new': new, 'before': before,
            'guid': re.search(r'^guid: (\w+)', (CLIENT / (new + '.meta')).read_text(), re.M)[1]})
    replacements = {**mapping['moves'], **mapping['types']}
    replacements.update({Path(old).name: Path(new).name for old, new in mapping['moves'].items()})
    changed = []
    for base in [CLIENT / 'Assets/Scripts', CLIENT / 'Assets/Editor', ROOT / 'tools']:
        for path in base.rglob('*'):
            if path.suffix.lower() not in {'.cs', '.py', '.ps1', '.bat', '.sh', '.cmd', '.js', '.mjs'} or HERE in path.parents:
                continue
            relative = str(path.relative_to(ROOT)).replace('\\', '/').lower()
            if any(part in {'base', 'candidate', 'layout-repair-before'} or 'snapshot' in part or 'source-at-start' in part or part.startswith('independent-final') or part.startswith('compiled-') for part in relative.split('/')):
                continue
            source = path.read_text(encoding='utf-8-sig')
            current = source
            for old, new in sorted(replacements.items(), key=lambda item: -len(item[0])):
                current = re.sub(r"\b" + old + r"\b", new, current) if old in mapping["types"] else current.replace(old, new)
            if current != source:
                changed.append({'path': str(path.relative_to(ROOT)), 'before': sha(path)})
                path.write_text(current.rstrip() + '\n', encoding='utf-8',
                    newline='\r\n' if path.suffix == '.cs' else None)
    home = CLIENT / 'Assets/Scripts/Systems/Home/UI/UIHomeBuildingEntries.cs'
    hospital = CLIENT / 'Assets/Scripts/Systems/Hospital/UI/UIHospital.cs'
    declaration = '/// <summary>Commits construction after its cost-flight presentation.</summary>\npublic sealed class ReqHospitalRepair : UIRequestEvent { }'
    source = home.read_text(encoding='utf-8')
    assert declaration in source
    home.write_text(source.replace(declaration + '\n\n', ''), encoding='utf-8', newline='\r\n')
    source = hospital.read_text(encoding='utf-8')
    pos = source.index('/// <summary>')
    hospital.write_text(source[:pos] + declaration + '\n\n' + source[pos:], encoding='utf-8', newline='\r\n')
    events = json.loads((HERE / 'EVENT-DECLARATIONS.json').read_text())
    for target, names in events['partition'].items():
        (CLIENT / 'Assets/Scripts' / target).write_text('using Oathx.Core;\n\n'
            + '\n\n'.join(events['declarations'][name] for name in names) + '\n', encoding='utf-8', newline='\r\n')
    # Retire the already completed one-time migration; preserve its complete source in tools.
    path = CLIENT / 'Assets/Editor/MiniwowTownSetup.cs'
    source = path.read_text(encoding='utf-8')
    source = source.replace('            else if (action == "home-runtime")\n                MigrateHomeRuntime();\n', '')
    start = source.index('    /// <summary>Moves scene execution into Home while preserving serialized script identities.</summary>')
    end = source.index('    /// <summary>Imports skeletons', start)
    source = source[:start] + source[end:]
    path.write_text(source, encoding='utf-8', newline='\r\n')
    save('TOOL-EDITS.json', changed)
    save('NATIVE-MOVES.json', records)
finally:
    save('NATIVE-MOVES.json', records)
print(json.dumps({'nativeMoves': len(records), 'textFiles': len(changed)}))
