"""Seal the bounded projectile capability delivery independently from earlier asset packages."""
from pathlib import Path
import hashlib
import json

HERE = Path(__file__).resolve().parent
PRODUCT = HERE.parents[3]
SOURCE = Path('D:/sv_client/game-cli/GameCLI/examples/unitys/miniwow')


def read(path):
    return json.loads(path.read_text(encoding='utf-8'))


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


bindings = read(HERE / 'bindings.json')
imports = read(HERE / 'imports.json')
shader = read(HERE / 'shader-audit.json')
effects = read(HERE / 'effects-source.json')
base = HERE.parent / 'delivery-manifest.json'
assert digest(base) == '2a177e7e89d545bd4a74cc5cf0fb5be96ff275907d3914567609457285f988b2'
for row in read(base)['files']:
    assert digest(Path(row['source'])) == row['sha256'], row['source']
for row in imports['assets']:
    assert digest(Path(row['source'])) == row['sha256']
    destination = SOURCE / 'client' / row['destination']
    if row['existingSameBytes']:
        assert digest(destination) == row['sha256']
trails = []


def walk(node):
    if 'trailRenderer' in node:
        trails.append(node)
    for child in node['children']:
        walk(child)


for node in effects:
    walk(node)
assert len(effects) == 5 and len(trails) == 2
assert sorted(round(node['trailRenderer']['m_Time'], 6) for node in trails) == [0.2, 0.3]
assert shader['selectedPrograms'] == [1] and not shader['unresolved']
assert not read(HERE / 'code-check.json')['issues']
inputs = ['bindings.json', 'imports.json', 'effects-source.json', 'shader-audit.json']
copy = dict(authoringInputs=[dict(source=str(HERE / name), sha256=digest(HERE / name),
                                 destination='tools/battle-system/assets/projectile-inputs/' + name) for name in inputs],
            binaryImports=imports['assets'],
            binaryCopies=[row for row in imports['assets'] if not row['existingSameBytes']])
(HERE / 'copy-request.json').write_text(json.dumps(copy, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
files = [PRODUCT / 'client/Assets/Editor/MiniwowBattleProjectileAssetsSetup.cs']
files += [HERE / name for name in inputs + ['effects-imports.json', 'copy-request.json', 'prepare.py', 'check.py',
                                           'seal.py', 'DELIVERY.md', 'code-check.json', 'compile.log']]
manifest = dict(scope='Original Curve/Scattered visual capability fixture delta; not added chapter content or acceptance',
                baseManifestSha256=digest(base),
                checks=dict(plays=[30044, 8000004, 8000005], sourceParticles=5, nativeIndependentTrails=2,
                            imports=len(imports['assets']), copies=len(copy['binaryCopies']),
                            exactOriginalShaderPrograms=[1], nativeMaterials=len(shader['materials']),
                            codeErrors=0, codeReviews=0, offlineUnityAssemblyCompileErrors=0,
                            formalUnityOperations=False, wholeSystemAccepted=False),
                files=[dict(path=path.relative_to(PRODUCT).as_posix(), source=str(path), sha256=digest(path),
                            bytes=path.stat().st_size) for path in files])
(HERE / 'delivery-manifest.json').write_text(json.dumps(manifest, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
print(json.dumps(dict(checks=manifest['checks'], manifestSha256=digest(HERE / 'delivery-manifest.json'))))
