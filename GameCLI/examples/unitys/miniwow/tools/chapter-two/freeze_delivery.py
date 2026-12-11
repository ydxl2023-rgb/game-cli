"""Freeze product bytes and chapter authoring inputs without touching the user's working changes."""
import argparse
import datetime
import hashlib
import json
from pathlib import Path
import urllib.request

ROOT = Path(__file__).resolve().parents[2]
parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument('output', type=Path)
args = parser.parse_args()
identity = json.loads((ROOT / 'client/ProjectSettings/GameCLIProject.json').read_text(encoding='utf-8-sig'))
with urllib.request.urlopen('http://localhost:18091/api/studio/projects/' + identity['projectId'] + '/unity-binding',
                            timeout=20) as response:
    binding = json.load(response)
assert binding['status'] == 'verified'
assert Path(binding['path']).resolve() == (ROOT / 'client').resolve()
assert all(binding[key] == identity[key] for key in ['projectId', 'unityProjectId'])
files = set()
for folder in ['client/Assets', 'client/LocalPackages', 'client/Packages', 'client/ProjectSettings']:
    for path in (ROOT / folder).rglob('*'):
        if path.is_file() and not any(part in {'.git', '.svn', 'node_modules', 'bin', 'obj', '__pycache__'}
                                      for part in path.relative_to(ROOT / folder).parts):
            files.add(path)
files.update((ROOT / 'config').glob('*.xlsx'))
for folder in ['tools/chapter-two', 'tools/recruit', 'tools/hospital-ui', 'tools/task-config', 'tools/town']:
    files.update(path for path in (ROOT / folder).iterdir()
                 if path.is_file() and path.suffix in {'.py', '.mjs', '.ps1'})
for name in ['UIRecruitCall.json', 'UIRecruitCall.materials.json', 'UIRecruitWhistle.json',
             'UIRecruitWhistle.materials.json', 'imports.json', 'whistle-imports.json', 'whistle-source.json',
             'source-controller-states.json', 'configuration-source.json', 'calling-source.json', 'calling-imports.json']:
    files.add(ROOT / 'tools/chapter-two' / name)
for name in ['tbhero', 'tbherostar', 'tbitem', 'tbglobal', 'tbtask', 'tbbattle']:
    files.add(ROOT / 'research/config-study/tables' / (name + '.json'))
for row in json.loads((ROOT / 'tools/chapter-two/imports.json').read_text(encoding='utf8')):
    files.add(ROOT / row['source'])
for name in ['UIRecruitCall', 'UIRecruitWhistle']:
    for row in json.loads((ROOT / 'tools/chapter-two' / (name + '.materials.json')).read_text(encoding='utf8'))['assets']:
        files.add(Path(row['file']))
files.update(ROOT / name for name in ['tools/opening/audit_original_ui.py', 'tools/prebattle-fidelity/collect-effects.py',
                                     'tools/first-battle/fidelity/exact/decode_ui.py',
                                     'research/chapter-two-original/calling/body-icon-provenance.json',
                                     'research/chapter-two-original/calling/fgui-calling.json',
                                     'research/chapter-two-original/calling/bundle-downloads.json',
                                     'research/chapter-two-original/calling/effect-inventory.json',
                                     'research/chapter-two-original/calling/mechanism-evidence.json'])
files.update((ROOT / 'research/chapter-two-original/calling/dependencies').glob('Mesh_Cylinder001_*.obj'))
rows = [{'path': path.relative_to(ROOT).as_posix(), 'bytes': path.stat().st_size,
         'sha256': hashlib.sha256(path.read_bytes()).hexdigest()} for path in sorted(files)]
manifest = {'schemaVersion': 1, 'frozenUtc': datetime.datetime.now(datetime.timezone.utc).isoformat(),
            'identity': identity, 'binding': binding,
            'scope': 'MW-026 chapter two through effective 101002 assembly and chapter-three 60321 entry; chapter-one compatibility.',
            'exclusions': ['Library/Temp/Logs/UserSettings and mutable acceptance reports',
                           'Package build caches and acceptance observer assemblies',
                           'MW-027 implementation, general summon-server/upgrade rules, commit/push/publication'],
            'files': rows}
raw = (json.dumps(manifest, ensure_ascii=False, indent=2) + '\n').encode('utf8')
args.output.parent.mkdir(parents=True, exist_ok=True)
with args.output.open('xb') as stream:
    stream.write(raw)
print(json.dumps({'manifest': str(args.output.resolve()), 'files': len(rows),
                  'sha256': hashlib.sha256(raw).hexdigest()}))
