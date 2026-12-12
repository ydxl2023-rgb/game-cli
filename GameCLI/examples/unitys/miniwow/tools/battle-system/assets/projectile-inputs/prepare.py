"""Prepare only Curve30044 and source Scattered8000004/5 assets in a separate offline delta."""
from pathlib import Path
import importlib.util
import hashlib
import json
import sys

HERE = Path(__file__).resolve().parent
SOURCE = Path('D:/sv_client/game-cli/GameCLI/examples/unitys/miniwow')
sys.path.insert(0, str(SOURCE / 'research/python-libs'))
import UnityPy


def read(path):
    return json.loads(path.read_text(encoding='utf-8'))


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def module(name, path):
    spec = importlib.util.spec_from_file_location(name, path)
    value = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(value)
    return value


def write(name, data):
    (HERE / name).write_text(json.dumps(data, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')


def main():
    table = SOURCE / 'research/config-study/tables/tbskillplay.json'
    plays = {row['ID']: row for row in read(table)}
    selected = [plays[key] for key in (30044, 8000004, 8000005)]
    names = set()
    for row in selected[1:]:
        names.update(particle['Name'] for particle in row['Particles'] if particle['Name'])
        names.add(row['HitParticle']['Name'])
        names.add(row['BulletParam']['Particle'])
    recovery = HERE.parent / 'projectile-r'
    tool = module('projectile_recovery', SOURCE / 'tools/prebattle-fidelity/recover-assets.py')
    tool.ROOT = Path('\\\\?\\' + str(recovery))
    sys.argv = ['recover-assets.py', '--manifest',
                str(SOURCE / 'research/chapter-two-original/DefaultPackage_106.202611191278.bytes'),
                '--base-url', 'https://res-xqsccc.hy11g.com/WeChat_106_Release',
                *['assets_data_effects_prefabs_' + key.replace('/', '_') + '.bundle' for key in sorted(names)]]
    load = UnityPy.load
    # UnityPy's filename detector skips Windows extended-length names; byte input uses the same decoder.
    UnityPy.load = lambda *paths: load(*[Path(path).read_bytes() for path in paths])
    try:
        tool.main()
    finally:
        UnityPy.load = load
    collector = SOURCE / 'tools/prebattle-fidelity/collect-effects.py'
    collector_code = collector.read_text(encoding='utf-8').replace(
        'path=path.relative_to(ROOT).as_posix(), sha256=hashlib.sha256(path.read_bytes()).hexdigest()',
        'path=str(path), sha256=hashlib.sha256(path.read_bytes()).hexdigest()')
    trail_branch = '''elif obj.type.name == 'TrailRenderer':
            result['trailRenderer'] = native_tree(obj)
            result['trailIdentity'] = dict(cab=obj.deref().assets_file.name, pathId=str(obj.path_id),
                rawSha256=hashlib.sha256(obj.deref().get_raw_data()).hexdigest())
            renderer = obj.read()
            assert len(renderer.m_Materials) == 1
            material_pointer = renderer.m_Materials[0]
            material = material_pointer.read()
            textures = {}
            for key, value in material.m_SavedProperties.m_TexEnvs:
                if value.m_Texture.path_id:
                    texture = value.m_Texture.read()
                    path = assets / (texture.m_Name + '.png')
                    texture.image.save(path)
                    record_import(value.m_Texture, path, 'Original independent TrailRenderer material texture')
                    textures[key] = path.relative_to(output_root / 'client').as_posix()
            result['trail'] = dict(material=material_pointer.read_typetree(), textures=textures,
                outputFolder=args.folder)
        elif obj.type.name == 'ParticleSystemRenderer':
'''
    collector_code = collector_code.replace("elif obj.type.name == 'ParticleSystemRenderer':\n", trail_branch)
    sys.argv = [str(collector), *sorted(names), '--folder', 'Assets/Data/Widgets/Battle/RecoveredSkills',
                '--mesh-identity-paths', '--bundle-directory', str(recovery / 'research/downloaded-bundles'),
                '--output-root', str(HERE.parent / 'projectile-s'), '--evidence-prefix', str(HERE / 'effects')]
    exec(compile(collector_code, str(collector), 'exec'), {'__file__': str(collector), '__name__': '__main__'})
    imports = read(HERE / 'effects-imports.json')
    for row in imports['bundles']:
        if not Path(row['path']).is_absolute():
            row['path'] = str(SOURCE / row['path'])
    write('effects-imports.json', imports)
    for row in imports['assets']:
        row['source'] = str(HERE.parent / 'projectile-s/client' / row['destination'])
        destination = SOURCE / 'client' / row['destination']
        row['existingSameBytes'] = destination.exists() and digest(destination) == row['sha256']
        assert not destination.exists() or row['existingSameBytes'], row['destination']
    write('imports.json', imports)
    frozen = read(HERE.parent / 'bindings.json')
    # Both specialization fixtures use original particle assets on explicit existing model identities.
    # They grant no ownership, skills, mainline stages or combat configuration to the product.
    models = [dict(playId=30044, modelId=30006, mode='original-basic-play', originalModel='moster_5_chailangren'),
              dict(playId=8000004, modelId=50001, mode='declared-visual-fixture', originalModel='moster_3_chailangren'),
              dict(playId=8000005, modelId=50007, mode='declared-visual-fixture', originalModel='moster_59_chailangren')]
    for row in models:
        row['upMount'] = next(mount for mount in frozen['mounts'] if mount['id'] == row['modelId'])
    room_paths = ['Assets/Data/Scenes/FirstBattle/map_0.prefab',
                  'Assets/Data/Scenes/FirstBattle/map_11.prefab',
                  'Assets/Data/Scenes/Battle/map_10.prefab',
                  'Assets/Data/Scenes/Battle/map_14.prefab']
    room_guids = {path: (SOURCE / ('client/' + path + '.meta')).read_text(encoding='utf-8')
                  .split('guid: ')[1].splitlines()[0] for path in room_paths}
    roots = []
    components = {}
    for bundle in imports['bundles']:
        if 'prefabs_' not in Path(bundle['path']).name:
            continue
        env = UnityPy.load(bundle['path'])
        types = {}
        for obj in env.objects:
            types[obj.type.name] = types.get(obj.type.name, 0) + 1
        components[Path(bundle['path']).name] = types
    for row in selected:
        roots.append(dict(id=row['ID'], source=row,
                          cast=row['Particles'][0]['Name'] if row['Particles'] else '',
                          hit=row['HitParticle']['Name'] if row['HitParticle'] else '',
                          bullet=row['BulletParam']['Particle'] if row['BulletParam'] else ''))
    write('bindings.json', dict(scope='Projectile visual capability fixtures; no new business combat content granted',
                               sourceTable=str(table), sourceTableSha256=digest(table), plays=roots,
                               models=models, components=components,
                               randomRoom='Assets/Data/Scenes/FirstBattle/map_11.prefab',
                               roomPaths=room_paths, roomGuids=room_guids))
    print(json.dumps(dict(plays=len(selected), effects=len(names), imports=len(imports['assets']),
                          newImports=sum(not row['existingSameBytes'] for row in imports['assets']), components=components)))


if __name__ == '__main__':
    main()
