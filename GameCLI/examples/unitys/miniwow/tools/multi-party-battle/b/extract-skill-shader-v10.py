"""Recover exact original active skill shader variants using the established decoder."""
from pathlib import Path
import sys, json, hashlib, re
ROOT = Path(__file__).resolve().parents[3]
sys.path.insert(0, str(ROOT / 'research/python-libs'))
import lz4.block
from UnityPy.export.ShaderConverter import ShaderProgram
from UnityPy.streams import EndianBinaryReader
import UnityPy
SOURCE = ROOT / 'extracted-resources/assets/data/shaders/fxshader.shader.json'
OUT = Path(__file__).with_name('source-skill-shader-v10')
OUT.mkdir(exist_ok=True)
source = json.loads(SOURCE.read_text(encoding='utf-8'))
binary = lz4.block.decompress(bytes(source['compressedBlob']), uncompressed_size=source['decompressedLengths'][0][0])
program = ShaderProgram(EndianBinaryReader(binary, endian='<'), (2022, 3, 61, 1))
materials = {}
def walk(node, effect, trail):
    trail = trail + '/' + node['name']
    if 'material' in node:
        mat = node['material']
        key = mat['m_Name']
        row = materials.setdefault(key, {'name': key, 'shader': mat['m_Shader'], 'keywords': mat['m_ValidKeywords'], 'source': mat, 'textures': node.get('textures', {}), 'consumers': []})
        assert row['source'] == mat, key
        row['consumers'].append({'effect': effect, 'node': trail, 'renderer': node.get('renderer'), 'particles': node.get('particles')})
    if 'trail' in node:
        walk({'name': '@trail', **node['trail']}, effect, trail)
    for child in node.get('children', []): walk(child, effect, trail)
for name in ('extra-effects-source.json','extra-effects-02-source.json','extra-effects-03-source.json'):
    for effect in json.loads((ROOT / 'tools/multi-party-battle' / name).read_text(encoding='utf-8')):
        walk(effect, effect['name'], '')
selected = set()
bundle = ROOT / 'research/downloaded-bundles/assets_data_effects_materials_4c548da07963adee33bab49b55095dc8.bundle'
environment = UnityPy.load(str(bundle))
texture_bundle = ROOT / 'research/downloaded-bundles/assets_data_effects_textures_3206021219891521a3bb7c8ce3ee37af.bundle'
texture_environment = UnityPy.load(str(texture_bundle))
texture_objects = {(obj.assets_file.name, obj.path_id): obj for obj in texture_environment.objects if obj.type.name == 'Texture2D'}
objects = {}
for obj in environment.objects:
    if obj.type.name == 'Material':
        data = json.loads(json.dumps(obj.read_typetree()))
        objects.setdefault(data['m_Name'], []).append((obj, data))
for row in materials.values():
    matches = [(obj, data) for obj, data in objects[row['name']] if data == row['source']]
    assert len(matches) == 1, row['name']
    obj, _ = matches[0]
    shader = row['shader']
    external = obj.assets_file.externals[shader['m_FileID'] - 1]
    row['identity'] = {'bundle': str(bundle.relative_to(ROOT)), 'bundleSha256': hashlib.sha256(bundle.read_bytes()).hexdigest(), 'cab': obj.assets_file.name, 'materialPathId': str(obj.path_id), 'shaderCab': str(external.path), 'shaderPathId': str(shader['m_PathID'])}
    row['textureIdentities'] = []
    for prop, tex in row['source']['m_SavedProperties']['m_TexEnvs']:
        ptr = tex['m_Texture']
        if not ptr['m_PathID']: continue
        cab = (str(obj.assets_file.externals[ptr['m_FileID'] - 1].path).split('/')[-1]
               if ptr['m_FileID'] else obj.assets_file.name)
        if cab == 'unity_builtin_extra':
            assert prop not in row['textures']
            row['textureIdentities'].append({'property': prop, 'cab': cab, 'pathId': str(ptr['m_PathID']), 'builtin': True})
            continue
        image = texture_objects.get((cab, ptr['m_PathID'])) or obj.assets_file.objects[ptr['m_PathID']]
        image_data = image.read_typetree()
        row['textureIdentities'].append({'property': prop, 'cab': cab, 'pathId': str(ptr['m_PathID']), 'name': image_data['m_Name'], 'settings': image_data['m_TextureSettings'], 'destination': row['textures'][prop]})
    row['programs'] = [i for i, p in enumerate(program.m_SubPrograms) if set(p.m_Keywords) == set(row['keywords']) and bytes(p.m_ProgramCode).startswith(b'#ifdef VERTEX')]
    selected.update(row['programs'])
for i in sorted(selected): (OUT / f'program-{i}.glsl').write_bytes(bytes(program.m_SubPrograms[i].m_ProgramCode))
report = {'source': str(SOURCE.relative_to(ROOT)), 'sourceSha256': hashlib.sha256(SOURCE.read_bytes()).hexdigest(), 'shaderName': source['m_ParsedForm']['m_Name'], 'totalPrograms': len(program.m_SubPrograms), 'selectedPrograms': sorted(selected), 'materials': list(materials.values()), 'renderState': source['m_ParsedForm']['m_SubShaders'][0]['m_Passes'][0]['m_State'], 'textureBundleSha256': hashlib.sha256(texture_bundle.read_bytes()).hexdigest()}
(OUT / 'index.json').write_text(json.dumps(report, indent=2), encoding='utf-8')
samplers = {}
for row in materials.values():
    for texture in row['textureIdentities']:
        if 'settings' not in texture: continue
        previous = samplers.setdefault(texture['destination'], texture['settings'])
        assert previous == texture['settings'], texture
(OUT / 'samplers.json').write_text(json.dumps([{'destination': key, 'settings': value} for key, value in sorted(samplers.items())], indent=2), encoding='utf-8')
print(json.dumps([{'name': r['name'], 'keywords': r['keywords'], 'programs': r['programs'], 'textures': r['textures'], 'consumers': len(r['consumers'])} for r in materials.values()], indent=2))
