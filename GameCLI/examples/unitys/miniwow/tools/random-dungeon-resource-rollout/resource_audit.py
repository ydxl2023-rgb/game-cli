"""MW-073 offline source + serialized binding audit. No Unity writes or network requests."""
import csv
import hashlib
import json
import re
import sys
from collections import Counter, defaultdict
from functools import cache
from pathlib import Path

import UnityPy
from PIL import Image

out = Path(__file__).resolve().parent
root = out.parents[1]
sys.path[:0] = [str(root/'tools'/x) for x in
                ('random-dungeon-system', 'full-game-gap-audit', 'hero-system/completion', '.')]
from asset_sources import manifest
from prepare_playback_config import original, exported
from verify_area2 import read, lines, keys, digest, guid, client

guid, digest = cache(guid), cache(digest)
data = client/'Assets/Data'
first = data/'Scenes/FirstBattle'
widgets = data/'Widgets/Battle'
cache106 = client/'Library/GameCLI/Continuous/cache106'
manifest_path = root/'research/chapter-two-original/DefaultPackage_106.202611191278.bytes'
packages = manifest(manifest_path)
assert len(packages) == 1427
bundle_rows, entries = {}, {}


def encode(values):
    return '|'.join(str(x) for x in values)


def local(p):
    return p.relative_to(client).as_posix()


def write(name, rows):
    with (out/(name+'.csv')).open('w', encoding='utf-8-sig', newline='') as f:
        w = csv.DictWriter(f, list(rows[0]))
        w.writeheader()
        w.writerows(rows)


def bundle(key):
    if key not in bundle_rows:
        md5, size = packages[key]
        path = cache106/(key[:-7]+'_'+md5+'.bundle')
        raw = path.read_bytes()
        assert len(raw) == size and hashlib.md5(raw).hexdigest() == md5, path
        env = UnityPy.load(raw)
        asset, = [x for x in env.objects if x.type.name == 'AssetBundle']
        tree = asset.read_typetree()
        entries[key] = defaultdict(list)
        for name, row in tree['m_Container']:
            entries[key][name].append(row['asset']['m_PathID'])
        dependencies = sorted(tree['m_Dependencies'])
        bundle_rows[key] = dict(bundle=key, path=path.relative_to(root).as_posix(), size=size,
                                md5=md5, sha256=hashlib.sha256(raw).hexdigest(), cab=asset.assets_file.name,
                                dependencies=encode(dependencies))
        for dep in dependencies:
            bundle(dep)
    return bundle_rows[key]


events, battles, groups, monsters, plays, sounds = map(original, (
    'adventurerandomevent', 'battle', 'monstergroup', 'monster', 'skillplay', 'monstersound'))
formal, rules = map(exported, ('ExploreRandomEvent', 'FightRule'))
uses = defaultdict(set)
identities = defaultdict(set)
by_scene = defaultdict(list)
members = {}
icon_paths = defaultdict(set)


def use(kind, name, event_id, identity=None):
    uses[kind, name].add(event_id)
    if identity is not None:
        identities[kind, name].add(identity)


def particle_names(play):
    assert len(play['Particles']) <= 1
    return ((play['Particles'] or [{}])[0].get('Name'), (play['HitParticle'] or {}).get('Name'),
            (play['BulletParam'] or {}).get('Particle'))


def model(identity):
    value, = monsters[identity]['Model']
    return value.split('/')[0]


for i, event in sorted(events.items()):
    stage = battles[event['TypeEffect']['BattleId']]
    assert formal[i]['BattleID'] == stage['ID']
    by_scene[stage['Scene']].append(i)
    use('room', stage['Scene'], i)
    use('background', stage['SceneIcon'], i)
    use('icon', event['Icon'], i)
    icon_paths[event['Icon']].add(client/formal[i]['IconPath'])
    members[i] = [r['Id'] for k in ('NormalMonsterGroup', 'EliteMonsterGroup')
                  for g in stage[k] for r in groups[g]['Monster']]
    assert len(members[i]) == 7 and not stage['BossMonster']
    for j in members[i] + [stage['MonsterShow']]:
        use('spine', model(j), i, j)
        use('portrait', monsters[j]['Head'], i, j)
    for j in members[i]:
        actor = monsters[j]
        play = plays[actor['AttackPlayId']]
        assert not actor['Skill'] and not play['Sounds']
        for fx in filter(None, particle_names(play)):
            use('effect', fx, i, play['ID'])
        for field, names in sounds[actor['SoundID']].items():
            if field.endswith('Sound'):
                for sound in names:
                    use('audio', sound, i, actor['SoundID'])
