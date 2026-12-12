"""Prepare one exact original material per new program for isolated shader review, without particle content."""
from pathlib import Path
import hashlib
import json
import sys

HERE = Path(__file__).resolve().parent
SOURCE = Path('D:/sv_client/game-cli/GameCLI/examples/unitys/miniwow')
sys.path.insert(0, str(SOURCE / 'research/python-libs'))
import UnityPy
from UnityPy.export.Texture2DConverter import parse_image_data


def read(path):
    return json.loads(path.read_text(encoding='utf-8'))


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def main():
    routes = read(HERE / 'routes.json')
    audit = read(HERE.parent / 'projectile-audit/mechanisms.json')
    bundle_paths = [SOURCE / 'research/downloaded-bundles' / name for name in (
        'assets_data_effects_materials_4c548da07963adee33bab49b55095dc8.bundle',
        'assets_data_effects_textures_3206021219891521a3bb7c8ce3ee37af.bundle')]
    environment = UnityPy.load(*[path.read_bytes() for path in bundle_paths])
    objects = {(obj.assets_file.name, str(obj.path_id)): obj for obj in environment.objects}
    originals = {(row['cab'], row['pathId']): row for row in audit['materials']}
    texture_directory = HERE / 'textures'
    texture_directory.mkdir(exist_ok=True)
    textures, materials = {}, []
    for row in routes['programs']:
        selected = row['materials'][0]
        original = originals[(selected['cab'], selected['pathId'])]
        obj = objects[(selected['cab'], selected['pathId'])]
        assert hashlib.sha256(obj.get_raw_data()).hexdigest() == original['rawSha256']
        bindings = {}
        for key, value in obj.read().m_SavedProperties.m_TexEnvs:
            if not value.m_Texture.path_id:
                continue
            pointer = value.m_Texture.deref()
            identity = pointer.assets_file.name + ':' + str(pointer.path_id)
            if identity not in textures:
                texture = pointer.read()
                raw = pointer.read_typetree()
                filename = str(pointer.path_id) + '.png'
                output = texture_directory / filename
                texture.image.save(output)
                encoded = texture.get_image_data()
                assert raw['m_TextureFormat'] == 51
                offset = 0
                mips = []
                for level in range(raw['m_MipCount']):
                    width, height = max(1, raw['m_Width'] >> level), max(1, raw['m_Height'] >> level)
                    count = ((width + 7) // 8) * ((height + 7) // 8) * 16
                    image = parse_image_data(encoded[offset:offset + count], width, height, raw['m_TextureFormat'],
                                             pointer.version, pointer.platform)
                    path = output if level == 0 else texture_directory / (str(pointer.path_id) + '-mip' + str(level) + '.png')
                    image.save(path)
                    mips.append(dict(level=level, source=str(path), sha256=digest(path), bytes=path.stat().st_size,
                                     width=width, height=height, sourceByteOffset=offset, sourceBytes=count,
                                     decodedRgbaSha256=hashlib.sha256(image.convert('RGBA').tobytes()).hexdigest()))
                    offset += count
                assert offset == len(encoded), (texture.m_Name, offset, len(encoded))
                textures[identity] = dict(source=str(output), sha256=digest(output), bytes=output.stat().st_size,
                    cab=pointer.assets_file.name, pathId=str(pointer.path_id), originalName=texture.m_Name,
                    sourceRawSha256=hashlib.sha256(pointer.get_raw_data()).hexdigest(),
                    sourceColorSpace=raw['m_ColorSpace'], sourceSettings=raw['m_TextureSettings'],
                    width=raw['m_Width'], height=raw['m_Height'], sourceFormat=raw['m_TextureFormat'],
                    sourceMipCount=raw['m_MipCount'],
                    mips=mips,
                    destination='Assets/Data/Widgets/Battle/ShaderSamples/Textures/' + str(pointer.path_id) + '.asset')
            bindings[key] = textures[identity]['destination']
        materials.append(dict(program=row['program'], keyword=row['keyword'], name=original['name'],
                              cab=original['cab'], pathId=original['pathId'], rawSha256=original['rawSha256'],
                              raw=original['raw'], textures=bindings,
                              destination='Assets/Data/Widgets/Battle/ShaderSamples/Program'
                              + str(row['program']) + '.mat'))
    existing = []
    legacy = {1, 2, 7, 20, 23, 95, 145}
    foundation = {4, 35, 36, 66, 152, 158, 180}
    for program in audit['summary']['originalUberPrograms']:
        if program not in legacy | foundation:
            continue
        material = next(row for row in audit['materials'] if program in row['programs'])
        existing.append(dict(program=program, keywords=material['keywords'],
                             shader='Miniwow/SourceBattleParticle' if program in legacy
                             else 'Miniwow/SourceBattleFoundationParticle'))
    result = dict(scope='Isolated exact original shader review materials only; no particle/model/chapter installation',
                  sourceAuditSha256=digest(HERE.parent / 'projectile-audit/mechanisms.json'),
                  sharedBundles=[dict(source=str(path), sha256=digest(path)) for path in bundle_paths],
                  existingProgramRoutes=existing, representatives=materials, textureImports=list(textures.values()))
    (HERE / 'materials.json').write_text(json.dumps(result, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
    print(json.dumps(dict(materials=len(materials), textures=len(textures),
                          bytes=sum(row['bytes'] for row in textures.values()),
                          colorSpaces=sorted({row['sourceColorSpace'] for row in textures.values()}))))


if __name__ == '__main__':
    main()
