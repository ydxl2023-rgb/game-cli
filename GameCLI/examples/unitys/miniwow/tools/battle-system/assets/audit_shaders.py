"""Match selected effect materials to original shader programs and preserve exact consumer identities."""
from pathlib import Path
import hashlib
import json
import sys

HERE = Path(__file__).resolve().parent
SOURCE = Path('D:/sv_client/game-cli/GameCLI/examples/unitys/miniwow')
sys.path.insert(0, str(SOURCE / 'research/python-libs'))
import UnityPy
import lz4.block
from UnityPy.export.ShaderConverter import ShaderProgram
from UnityPy.streams import EndianBinaryReader


def read(path):
    return json.loads(path.read_text(encoding='utf-8'))


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def main():
    bundles = [Path(row['path']) for row in read(HERE / 'effects-imports.json')['bundles']]
    environment = UnityPy.load(*map(str, bundles))
    material_objects = [obj for obj in environment.objects if obj.type.name == 'Material']
    selected = {}

    def walk(node, root, path):
        path += '/' + node['name']
        if 'material' in node:
            material = node['material']
            key = material['m_Name']
            row = selected.setdefault(key, dict(name=key, raw=material, textures=node.get('textures', {}), consumers=[]))
            assert row['raw'] == material, key
            row['consumers'].append(dict(effect=root, path=path, renderer=node.get('renderer')))
        if 'trail' in node:
            walk(dict(name='@trail', **node['trail']), root, path)
        for child in node.get('children', []):
            walk(child, root, path)

    for root in read(HERE / 'effects-source.json'):
        walk(root, root['name'], '')
    source_path = SOURCE / 'extracted-resources/assets/data/shaders/fxshader.shader.json'
    shader = read(source_path)
    binary = lz4.block.decompress(bytes(shader['compressedBlob']), uncompressed_size=shader['decompressedLengths'][0][0])
    program = ShaderProgram(EndianBinaryReader(binary, endian='<'), (2022, 3, 61, 1))
    out = HERE / 'shader-source'
    out.mkdir(exist_ok=True)
    sampler_settings = {}
    for row in selected.values():
        matches = [obj for obj in material_objects if json.loads(json.dumps(obj.read_typetree())) == row['raw']]
        assert len(matches) == 1, (row['name'], len(matches))
        obj = matches[0]
        pointer = row['raw']['m_Shader']
        cab = str(obj.assets_file.externals[pointer['m_FileID'] - 1].path) if pointer['m_FileID'] else obj.assets_file.name
        row['identity'] = dict(cab=obj.assets_file.name, pathId=str(obj.path_id), shaderCab=cab,
                               shaderPathId=str(pointer['m_PathID']), rawSha256=hashlib.sha256(obj.get_raw_data()).hexdigest())
        row['programs'] = [index for index, value in enumerate(program.m_SubPrograms)
                           if set(value.m_Keywords) == set(row['raw']['m_ValidKeywords'])
                           and bytes(value.m_ProgramCode).startswith(b'#ifdef VERTEX')]
        row['shaderKnownUber'] = pointer['m_PathID'] == 6343347784163577601
        row['nativeShader'] = None
        if not row['shaderKnownUber']:
            shaders = [value for value in environment.objects
                       if value.type.name == 'Shader' and value.path_id == pointer['m_PathID']]
            shaders = [value for value in shaders if value.assets_file.name == cab]
            assert shaders and len({hashlib.sha256(value.get_raw_data()).hexdigest() for value in shaders}) == 1
            row['nativeShader'] = shaders[0].read_typetree()['m_ParsedForm']['m_Name']
            assert row['nativeShader'] == 'Particles/Standard Unlit'
        for key, texenv in obj.read().m_SavedProperties.m_TexEnvs:
            if not texenv.m_Texture.path_id or key not in row['textures']:
                continue
            texture = texenv.m_Texture.read_typetree()
            destination = row['textures'][key]
            settings = texture['m_TextureSettings']
            assert sampler_settings.setdefault(destination, settings) == settings
        for index in row['programs']:
            (out / ('program-' + str(index) + '.glsl')).write_bytes(bytes(program.m_SubPrograms[index].m_ProgramCode))
    used = sorted({index for row in selected.values() for index in row['programs'] if row['shaderKnownUber']})
    report = dict(source=str(source_path), sourceSha256=digest(source_path), shaderName=shader['m_ParsedForm']['m_Name'],
                  selectedPrograms=used, addedPrograms=sorted(set(used) - {1, 2, 7, 20, 23, 95, 145}),
                  materials=list(selected.values()), samplers=[dict(destination=key, settings=value)
                                                               for key, value in sampler_settings.items()],
                  unresolved=[row['name'] for row in selected.values()
                              if row['shaderKnownUber'] and not row['programs'] or not row['shaderKnownUber'] and not row['nativeShader']],
                  additionalPort=dict(source=str(HERE / 'SourceBattleFoundationParticle.shader'),
                                      sha256=digest(HERE / 'SourceBattleFoundationParticle.shader'),
                                      destination='Assets/Data/Widgets/Battle/SourceBattleFoundationParticle.shader'))
    (HERE / 'shader-audit.json').write_text(json.dumps(report, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
    print(json.dumps({key: report[key] for key in ('selectedPrograms', 'addedPrograms', 'unresolved')}, ensure_ascii=False))
    print(json.dumps([dict(name=row['name'], shader=row['identity']['shaderPathId'], programs=row['programs'])
                      for row in selected.values() if not row['shaderKnownUber'] or set(row['programs']) - {1,2,7,20,23,95,145}], ensure_ascii=False))


if __name__ == '__main__':
    main()