assert (len(events), len(by_scene), len(set().union(*map(set, members.values())))) == (223, 23, 1561)

records = []
skeleton_refs, source_scales, effect_refs = {}, {}, {}


def record(kind, name, key, source, paths, test, note='', item=''):
    info = bundle(key)
    assert source in entries[key], (key, source)
    paths = [p for p in paths if p.is_file()]
    row = dict(kind=kind, name=name, source=source, item=item, bundle=key, md5=info['md5'],
               pathIDs=encode(sorted(set(entries[key][source]))), dependencies=info['dependencies'],
               unity=encode(map(local, paths)), guid=encode(map(guid, paths)), sha256=encode(map(digest, paths)),
               check=test, detail=note, eventIDs=encode(sorted(uses[kind, name])),
               identityIDs=encode(sorted(identities[kind, name])), runtime='unverified')
    records.append(row)


for kind, name in sorted(uses):
    if kind == 'spine':
        key = 'assets_data_spines_'+name+'.bundle'
        env = UnityPy.load((root/bundle(key)['path']).read_bytes())
        folder = first/name
        scale, = [x.read_typetree()['scale'] for x in env.objects if x.type.name == 'MonoBehaviour'
                  and x.peek_name().endswith('_SkeletonData')]
        source_scales[name] = scale
        texts = {x.peek_name(): x.read().m_Script.encode('utf8', 'surrogateescape')
                 for x in env.objects if x.type.name == 'TextAsset'}
        tex, = [x.read().image for x in env.objects if x.type.name == 'Texture2D']
        binary, atlas, png = [folder/(name+s) for s in ('.skel.bytes', '.atlas.txt', '.png')]
        mat, atlas_data = folder/'Skeleton.mat', folder/'Atlas.asset'
        files = [binary, atlas, png, mat, atlas_data]
        variants = sorted(folder.glob('*Skeleton.asset'))
        skeleton_refs[name] = {guid(p): float(re.search(r'^  scale: (.*)$', read(p), re.M)[1]) for p in variants}
        atlas_raw, = [v for k, v in texts.items() if k.endswith('.atlas')]
        if name == 'moster_91_yezhu':
            atlas_raw = atlas_raw.replace(b'moster_91_yezh.png', b'moster_91_yezhu.png')
        checks = dict(skel=binary.read_bytes() == texts[name+'.skel'], atlas=atlas.read_bytes().splitlines() == atlas_raw.splitlines(),
                      pixels=Image.open(png).convert('RGBA').tobytes() == tex.convert('RGBA').tobytes(),
                      material=guid(png) in read(mat), atlasLink=all(guid(p) in read(atlas_data) for p in (mat, atlas)),
                      skeletonLink=all(guid(p) in read(v) for v in variants for p in (binary, atlas_data)),
                      scale=any(abs(v-scale) < 1e-7 for v in skeleton_refs[name].values()))
        shader = re.search(r'm_Shader: .*guid: (\w+)', read(mat))[1]
        note = f'sourceScale={scale:.8g} variants={encode(skeleton_refs[name].values())} shader={shader}'
        if atlas.read_bytes() != atlas_raw:
            note += ' atlas-newlines-normalized'
        if name == 'moster_91_yezhu':
            note += ' atlas-page-renamed'
        record(kind, name, key, f'assets/data/spines/{name}/{name}.prefab', files+variants,
               encode(k for k, ok in checks.items() if not ok) or 'source-match', note)
    elif kind == 'room':
        key = 'assets_data_models_room.bundle'
        paths = {client/rules[formal[i]['BattleID']]['RoomPath'] for i in uses[kind, name]}
        path, = paths
        assert path.stem == name
        record(kind, name, key, 'assets/data/models/room/'+name+'.prefab', [path],
               'see scenes.csv' if path.is_file() else 'pending-room')
    elif kind == 'effect':
        key = 'assets_data_effects_prefabs_'+name.replace('/', '_')+'.bundle'
        paths = [widgets/'RecoveredSkills'/(name.split('/')[-1]+'.prefab'), first/'Effects'/(name+'.prefab')]
        effect_refs[name] = {guid(p) for p in paths if p.is_file()}
        record(kind, name, key, 'assets/data/effects/prefabs/'+name+'.prefab', paths,
               'prefab-candidate' if effect_refs[name] else 'pending-effect')
    elif kind == 'audio':
        key = 'assets_data_audios_sound.bundle'
        bundle(key)
        source, = [p for p in entries[key] if Path(p).stem.lower() == name.lower()]
        paths = sorted(data.rglob(name+'.wav'))
        record(kind, name, key, source, paths, 'name-match' if paths else 'source-only')
    elif kind == 'background':
        key = 'assets_data_ui_background_map_2.bundle'
        bundle(key)
        source, = set(entries[key])
        record(kind, name, key, source, sorted(data.rglob('map_2.png')), 'source-confirmed')
    else:
        package, suffix = name[5:].split('/')
        key = 'assets_data_ui_atlas_'+package.lower()+'.bundle'
        bundle(key)
        source, = [p for p in entries[key] if '_fui' in p]
        from asset_sources import components
        scope = components.__globals__
        if 'items' not in scope:
            scope.update(items={}, comp={})
        if not any(x[0] == package for x in scope['items'].values()):
            env = UnityPy.load((root/bundle(key)['path']).read_bytes())
            for obj in env.objects:
                if obj.type.name == 'TextAsset':
                    raw = obj.read().m_Script.encode('utf8', 'surrogateescape')
                    if raw.startswith(b'FGUI'):
                        components(raw, Path(bundle(key)['path']))
        url, = [k for k, x in scope['items'].items() if x[2] == name]
        paths = sorted(icon_paths[name]) if kind == 'icon' else sorted(data.rglob(suffix+'.png'))
        record(kind, name, key, source, paths, 'configured-path' if kind == 'icon' else
               ('name-match' if paths else 'source-only'), item=url)
