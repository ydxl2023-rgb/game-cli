"""Seal the shader mechanism delta while proving all earlier deliveries remain byte-identical."""
from pathlib import Path
import hashlib
import json

HERE = Path(__file__).resolve().parent
PRODUCT = HERE.parents[3]


def read(path):
    return json.loads(path.read_text(encoding='utf-8-sig'))


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def main():
    previous = [
        (HERE.parent / 'delivery-manifest.json', '2a177e7e89d545bd4a74cc5cf0fb5be96ff275907d3914567609457285f988b2'),
        (HERE.parent / 'projectile-inputs/delivery-manifest.json', 'a131f7a8e88d22a72eee4ec261c0eb2e684ec594bbe8af4a7b4cb072b48149de'),
        (HERE.parent / 'projectile-animation/delivery-manifest.json', 'a730518ac24f6f16048b32ffc9627a84c1b128ed36267d892c08fe5f33c2f9fc')]
    for path, expected in previous:
        assert digest(path) == expected
        for row in read(path)['files']:
            assert digest(Path(row['source'])) == row['sha256'], row['source']
    routes = read(HERE / 'routes.json')
    materials = read(HERE / 'materials.json')
    streams = read(HERE / 'vertex-streams.json')
    assert len(routes['programs']) == 56 and len(materials['existingProgramRoutes']) == 13
    assert len({row['program'] for row in routes['programs'] + materials['existingProgramRoutes']}) == 69
    assert len({tuple(sorted(row['sourceKeywords'])) for row in routes['programs']}) == 56
    shader_path = HERE / 'SourceBattleProjectileParticle.shader'
    assert digest(shader_path) == routes['shader']['sha256']
    assert shader_path.read_text(encoding='utf-8').count('#pragma multi_compile_local ') == 1
    hlsl = read(HERE / 'hlsl-check.json')
    assert hlsl['stages'] == 112 and hlsl['failed'] == 0
    assert all(not row['messages'] for row in hlsl['results'])
    for row in routes['programs']:
        assert digest(Path(row['source'])) == row['sourceSha256']
        assert digest(Path(row['target'])) == row['targetSha256']
        stages = [stage for stage in hlsl['results'] if stage['program'] == row['program']]
        assert len(stages) == 2 and all(stage['targetSha256'] == row['targetSha256'] for stage in stages)
    assert not [issue for issue in read(HERE / 'code-check.json')['issues'] if issue['severity'] == 'error']
    assert '0 Error(s)' in (HERE / 'compile.log').read_text(encoding='utf-8') or '0 个错误' in (
        HERE / 'compile.log').read_text(encoding='utf-8')
    assert streams['sourceUnityVersions'] == ['2022.3.62f2c1']
    assert streams['targetUnityVersion'] == '2022.3.61f1'
    assert streams['sourceEnum']['targetValuesMatch']
    pngs = {}
    for row in materials['textureImports']:
        for mip in row['mips']:
            path = Path(mip['source'])
            assert digest(path) == mip['sha256']
            pngs[path] = mip
        assert len(row['mips']) == row['sourceMipCount']
    inputs = ['routes.json', 'materials.json', 'vertex-streams.json']
    author = PRODUCT / 'client/Assets/Editor/MiniwowBattleProjectileShaderSetup.cs'
    copy = dict(scope='Minimal native shader mechanism import; sample textures are optional separate operation',
        mandatory=[dict(source=str(path), path=path.relative_to(PRODUCT).as_posix(), sha256=digest(path))
                   for path in [author] + [HERE / name for name in inputs]],
        nativeShaderInstall=routes['shader'], optionalNativeMaterialSamples=dict(materials=56, textures=89,
            decodedMips=len(pngs), pngBytes=sum(path.stat().st_size for path in pngs),
            sourceFiles=[dict(source=str(path), sha256=digest(path), bytes=path.stat().st_size) for path in sorted(pngs)]))
    (HERE / 'copy-request.json').write_text(json.dumps(copy, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
    files = [author] + sorted(path for path in HERE.iterdir() if path.is_file() and path.name != 'delivery-manifest.json')
    files += sorted((HERE / 'programs').glob('*.hlsl')) + sorted(pngs)
    audit = HERE.parent / 'projectile-audit'
    files += [audit / name for name in ['audit.py', 'mechanisms.json', 'summary.json', 'run.log']]
    files += sorted(audit.glob('program-*.glsl'))
    manifest = dict(scope='Exact 56-program common shader mechanisms plus all69 routing; no later chapter particle content',
        previousManifests=[dict(path=str(path), sha256=expected) for path, expected in previous],
        checks=dict(requiredSourcePrograms=69, exactNewPrograms=56, previouslyEquivalentArithmetic=18,
            previouslyMissingCalculationsOrCompositions=38, offlineD3DCompileStages=112,
            offlineD3DCompileErrors=0, offlineD3DCompileWarnings=0, unityAssemblyCompileErrors=0,
            codeErrors=0, reviewedCodeAdvisories=1, sourceParticleRootsAudited=134,
            customStreamConfigurations=4, enabledSourceCustomDataModules=139,
            optionalReviewMaterials=56, optionalSourceTextures=89, originalDecodedMips=len(pngs),
            nativeUnityOperations=False, nativeShaderUtil69Compiled=False, nativeStreamBakeVerified=False,
            gpuAccepted=False, laterChapterNativeParticlesInstalled=0, wholeSystemAccepted=False),
        files=[dict(path=path.relative_to(PRODUCT).as_posix(), source=str(path), sha256=digest(path),
                    bytes=path.stat().st_size) for path in files])
    (HERE / 'delivery-manifest.json').write_text(json.dumps(manifest, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
    print(json.dumps(dict(manifestSha256=digest(HERE / 'delivery-manifest.json'),
                          authorSha256=digest(author), shaderSha256=digest(shader_path), checks=manifest['checks'])))


if __name__ == '__main__':
    main()
