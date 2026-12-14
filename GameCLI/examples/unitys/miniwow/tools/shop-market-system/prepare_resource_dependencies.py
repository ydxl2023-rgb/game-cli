"""Stage the original arrival particles, click sound and reusable resource contracts."""
import hashlib
import json
from pathlib import Path
import subprocess
import sys

ROOT = Path(__file__).resolve().parents[2]
HERE = Path(__file__).resolve().parent
WORK = ROOT / 'client/Library/GameCLI/ShopMarket/resources'
sys.path.insert(0, str(ROOT / 'research/python-libs'))
import UnityPy


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def main():
    staged = WORK / 'staging/client'
    effect_imports = json.loads((HERE / 'resources/arrival-effect-imports.json').read_bytes())
    textures = []
    bundle = next((ROOT / 'research/downloaded-bundles').glob('assets_data_effects_textures_*.bundle'))
    environment = UnityPy.load(str(bundle))
    for row in effect_imports['assets']:
        texture = next(obj.read_typetree() for obj in environment.objects
                       if str(obj.path_id) == row['path_id'] and obj.assets_file.name == row['source_file'])
        source = staged / row['destination']
        assert digest(source) == row['sha256']
        textures.append(dict(source=str(source), path=row['destination'], sha256=row['sha256'],
            sourceFile=row['source_file'], pathId=row['path_id'], settings=texture['m_TextureSettings'],
            mipmaps=texture['m_MipCount'] > 1))
    sound = ROOT / 'extracted-resources/assets/data/audios/sound/ui_short.0.m4a'
    audio_path = 'Assets/Data/Widgets/Shop/Resources/Sounds/ui_short.wav'
    output = staged / audio_path
    output.parent.mkdir(parents=True, exist_ok=True)
    ffmpeg = ROOT.parents[2] / '.codex/skills/analyze-video/bin/ffmpeg.exe'
    subprocess.run([str(ffmpeg), '-hide_banner', '-loglevel', 'error', '-y', '-i', str(sound),
                    '-c:a', 'pcm_s16le', str(output)], check=True)
    audio = dict(source=str(output), path=audio_path, sha256=digest(output),
                 original=sound.relative_to(ROOT).as_posix(), originalSha256=digest(sound),
                 difference='AAC source decoded to lossless PCM WAV for Unity; no new sound content.')
    font_source = ROOT / 'tools/first-battle/fidelity/battle-text-source/source.json'
    font = next(row for row in json.loads(font_source.read_bytes())['fonts'] if row['name'] == 'BattleFont')
    (HERE / 'resources/bitmap-font.json').write_text(json.dumps(font, ensure_ascii=False, indent=2)+'\n', encoding='utf8')
    paths = ['Assets/Data/Widgets/Shop/Spine/Skeleton.asset',
             'Assets/Data/Widgets/Shop/Spine/Atlas.asset',
             'Assets/Data/Widgets/Shop/Spine/Interior.mat',
             'Assets/Data/Scenes/Town/Spine/role_01/Skeleton.asset',
             'Assets/Data/Scenes/Town/Spine/role_01/Atlas.asset',
             'Assets/Data/Widgets/Common/Fonts/BattleFont.atlas.png',
             'Assets/Data/Widgets/Common/Fonts/hanyijingkai.ttf',
             'Assets/Data/Widgets/Common/Fonts/fangzhenglanting.ttf',
             'Assets/Data/Widgets/Common/Micros/BuildingUpgradeEffects/e_ui_shangdian_shengji_1.prefab',
             'Assets/Data/Widgets/Common/Micros/BuildingUpgradeEffects/e_ui_shangdian_shengji_2.prefab',
             'Assets/Data/Widgets/Battle/SourceBattleParticle.shader']
    reused = [dict(path=path, sha256=digest(ROOT / 'client' / path)) for path in paths]
    effects = json.loads((HERE / 'resources/arrival-effect-source.json').read_bytes())
    materials = []

    def walk(row):
        if 'material' in row:
            material = row['material']
            assert material['m_ValidKeywords'] == ['_MASKCOUNT_NONE', '_RIMLIGHT_NONE']
            materials.append(dict(node=row['name'], name=material['m_Name'], program=1,
                originalShaderPathId=str(material['m_Shader']['m_PathID']),
                streams=row['renderer']['m_VertexStreams']))
        for child in row['children']:
            walk(child)

    for effect in effects:
        walk(effect)
    shader = ROOT / 'tools/multi-party-battle/b/source-skill-shader-v10/program-1.glsl'
    result = dict(textures=textures, audio=audio, reused=reused, materials=materials,
        effectSource='tools/shop-market-system/resources/arrival-effect-source.json',
        effectSourceSha256=digest(HERE / 'resources/arrival-effect-source.json'),
        shaderProgram=shader.relative_to(ROOT).as_posix(), shaderProgramSha256=digest(shader),
        shaderDifference='Reuse the installed exact UberParticle program 1 port; inactive serialized '
        'soft-particle flags do not imply a depth sampler in this selected original program.',
        bitmapFont=dict(path='tools/shop-market-system/resources/bitmap-font.json',
            atlas='Assets/Data/Widgets/Common/Fonts/BattleFont.atlas.png', glyphs=len(font['glyphs'])))
    (HERE / 'resources/dependencies.json').write_text(json.dumps(result, ensure_ascii=False, indent=2)+'\n', encoding='utf8')
    print(json.dumps(dict(textures=len(textures), materials=len(materials), reused=len(reused), audio=audio_path)))


if __name__ == '__main__':
    main()
