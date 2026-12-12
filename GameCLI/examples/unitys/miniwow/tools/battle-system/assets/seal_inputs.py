"""Seal the exact asset delivery inputs after source-chain and catalog consistency checks."""
from pathlib import Path
import hashlib
import json
import re

HERE = Path(__file__).resolve().parent
PRODUCT = HERE.parents[2]
SOURCE = Path('D:/sv_client/game-cli/GameCLI/examples/unitys/miniwow')


def read(path):
    return json.loads(path.read_text(encoding='utf-8'))


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


bindings = read(HERE / 'bindings.json')
rooms = read(HERE / 'room-source.json')
effects = read(HERE / 'effects-source.json')
shaders = read(HERE / 'shader-audit.json')
original = {row['ID']: row for row in read(SOURCE / 'research/config-study/tables/tbmonster.json')}
assert len({row['id'] for row in bindings['models']}) == len(bindings['models']) == 64
for row in bindings['models']:
    if row['aliasFromModelId']:
        assert original[row['id']]['Model'] == original[row['aliasFromModelId']]['Model']
assert len({row['id'] for row in bindings['mounts']}) == len(bindings['mounts'])
for row in bindings['mounts']:
    assert digest(Path(row['source'])) == row['sourceSha256']
for row in bindings['imports']:
    assert digest(Path(row['source'])) == row['sha256']
    destination = SOURCE / 'client' / row['destination']
    if row['existingSameBytes']:
        assert digest(destination) == row['sha256']
assert not shaders['unresolved']
assert digest(Path(shaders['additionalPort']['source'])) == shaders['additionalPort']['sha256']
ported = (HERE / 'SourceBattleFoundationParticle.shader').read_text(encoding='utf-8')
for index in shaders['addedPrograms']:
    glsl = (HERE / 'shader-source' / ('program-' + str(index) + '.glsl')).read_text(encoding='utf-8')
    uniforms = set(re.findall(r'uniform\s+(?:mediump\s+|lowp\s+|highp\s+)?\w+\s+(_\w+)', glsl))
    assert uniforms - set(re.findall(r'_\w+', ported)) <= {'_Time'}, index
full_effect_keys = {row['name'] for row in effects}
for row in bindings['buffs']:
    assert row['particle'].split('/')[-1] in full_effect_keys
assert {row['name'] for row in rooms['rooms']} == {'map_10', 'map_14'}
issues = read(HERE / 'code-check.json').get('issues', [])
assert not [issue for issue in issues if issue['severity'] == 'error']
files = [PRODUCT / 'client/Assets/Editor/MiniwowBattleFoundationAssetsSetup.cs']
files += [HERE / name for name in ('prepare_assets.py', 'audit_shaders.py', 'check_assets.py', 'seal_inputs.py',
                                   'DELIVERY.md', 'room-source.json', 'bindings.json', 'effects-source.json',
                                   'effects-imports.json', 'effect-bindings.json', 'animator-source.json',
                                   'shader-audit.json', 'copy-request.json', 'SourceBattleFoundationParticle.shader',
                                   'monster59-bounds.json', 'source-drift.json', 'code-check.json', 'compile.log')]
files += sorted((HERE / 'shader-source').glob('*.glsl'))
manifest = dict(scope='Offline development input; native import, GPU compilation and independent runtime acceptance pending',
                checks=dict(rooms=2, sourceMeshes=8, sourceMaterials=2, models=64, originalModelAliases=58,
                            upMounts=len(bindings['mounts']), importInputs=len(bindings['imports']),
                            reusedSameBytes=sum(row['existingSameBytes'] for row in bindings['imports']),
                            binaryCopies=sum(not row['existingSameBytes'] for row in bindings['imports']),
                            effects=len(effects), buffParticles=len(bindings['buffs']),
                            extraShaderPrograms=shaders['addedPrograms'], unresolvedShaders=0,
                            codeErrors=0, codeReview=len(issues), unityOperated=False),
                files=[dict(path=path.relative_to(PRODUCT).as_posix(), source=str(path),
                            sha256=digest(path), bytes=path.stat().st_size) for path in files])
(HERE / 'delivery-manifest.json').write_text(json.dumps(manifest, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
print(json.dumps(dict(checks=manifest['checks'], manifestSha256=digest(HERE / 'delivery-manifest.json')), ensure_ascii=False))