if '--scales' in sys.argv:
    scales = {k: next(v for v in skeleton_refs[k].values() if abs(v-scale) < 1e-7)
              for k, scale in source_scales.items()}
    target = client/'Library/GameCLI/MW073/scales.json'
    target.parent.mkdir(exist_ok=True, parents=True)
    target.write_text(json.dumps(scales, indent=2), encoding='utf8')
print(Counter((r['kind'], r['check']) for r in records))
write('resources', records)
write('resource-bundles', [bundle_rows[k] for k in sorted(bundle_rows)])


def get_guid(value):
    match = re.search(r'guid: (\w+)', value)
    return match[1] if match else None


hud = read(widgets/'UIFight.prefab')
paths = [line[4:] for line in lines(hud, 'roomPaths')]
assert len(paths) == len(set(paths)) == len(lines(hud, 'stageRooms'))
rooms = dict(zip(paths, map(get_guid, lines(hud, 'stageRooms'))))
entrance = read(widgets/'UIBattleEntry.prefab')
objects = dict(re.findall(r'^--- !u!\d+ &(-?\d+)\n(.*?)(?=^--- !u!|\Z)', entrance, re.S | re.M))
preview_ids = keys(entrance, 'previewStageIds')
preview_refs = lines(entrance, 'qualityPreviews')
assert len(preview_ids) == len(preview_refs)
preview = {}
for stage, ref in zip(preview_ids, preview_refs):
    obj = objects[re.search(r'fileID: (-?\d+)', ref)[1]]
    name = re.search(r'm_Name: (.*)', obj)[1]
    components = [objects[k] for k in re.findall(r'component: {fileID: (-?\d+)', obj)]
    preview[stage] = (name, re.findall(r'skeletonDataAsset: .*guid: (\w+)', '\n'.join(components)))

