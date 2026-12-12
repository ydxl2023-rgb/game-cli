"""Freeze actual source renderer streams, custom-data curves, and named target enum equivalence."""
from pathlib import Path
import collections
import hashlib
import json
import sys

HERE = Path(__file__).resolve().parent
SOURCE = Path('D:/sv_client/game-cli/GameCLI/examples/unitys/miniwow')
sys.path.insert(0, str(SOURCE / 'research/python-libs'))
import UnityPy


def read(path):
    return json.loads(path.read_text(encoding='utf-8'))


def main():
    audit = read(HERE.parent / 'projectile-audit/mechanisms.json')
    enum = read(HERE / 'source-stream-enum.json')
    names = {row['value']: row['name'] for row in enum['values']}
    paths = [Path(row['bundle']['path']) for row in audit['roots']]
    paths += [SOURCE / 'research/downloaded-bundles' / name for name in (
        'assets_data_effects_materials_4c548da07963adee33bab49b55095dc8.bundle',
        'assets_data_effects_models_4429e3efcca0bcfa724454acb4c6e38e.bundle',
        'assets_data_effects_textures_3206021219891521a3bb7c8ce3ee37af.bundle')]
    data = [Path(chr(92) * 2 + '?' + chr(92) + str(path.resolve())).read_bytes() for path in paths]
    env = UnityPy.load(*data)
    objects = {(obj.assets_file.name, str(obj.path_id)): obj for obj in env.objects}
    materials = {(row['cab'], row['pathId']): row for row in audit['materials']}
    roots = []
    versions = set()
    for root in audit['roots']:
        original = objects[(root['sourceCab'], root['rootPathId'])]
        versions.add(original.assets_file.unity_version)
        rows = []

        def walk(pointer, parent, first=False):
            transform = pointer.read()
            game_object = transform.m_GameObject.read()
            path = '' if first else (parent + '/' + game_object.m_Name).lstrip('/')
            components = {component.component.type.name: component.component for component in game_object.m_Component}
            if 'ParticleSystemRenderer' in components:
                renderer_pointer = components['ParticleSystemRenderer']
                raw = renderer_pointer.read_typetree()
                custom = components['ParticleSystem'].read_typetree()['CustomDataModule']
                attached = []
                for material in renderer_pointer.read().m_Materials:
                    if not material.path_id:
                        continue
                    material_object = material.deref()
                    source = materials[(material_object.assets_file.name, str(material.path_id))]
                    attached.append(dict(cab=source['cab'], pathId=source['pathId'], programs=source['programs']))
                rows.append(dict(path=path, cab=renderer_pointer.deref().assets_file.name,
                    pathId=str(renderer_pointer.path_id), rawSha256=hashlib.sha256(renderer_pointer.deref().get_raw_data()).hexdigest(),
                    useCustom=raw['m_UseCustomVertexStreams'], sourceValues=raw['m_VertexStreams'],
                    sourceNames=[names[value] for value in raw['m_VertexStreams']],
                    useCustomTrails=raw['m_UseCustomTrailVertexStreams'], sourceTrailValues=raw['m_TrailVertexStreams'],
                    sourceTrailNames=[names[value] for value in raw['m_TrailVertexStreams']],
                    customData=custom if custom['enabled'] else dict(enabled=False), materials=attached))
            for child in transform.m_Children:
                walk(child, path)

        walk(original.read().m_Component[0].component, '', True)
        roots.append(dict(particle=root['particle'], renderers=rows))
    assert versions == {'2022.3.62f2c1'}, versions
    configurations = collections.Counter(tuple(row['sourceNames']) for root in roots for row in root['renderers']
                                        if row['useCustom'])
    result = dict(sourceUnityVersions=sorted(versions), targetUnityVersion='2022.3.61f1',
                  sourceEnum=enum, roots=roots,
                  customConfigurations=[dict(names=list(key), count=value) for key, value in configurations.items()],
                  customDataEnabled=sum(bool(row['customData']['enabled']) for root in roots for row in root['renderers']))
    (HERE / 'vertex-streams.json').write_text(json.dumps(result, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
    print(json.dumps(dict(roots=len(roots), renderers=sum(len(root['renderers']) for root in roots),
                          sourceVersions=result['sourceUnityVersions'], configurations=result['customConfigurations'],
                          customDataEnabled=result['customDataEnabled'])))


if __name__ == '__main__':
    main()
