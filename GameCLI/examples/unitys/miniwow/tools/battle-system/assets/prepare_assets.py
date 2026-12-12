"""Prepare exact original room dependencies and selected battle effects outside Unity Assets."""
from pathlib import Path
import hashlib
import importlib.util
import json
import re
import struct
import math
import zlib
import subprocess
import sys

HERE = Path(__file__).resolve().parent
SOURCE = Path('D:/sv_client/game-cli/GameCLI/examples/unitys/miniwow')
sys.path.insert(0, str(SOURCE / 'research/python-libs'))
import UnityPy
from UnityPy.helpers.MeshHelper import MeshHandler


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def read(path):
    return json.loads(path.read_text(encoding='utf-8'))


def write(path, data):
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(json.dumps(data, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')


def rooms():
    cache = SOURCE / 'tools/explore-system/world-ui/recovery/research/downloaded-bundles'
    bundles = [next(cache.glob('assets_data_models_room_' + key + '*.bundle'))
               for key in ('1', 'material_', 'mesh_', 'textures_')]
    env = UnityPy.load(*map(str, bundles))
    meshes = {}
    materials = {}
    imports = {}

    def identity(pointer):
        obj = pointer.deref()
        return dict(cab=obj.assets_file.name, pathId=str(obj.path_id),
                    rawSha256=hashlib.sha256(obj.get_raw_data()).hexdigest())

    def material(pointer):
        key = pointer.deref().assets_file.name + ':' + str(pointer.path_id)
        if key in materials:
            return key
        data = pointer.read()
        textures = {}
        for prop, slot in data.m_SavedProperties.m_TexEnvs:
            if not slot.m_Texture.path_id:
                continue
            texture = slot.m_Texture.read()
            filename = texture.m_Name + '_' + str(slot.m_Texture.path_id) + '.png'
            target = HERE / 'staging' / filename
            target.parent.mkdir(parents=True, exist_ok=True)
            texture.image.save(target)
            destination = 'Assets/Data/Scenes/Battle/Dependencies/' + filename
            imports[destination] = dict(source=str(target), destination=destination, sha256=digest(target),
                                        kind='Texture2D', sampler=slot.m_Texture.read_typetree()['m_TextureSettings'],
                                        **identity(slot.m_Texture))
            textures[prop] = destination
        materials[key] = dict(id=key, name=data.m_Name, raw=pointer.read_typetree(), textures=textures,
                              destination='Assets/Data/Scenes/Battle/Dependencies/' + data.m_Name + '.mat',
                              **identity(pointer))
        return key

    def collect(pointer, parent):
        transform = pointer.read()
        obj = transform.m_GameObject.read()
        path = parent + '/' + obj.m_Name
        row = dict(path=path, name=obj.m_Name, active=bool(obj.m_IsActive),
                   position=pointer.read_typetree()['m_LocalPosition'],
                   rotation=pointer.read_typetree()['m_LocalRotation'],
                   scale=pointer.read_typetree()['m_LocalScale'], transformIdentity=identity(pointer),
                   children=[])
        for part in obj.m_Component:
            component = part.component
            if component.type.name == 'MeshFilter':
                mesh = component.read().m_Mesh
                key = mesh.deref().assets_file.name + ':' + str(mesh.path_id)
                if key not in meshes:
                    handler = MeshHandler(mesh.read())
                    handler.process()
                    meshes[key] = dict(id=key, name=mesh.read().m_Name, vertices=handler.m_Vertices,
                                       uv=handler.m_UV0,
                                       triangles=[i for face in handler.get_triangles()[0] for i in face],
                                       destination='Assets/Data/Scenes/Battle/Dependencies/'
                                           + mesh.read().m_Name + '_' + str(mesh.path_id) + '.asset',
                                       **identity(mesh))
                row['mesh'] = key
            elif component.type.name == 'MeshRenderer':
                renderer = component.read()
                row['renderer'] = component.read_typetree()
                row['materials'] = [material(slot) for slot in renderer.m_Materials]
        row['children'] = [collect(child, path) for child in transform.m_Children]
        return row

    scenes = []
    for name in ('map_10', 'map_14'):
        location = 'assets/data/models/room/' + name + '.prefab'
        roots = []
        for bundle in env.objects:
            if bundle.type.name == 'AssetBundle':
                for key, entry in bundle.read_typetree()['m_Container']:
                    if key == location:
                        root = bundle.assets_file.objects[entry['asset']['m_PathID']]
                        if root.type.name == 'GameObject':
                            roots.append(root)
        assert len(roots) == 1, (location, len(roots))
        root = roots[0]
        scene = collect(root.read().m_Component[0].component, '')
        scene['sourceIdentity'] = dict(container=location, cab=root.assets_file.name,
                                       pathId=str(root.path_id), rawSha256=hashlib.sha256(root.get_raw_data()).hexdigest())
        scene['destination'] = 'Assets/Data/Scenes/Battle/' + name + '.prefab'
        scenes.append(scene)
    for entry in read(HERE.parent / 'config/resource-request.json')['imports']:
        imports[entry['destination']] = dict(entry, kind='Spine')
    write(HERE / 'room-source.json', dict(rooms=scenes, meshes=list(meshes.values()),
                                         materials=list(materials.values()), imports=list(imports.values()),
                                         bundles=[dict(path=str(path), sha256=digest(path)) for path in bundles]))
    print(json.dumps(dict(rooms=len(scenes), meshes=len(meshes), materials=len(materials), imports=len(imports))))


def effects():
    closure = read(HERE.parent / 'config/mainline-closure.json')['records']
    evidence = read(HERE.parent / 'config/stage-source-evidence.json')
    skill_ids = {skill for model in evidence['modelBindings'] for skill in model['skills']}
    skills = {row['ID']: row for row in closure['tbheroskill']}
    play_ids = {row['attackPlayId'] for row in evidence['modelBindings']}
    # Actual initial-star skills only, plus their configured buff presentation.
    allskills = read(SOURCE / 'research/config-study/tables/tbheroskill.json')
    for row in allskills:
        if row['ID'] in skill_ids and row.get('PlayId'):
            play_ids.add(row['PlayId'])
    plays = [row for row in closure['tbskillplay'] if row['ID'] in play_ids]
    names = set()
    bindings = []
    for row in plays:
        particles = row['Particles']
        assert len(particles) <= 1, row['ID']
        cast = particles[0]['Name'] if particles else ''
        hit = row['HitParticle']['Name'] if row['HitParticle'] else ''
        bullet = row['BulletParam']['Particle'] if row['BulletParam'] else ''
        bindings.append(dict(id=row['ID'], cast=cast, hit=hit, bullet=bullet))
        names.update(name for name in (cast, hit, bullet) if name)
    names.update(row['Particle'] for row in closure['tbbuffplay'] if row['Particle'])
    manifest = SOURCE / 'research/chapter-two-original/DefaultPackage_106.202611191278.bytes'
    recovery = HERE / 'recovery'
    spec = importlib.util.spec_from_file_location('battle_resource_recovery', SOURCE / 'tools/prebattle-fidelity/recover-assets.py')
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    module.ROOT = Path('\\\\?\\' + str(recovery))
    sys.argv = ['recover-assets.py', '--manifest', str(manifest), '--base-url',
                'https://res-xqsccc.hy11g.com/WeChat_106_Release',
                *['assets_data_effects_prefabs_' + name.replace('/', '_') + '.bundle' for name in sorted(names)]]
    module.main()
    collector = SOURCE / 'tools/prebattle-fidelity/collect-effects.py'
    # The existing isolated-output option still assumes source bundles are under ROOT in provenance.
    # Keep its importer unchanged and record absolute bundle paths for this separate worktree.
    collector_code = collector.read_text(encoding='utf-8').replace(
        'path=path.relative_to(ROOT).as_posix(), sha256=hashlib.sha256(path.read_bytes()).hexdigest()',
        'path=str(path), sha256=hashlib.sha256(path.read_bytes()).hexdigest()')
    sys.argv = [str(collector), *sorted(names), '--folder', 'Assets/Data/Widgets/Battle/RecoveredSkills',
                '--mesh-identity-paths', '--bundle-directory', str(recovery / 'research/downloaded-bundles'),
                '--output-root', str(HERE / 'effect-staging'), '--evidence-prefix', str(HERE / 'effects')]
    exec(compile(collector_code, str(collector), 'exec'), {'__file__': str(collector), '__name__': '__main__'})
    write(HERE / 'effect-bindings.json', dict(plays=bindings, buffs=closure['tbbuffplay']))


def bindings():
    request = read(HERE.parent / 'config/resource-request.json')
    models = request['modelAliases']
    model = request['newModels'][0]
    bounds = read(HERE / 'monster59-bounds.json')['models'][0]
    for model_id in model['modelIds']:
        models.append(dict(id=model_id, aliasFromModelId=0, model=model['name'],
                           mesh=model['mesh'], text=model['text'], center=model['center'], foot=model['foot'],
                           up=next(n['position'] for n in model['nodes'] if n['name'] == 'hit_3'),
                           column=0, isElite=False, isBoss=True))
    original_heroes = {row['ID']: row for row in read(SOURCE / 'research/config-study/tables/tbhero.json')}
    original_monsters = {row['ID']: row for row in read(SOURCE / 'research/config-study/tables/tbmonster.json')}
    installed = read(SOURCE / 'client/Assets/Data/Jsons/Excels/FightModelConfig.bytes')['data']
    ids = sorted(set(map(int, installed)) | {row['id'] for row in models})
    spec = importlib.util.spec_from_file_location('battle_native_source', HERE.parent / 'config/prepare_resource_request.py')
    native_reader = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(native_reader)
    bundle_paths = [p for p in SOURCE.rglob('assets_data_spines_*.bundle') if p.is_file()]
    bundle_paths += [p for p in (HERE / 'recovery').rglob('assets_data_spines_*.bundle') if p.is_file()]
    native_models = {}
    mounts = []
    for model_id in ids:
        original = original_heroes[model_id]['FightModel'] if model_id in original_heroes else original_monsters[model_id]['Model']
        name = original[0].split('/')[0]
        if name == model['name']:
            node = next(row for row in model['nodes'] if row['name'] == 'hit_3')
            mounts.append(dict(id=model_id, model=name, up=node['position'], source=model['bundle'],
                               sourceSha256=model['bundleSha256'], cab=model['cab'],
                               transformPathId=node['transformPathId'], rawSha256=node['serializedTransformSha256']))
            continue
        if name not in native_models:
            candidates = [p for p in bundle_paths
                          if re.fullmatch('assets_data_spines_' + re.escape(name) + '_[0-9a-f]{32}\\.bundle', p.name)]
            if not candidates:
                spec = importlib.util.spec_from_file_location('mount_source_recovery',
                                                            SOURCE / 'tools/prebattle-fidelity/recover-assets.py')
                recovery_reader = importlib.util.module_from_spec(spec)
                spec.loader.exec_module(recovery_reader)
                recovery_reader.ROOT = Path('\\\\?\\' + str(HERE / 'recovery'))
                sys.argv = ['recover-assets.py', '--manifest',
                            str(SOURCE / 'research/chapter-two-original/DefaultPackage_106.202611191278.bytes'),
                            '--base-url', 'https://res-xqsccc.hy11g.com/WeChat_106_Release',
                            'assets_data_spines_' + name + '.bundle']
                recovery_reader.main()
                candidates = list((HERE / 'recovery/research/downloaded-bundles')
                                  .glob('assets_data_spines_' + name + '_*.bundle'))
            assert candidates, (model_id, name, 'missing original bundle')
            assert len({digest(p) for p in candidates}) == 1, (name, 'conflicting bundle revisions')
            native_models[name] = native_reader.native(candidates[0], 'assets/data/spines/' + name + '/' + name + '.prefab')
        native = native_models[name]
        node = next(n for n in native['nodes'] if n['name'] == 'hit_3')
        mounts.append(dict(id=model_id, model=name, up=node['position'], source=native['bundle'],
                           sourceSha256=native['bundleSha256'], cab=native['cab'],
                           transformPathId=node['transformPathId'], rawSha256=node['serializedTransformSha256']))
    effects = read(HERE / 'effects-imports.json')
    imports = read(HERE / 'room-source.json')['imports']
    imports += [dict(row, source=str(HERE / 'effect-staging/client' / row['destination']), kind='Effect')
                for row in effects['assets']]
    for row in imports:
        destination = SOURCE / 'client' / row['destination']
        row['existingSameBytes'] = destination.exists() and digest(destination) == row['sha256']
        assert not destination.exists() or row['existingSameBytes'], row['destination']
    effect_sources = read(HERE / 'effects-source.json')
    write(HERE / 'bindings.json', dict(models=models, mounts=mounts, skeletonScale=bounds['scale'],
                                       skeletonHeight=bounds['bounds'][3], plays=read(HERE / 'effect-bindings.json')['plays'],
                                       buffs=request['buffParticles'], imports=imports,
                                       existingRooms=[dict(path='Assets/Data/Scenes/FirstBattle/' + name + '.prefab',
                                                           guid=(SOURCE / ('client/Assets/Data/Scenes/FirstBattle/' + name
                                                               + '.prefab.meta')).read_text().split('guid: ')[1].splitlines()[0])
                                                      for name in ('map_0', 'map_11')],
                                       effects=[dict(name=row['name'], destination='Assets/Data/Widgets/Battle/RecoveredSkills/'
                                                     + row['name'] + '.prefab', sourceIdentity=row['sourceIdentity'])
                                                for row in effect_sources]))
    write(HERE / 'copy-request.json', dict(imports=imports,
                                          copyRequired=[row for row in imports if not row['existingSameBytes']],
                                          geometryImports=[row for row in imports if row['kind'] in ('Texture2D', 'Spine')],
                                          additionalShader=read(HERE / 'shader-audit.json')['additionalPort']
                                              if (HERE / 'shader-audit.json').exists() else None,
                                          authoringInputs=[dict(source=str(HERE / name), sha256=digest(HERE / name),
                                                                destination='tools/battle-system/assets/' + name)
                                                           for name in ('room-source.json', 'bindings.json', 'effects-source.json',
                                                                        'animator-source.json', 'shader-audit.json')
                                                           if (HERE / name).exists()]))
    print(json.dumps(dict(models=len(models), mounts=len(mounts), imports=len(imports),
                          copies=sum(not row['existingSameBytes'] for row in imports))))


def animator():
    folder = SOURCE / 'extracted-resources/assets/data/effects/anim'
    package = folder / '_subassets/AssetBundle/share_assets_data_effects_anim.bundle__e550e386defa.json'
    entries = read(package)['m_Container']
    controller_id = 7389876699867644311
    controller_name = next(path for path, row in entries if row['asset']['m_PathID'] == controller_id)
    controller_path = folder / (Path(controller_name).name + '.json')
    controller = read(controller_path)
    clip_id = controller['m_AnimationClips'][0]['m_PathID']
    clip_name = next(path for path, row in entries if row['asset']['m_PathID'] == clip_id)
    clip_path = folder / (Path(clip_name).name + '.json')
    clip = read(clip_path)
    definition = clip['m_ClipBindingConstant']['genericBindings']
    # Existing smoke-animation.py decodes the same compiled StreamedClip format.
    assert len(definition) == 1 and definition[0]['typeID'] == 1
    assert definition[0]['attribute'] == zlib.crc32(b'm_IsActive')
    assert definition[0]['path'] == zlib.crc32(b'chufa')
    stream = clip['m_MuscleClip']['m_Clip']['data']['m_StreamedClip']
    raw = struct.pack('<' + 'I' * len(stream['data']), *stream['data'])
    offset = 0
    keys = []
    while offset < len(raw):
        time, count = struct.unpack_from('<fi', raw, offset)
        offset += 8
        for _ in range(count):
            index, a, b, c, value = struct.unpack_from('<i4f', raw, offset)
            offset += 20
            assert index == 0 and a == b == c == 0
            if math.isfinite(time) and time >= 0:
                keys.append(dict(time=time, value=value))
    write(HERE / 'animator-source.json', dict(
        particle='e_skill_monster_28_buff', sourceCab='CAB-77def3f4859f6376714543fe664b2a4c',
        packageSource=str(package), packageSha256=digest(package),
        controllerSource=str(controller_path), controllerSha256=digest(controller_path),
        controllerPathId=str(controller_id), controllerRaw=controller,
        clipSource=str(clip_path), clipSha256=digest(clip_path), clipPathId=str(clip_id), clipRaw=clip,
        destination='Assets/Data/Widgets/Battle/RecoveredSkills/e_skill_monster_28_buff.controller',
        clipDestination='Assets/Data/Widgets/Battle/RecoveredSkills/e_skill_monster_28_buff_open.anim',
        curve=dict(path='chufa', property='m_IsActive', keys=keys),
        defaultState='idle', triggerState='trigger', returnTo='idle', exitTime=1, transitionDuration=0))


if __name__ == '__main__':
    rooms()
    if '--effects' in sys.argv:
        effects()
    if (HERE / 'effects-imports.json').exists():
        animator()
        bindings()
