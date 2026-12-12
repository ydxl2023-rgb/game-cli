"""Record reviewed source operations separately from future native chapter content."""
from pathlib import Path
import collections
import hashlib
import json

HERE = Path(__file__).resolve().parent
SOURCE = Path('D:/sv_client/game-cli/GameCLI/examples/unitys/miniwow')


def read(path):
    return json.loads(path.read_text(encoding='utf-8'))


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def clip_summary(materials, raw=False):
    selected = [row for row in materials if 'UISTENCILCUT' in (
        row['keywords'] if raw else row['raw']['m_ValidKeywords'])]
    effects = sorted({consumer['effect'] for row in selected for consumer in row['consumers']})
    defaults = collections.Counter(tuple(dict(row['raw']['m_SavedProperties']['m_Colors'])['_ClipBox'][key]
                                         for key in ['r', 'g', 'b', 'a']) for row in selected)
    return dict(materials=len(selected), effects=len(effects), effectKeys=effects,
                boxDefaults=[dict(value=list(key), count=value) for key, value in defaults.items()])


def main():
    routes = read(HERE / 'routes.json')
    audit = read(HERE.parent / 'projectile-audit/mechanisms.json')
    old = {19, 24, 89, 148, 149, 159, 184}
    foundation = {10, 38, 40, 146, 150, 155, 177, 178, 179, 186, 189}
    definitions = {
        'maskUvClamp': dict(programs=[27, 102, 128], operation='Clamp first mask UV before sampling _Tex2.'),
        'maskUvRotation': dict(programs=[110, 112, 121, 128, 129, 163],
            operation='Rotate original UV about .5 using _MaskRotate.x degrees and _Time.y * _MaskRotate.y before _Tex2_ST.'),
        'maskUvScroll': dict(programs=[43, 58, 164], operation='Add frac(_Time.yy * _Ani2.zw) to first mask UV.'),
        'secondMaskUvScroll': dict(programs=[196], operation='Add frac(_Time.yy * _Ani3.zw) to second mask UV.'),
        'maskRgbMultiplication': dict(programs=[164, 165],
            operation='Multiply RGB by _Tex2.rgb * _AddColor2.rgb; alpha uses mask alpha for164, mask red for165.'),
        'twoMaskChannelComposition': dict(programs=[128, 185, 192],
            operation='128 uses first red/second red;185 and192 use first alpha/second alpha. Existing Foundation fixes red/alpha.'),
        'noiseAlphaChannel': dict(programs=[50, 98, 188, 194],
            operation='UVNOISEONE without UVNOISECHANNEL samples noise alpha; existing ports sample red.'),
        'noiseAuxiliaryUv': dict(programs=[16, 41, 50, 57, 61, 71],
            operation='Without IGNOREMASKNOISE, the same scalar X displacement also affects present mask/dissolve UV.'),
        'customStreamDissolve': dict(programs=[48, 50, 53, 55, 56, 57, 58, 59, 61, 62, 64, 71, 108, 181, 182],
            operation='DISSOLVECOLORCUSTOM consumes original TEXCOORD1.y + _Amount; base alpha includes vertex alpha.'),
        'dissolveUvScroll': dict(programs=[59, 61, 62, 181, 182],
            operation='Add frac(_Time.yy * _DisAni1.zw) to dissolve UV in the fragment stage.'),
        'dissolveUvRotation': dict(programs=[71], operation='Rotate source UV using _DisRotate before _DissolveSrc_ST.'),
        'twoDissolveSamples': dict(programs=[64],
            operation='Average two source red/alpha-selected samples from _DissolveSrc and _DissolveSrc2 before threshold.'),
        'mainRotationAndScrollComposition': dict(programs=[98, 192, 193, 194, 195, 196],
            operation='One existing port rotates; the other scrolls. No existing port composes both before sampling.'),
        'mainScrollAndAlphaMaskComposition': dict(programs=[11, 16, 112],
            operation='Existing ports do not combine this complete program with first mask alpha and main UV scrolling.'),
        'rotationAndDissolveComposition': dict(programs=[108],
            operation='Existing rotation and dissolve occur in different ports; exact source program composes both.'),
        'vertexAlphaDissolveAndAlphaMaskComposition': dict(programs=[69, 129],
            operation='Source COLORALPHADISSOLVE uses vertex alpha as amount and consumes first mask alpha.'),
    }
    programs = []
    for row in routes['programs']:
        program = row['program']
        gaps = [name for name, definition in definitions.items() if program in definition['programs']]
        assert bool(gaps) == (program not in old | foundation), (program, gaps)
        source = Path(row['source']).read_text(encoding='utf-8').splitlines()
        uniforms = [uniform['name'] for uniform in row['uniforms']]
        programs.append(dict(program=program, originalKeywords=row['sourceKeywords'],
            previousStatus='same arithmetic available; exact route/content not previously installed' if not gaps
            else 'missing primitive or required composition',
            previousPortCandidate='SourceBattleParticle' if program in old else
            'SourceBattleFoundationParticle' if program in foundation else None,
            missingBeforeThisDelta=gaps, source=row['source'], sourceSha256=row['sourceSha256'],
            sourceUniformLines={uniform: [index + 1 for index, line in enumerate(source)
                                         if uniform in line and line.strip().startswith('uniform')]
                                for uniform in uniforms},
            target=row['target'], targetSha256=row['targetSha256'], targetFunctions=['SourceVert', 'SourceFrag'],
            targetKeyword=row['keyword'], uniformAndStreamMapping=row['uniforms'], vertexInputs=row['vertexInputs'],
            materials=row['materials'], implementedInThisDelta=True,
            nativeUnityCompiled=False, nativeContentInstalled=False, gpuAccepted=False))
    references = [SOURCE / 'research/code-study/managed/decompiled/HotUpdate' / name for name in (
        'Battle/ParticleObject.cs', 'Battle/BattleScene.cs', 'Dungeon/GroupBattleController.cs',
        'Battle/NormalBullet.cs', 'Battle/CurveBullet.cs', 'Battle/ScatteredBullet.cs')]
    result = dict(scope='Actual original 160-play content versus common mechanism difference; no later native content installation',
        sourceAuditSha256=digest(HERE.parent / 'projectile-audit/mechanisms.json'),
        originalSummary=audit['summary'], previousEquivalentArithmeticPrograms=sorted(old | foundation),
        previousShaderGapPrograms=sorted(row['program'] for row in programs if row['missingBeforeThisDelta']),
        featureDefinitions=definitions, programs=programs,
        sourceMethods=[dict(path=str(path), sha256=digest(path)) for path in references],
        clipping=dict(foundation24=clip_summary(read(HERE.parent / 'shader-audit.json')['materials']),
                      projectile5=clip_summary(read(HERE.parent / 'projectile-inputs/shader-audit.json')['materials']),
                      missing134=clip_summary(audit['materials'], True),
                      sourceFormula='box=(-centerX/halfWidth,-centerY/halfHeight,1/halfWidth,1/halfHeight); zero extent gives Vector4.zero',
                      shaderFormula='clipXY=worldXY*box.zw+box.xy; alpha*=max(abs(clipX),abs(clipY))<=1',
                      zeroBoxPassesAll=True, sourceRuntimeWrites='BattleScene.CreateParticle -> ParticleObject.Clip(GetClipRect())',
                      targetDifference='Each lane uses its own camera RenderTexture; default zero box remains unchanged. R must verify viewport containment and cross-lane camera isolation; no visual equivalence is claimed from compilation.'),
        timing=dict(shaderTime='Original global _Time, unchanged', trailTime='Original TrailRenderer.time, unchanged',
                    sourceSpeed='Particle simulationSpeed, root Animator speed and Spine timeScale only',
                    scatterScale='Original does not multiply by parent direction; preserve1',
                    normalCurveScale='Original multiplies by parent direction'),
        nativeValidationPending=['69 actual ShaderUtil combinations', '4 native particle stream mesh-bake configurations',
                                 '4 original native Animator SampleAnimation comparisons',
                                 'source review plus GPU/viewport/visual checks by independent R'])
    (HERE / 'mechanism-difference.json').write_text(json.dumps(result, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
    print(json.dumps(dict(equivalentArithmetic=len(old | foundation), actualMissingShaderCapabilities=56-len(old | foundation),
                          newExactPorts=len(programs), clipCounts={name: result['clipping'][name]['materials']
                          for name in ['foundation24', 'projectile5', 'missing134']})))


if __name__ == '__main__':
    main()