scene_rows = []
for scene, ids in sorted(by_scene.items(), key=lambda pair: int(pair[0][4:])):
    row, = [r for r in records if r['kind'] == 'room' and r['name'] == scene]
    path = row['unity']
    consumers = [i for i in ids if formal[i]['ConsumerAvailable']]
    issues = defaultdict(list)
    hud_ok = bool(path) and rooms.get(path) == row['guid']
    model_count = 0
    preview_count = 0
    if path:
        prefab = read(client/path)
        arrays = {}
        for field, linked in [('monsterIds', ['monsterModels']),
                              ('nativeModelIds', ['nativeMeshPositions', 'nativeMeshRotations', 'nativeMeshScales']),
                              ('textModelIds', ['textPoints', 'buffPoints', 'footPoints', 'upPoints']),
                              ('sourceEffectKeys', ['sourceCastEffects', 'sourceHitEffects', 'sourceProjectileEffects'])]:
            indices = keys(prefab, field)
            for child in linked:
                values = lines(prefab, child)
                assert len(indices) == len(values), (scene, field, child)
                arrays[child] = dict(zip(indices, values))
    for i in ids:
        battle_id = formal[i]['BattleID']
        show = battles[battle_id]['MonsterShow']
        expected = skeleton_refs[model(show)]
        label, refs = preview.get(battle_id, ('', []))
        if set(refs).intersection(expected):
            preview_count += 1
            if not any(abs(expected.get(ref, 0)-source_scales[model(show)]) < 1e-7 for ref in refs):
                issues['previewScale'].append(battle_id)
            if label != 'PreviewMonster'+str(show):
                issues['previewLabel'].append(battle_id)
        else:
            issues['preview'].append(battle_id)
        if not path:
            continue
        for j in members[i]:
            name = model(j)
            ref = get_guid(arrays['monsterModels'].get(j, ''))
            if ref not in skeleton_refs[name] or j not in arrays['textPoints'] or j not in arrays['nativeMeshScales']:
                issues['identity'].append(j)
                continue
            model_count += 1
            if abs(skeleton_refs[name][ref] - source_scales[name]) > 1e-7:
                issues['scale'].append(j)
            play_id = monsters[j]['AttackPlayId']
            for field, fx in zip(('sourceCastEffects', 'sourceHitEffects', 'sourceProjectileEffects'),
                                 particle_names(plays[play_id])):
                if fx and get_guid(arrays[field].get(play_id, '')) not in effect_refs[fx]:
                    issues[field].append(play_id)
    scene_rows.append(dict(scene=scene, areas=encode(sorted({events[i]['AreaId'] for i in ids})),
                           events=encode(ids), battles=encode(formal[i]['BattleID'] for i in ids),
                           source=row['source'], pathIDs=row['pathIDs'], bundle=row['bundle'], md5=row['md5'],
                           unity=path, guid=row['guid'], sha256=row['sha256'], UIFight=hud_ok,
                           configuredConsumers=encode(consumers), enabledCount=len(consumers), total=len(ids),
                           monsterRefs=model_count, expectedMonsterRefs=len(ids)*7, previewSkeletons=preview_count,
                           issues=json.dumps({k: sorted(set(v)) for k, v in issues.items()}, separators=(',', ':')),
                           runtime='unverified'))
    if issues and path:
        print(scene, {k: sorted(set(v))[:5] for k, v in issues.items()})
write('scenes', scene_rows)
print('Bundles', len(bundle_rows), 'UIFight', sum(x['UIFight'] for x in scene_rows),
      'models', sum(x['monsterRefs'] for x in scene_rows), 'previews', sum(x['previewSkeletons'] for x in scene_rows))

