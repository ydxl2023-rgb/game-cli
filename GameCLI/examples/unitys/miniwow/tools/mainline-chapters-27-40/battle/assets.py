"""Decode MW-056 rooms, the original models, playback and preview dependencies into Library."""
import hashlib
import inspect
import json
import subprocess
import sys
from pathlib import Path

root = Path(__file__).resolve().parents[3]
out = root / 'client/Library/GameCLI/ChapterBattles'
cache = root / 'client/Library/GameCLI/Continuous/cache106'
out.mkdir(exist_ok=True, parents=True)
for folder in ['tools/random-dungeon-system', 'tools/battle-system/assets', 'tools/hero-system/completion']:
    sys.path.insert(0, str(root / folder))
from prepare_playback_config import original
from prepare_area2 import model_row, digest
import prepare_assets
import UnityPy

b = original('battle')
members = original('monster')
groups = original('monstergroup')
skillplays = original('skillplay')
stages = [*range(104001, 104031), *range(105001, 105031), *range(106001, 106009),
          *range(204001, 204006), *range(205001, 205006), 206001, 206002, 206004]
ids = {}
previews = []
names = {}
for stage in stages:
    r = b[stage]
    ids[stage] = [m['Id'] for k in ['Normal', 'Elite'] for g in r[k+'MonsterGroup']
                  for m in groups[g]['Monster']] + r['BossMonster']
    for identity in ids[stage] + ([r['MonsterShow']] if r['MonsterShow'] else []):
        names.setdefault(members[identity]['Model'][0].split('/')[0], identity)
    if r['MonsterShow']:
        previews.append(dict(stage=stage, preview=r['MonsterShow'],
                             model=members[r['MonsterShow']]['Model'][0].split('/')[0],
                             offset=(r['Transform'][0]-b[201001]['Transform'][0])*1.5,
                             scale=r['Transform'][1]/b[201001]['Transform'][1]))

def checked(pattern):
    bundle, = cache.glob(pattern+'_'+'?'*32+'.bundle')
    assert hashlib.md5(bundle.read_bytes()).hexdigest() == bundle.stem.split('_')[-1]
    return bundle

for name in names:
    bundle = checked('assets_data_spines_'+name)
    base = out/'extracted-resources/assets/data/spines'/name
    base.mkdir(exist_ok=True, parents=True)
    for obj in UnityPy.load(str(bundle)).objects:
        kind = obj.type.name
        if kind == 'TextAsset':
            key = obj.peek_name()
            (base/(key+('.txt' if key.endswith('.atlas') else '.bytes'))).write_bytes(
                obj.read().m_Script.encode('utf8', 'surrogateescape'))
        elif kind == 'Texture2D':
            obj.read().image.save(base/(name+'.png'))
        elif kind == 'MonoBehaviour' and obj.peek_name().endswith('_SkeletonData'):
            (base/(name+'_skeletondata.asset.json')).write_text(json.dumps(obj.read_typetree()))
        elif kind in ('GameObject', 'Transform', 'MeshRenderer'):
            path = base/'_subassets'/kind/(str(obj.path_id)+'__source.json')
            if kind == 'GameObject' and not obj.read().m_Component[0].component.read().m_Father.path_id:
                assert obj.peek_name() == name
                path = base/(name+'.prefab.json')
            path.parent.mkdir(exist_ok=True, parents=True)
            path.write_text(json.dumps(obj.read_typetree()))

# Source atlas and page omit the last letter. Preserve the original data and normalize the import names.
boar = out/'extracted-resources/assets/data/spines/moster_91_yezhu'
(boar/'moster_91_yezhu.atlas.txt').write_bytes((boar/'moster_91_yezh.atlas.txt').read_bytes().replace(
    b'moster_91_yezh.png', b'moster_91_yezhu.png'))
reader = root/'tools/multi-party-battle/b'
probe = out/'measure'
probe.mkdir(exist_ok=True)
project = (reader/'NativeGeometry.csproj').read_text().replace('../../../client/', (root/'client').as_posix()+'/')
(probe/'NativeGeometry.csproj').write_text(project)
source = (reader/'NativeGeometry.cs').read_text()
array = 'string[] models = { '+', '.join(map(json.dumps, names))+' };\n        '
source = source[:source.index('string[] models')]+array+source[source.index('var records'):]
source = source.replace('tools/multi-party-battle/b/native-bounds.json', (out/'bounds.json').as_posix())
(probe/'NativeGeometry.cs').write_text(source)
subprocess.run(['dotnet', 'run', '--project', str(probe/'NativeGeometry.csproj'), '-c', 'Release', '--', str(out)], check=True)
bounds = {r['model']: r for r in json.loads((out/'bounds.json').read_bytes())['models']}
inputs = []
models = {}
namespace = dict(model_row.__globals__, root=out)
exec(inspect.getsource(model_row).replace(',"run"', ''), namespace)
for name, identity in names.items():
    model = namespace['model_row'](identity, members[identity], bounds[name], inputs)
    clips = {r['name'] for r in bounds[name]['clips']}
    if identity < 90000:
        model['isBoss'] = members[identity]['MonsterQuality']['name'] == 'Boss'
        required = {'birth', 'skill', 'death', 'evade'} if model['isBoss'] else {'run'}
        assert required <= clips, (name, required-clips)
    models[name] = model

rooms = {s: [] for s in sorted({b[i]['Scene'] for i in stages})}
for stage in stages:
    for identity in ids[stage]:
        m = members[identity]
        model = models[m['Model'][0].split('/')[0]]
        rooms[b[stage]['Scene']].append(dict(model, id=identity, column=m['Column'],
            monsterQuality=m['MonsterQuality'], isElite=m['MonsterQuality']['name']=='Elite'))

prepare_assets.HERE = out
source = inspect.getsource(prepare_assets.rooms).replace("('map_10', 'map_14')", repr(tuple(rooms)))
source = source[:source.index('    for entry in read(')]+source[source.index('    write(HERE'):]
namespace = dict(vars(prepare_assets))
exec(source, namespace)
namespace['rooms']()
inputs.extend(json.loads((out/'room-source.json').read_bytes())['imports'])
plays = []
required_effects = {
    'e_skil_monster_46_pugong_1',
    'skill/e_skil_monster_46_skill_1',
    'skill/e_skil_monster_46_skill_2',
    'skill/e_skill_monster_52_attack_1',
    'skill/e_skill_moster_58_skill_01',
    'skill/e_skill_moster_58_skill_02',
    'skill/e_skill_moster_62_diyuquan_attack_01',
    'skill/e_skill_moster_62_diyuquan_attack_hit',
    'skill/e_skill_moster_62_diyuquan_skill',
    'skill/e_skill_moster_63_attack_01',
    'skill/e_skill_moster_63_attack_hit',
    'skill/e_skill_moster_63_attack_zidan',
    'skill/e_skill_moster_63_skill_01',
}
effects = set()
fxdir = 'Assets/Data/Widgets/Battle/RecoveredSkills'
for identity in sorted({j for values in ids.values() for j in values}):
    m = members[identity]
    for p in [m['AttackPlayId'], *m['Skill']]:
        if any(r['id'] == p for r in plays):
            continue
        play = skillplays[p]
        cast = play['Particles'][0]['Name'] if play['Particles'] else ''
        hit = (play['HitParticle'] or {}).get('Name', '')
        bullet = (play['BulletParam'] or {}).get('Particle', '')
        plays.append(dict(id=p, cast=cast, hit=hit, bullet=bullet, boss=members[identity]['MonsterQuality']['name']=='Boss'))
        if hit and (root/'client/Assets/Data/Scenes/FirstBattle/Effects'/(hit+'.prefab')).is_file():
            plays[-1]['hitPath'] = 'Assets/Data/Scenes/FirstBattle/Effects/'+hit+'.prefab'
        for key in filter(None, (cast, hit, bullet)):
            if key in required_effects:
                effects.add(key)
            else:
                assert (root/'client'/fxdir/(key.split('/')[-1]+'.prefab')).is_file(),key
assert effects == required_effects
for key in effects:
    checked('assets_data_effects_prefabs_'+key.replace('/', '_'))
subprocess.run([sys.executable, str(root/'tools/prebattle-fidelity/collect-effects.py'), *sorted(effects),
    '--folder', fxdir, '--bundle-directory', str(cache), '--mesh-identity-paths', '--output-root', str(out/'staging'),
    '--evidence-prefix', str(out/'effects')], check=True)
effects = json.loads((out/'effects-imports.json').read_bytes())
textures = [root/b['path'] for b in effects['bundles'] if 'assets_data_effects_textures_' in b['path']]
env = UnityPy.load(*map(str, textures))
samplers = {str(obj.path_id): obj.read_typetree()['m_TextureSettings'] for obj in env.objects
    if obj.type.name=='Texture2D' and str(obj.path_id) in {a['path_id'] for a in effects['assets']}}
for asset in effects['assets']:
    path = out/'staging/client'/asset['destination']
    assert asset['sha256'] == digest(path)
    destination = root/'client'/asset['destination']
    if destination.exists():
        assert digest(destination) == asset['sha256'], destination
        continue
    row = dict(asset, source=str(path), kind=asset['type'])
    if asset['type'] == 'Texture2D':
        row['sampler'] = samplers[asset['path_id']]
    inputs.append(row)
for asset in inputs:
    dest = root/'client'/asset['destination']
    if dest.exists():
        assert digest(dest) == asset['sha256'], dest
for entry in plays:
    entry['rooms'] = [room for room, rows in rooms.items()
                      if any(entry['id'] in [members[r['id']]['AttackPlayId'], *members[r['id']]['Skill']] for r in rows)]
data = dict(rooms=rooms, previews=previews, plays=plays, imports=inputs,
            existingRooms=[dict(path='Assets/Data/Scenes/Battle/map_18.prefab')])
(out/'bindings.json').write_text(json.dumps(data, indent=2))

import audit_shaders
audit_shaders.HERE = out
namespace = dict(vars(audit_shaders))
audit = inspect.getsource(audit_shaders.main).replace("HERE / 'SourceBattleFoundationParticle.shader'",
    "SOURCE / 'client/Assets/Data/Widgets/Battle/SourceBattleParticle.shader'").replace(
    'Assets/Data/Widgets/Battle/SourceBattleFoundationParticle.shader','Assets/Data/Widgets/Battle/SourceBattleParticle.shader')
audit = audit.replace("Path(row['path'])","SOURCE / row['path']")
audit = audit.replace("assert len(matches) == 1", """if len(matches) > 1:
            row['duplicateSources'] = [v.assets_file.name for v in matches]
            assert row['name'] == 'Default-ParticleSystem' and len(matches) == 2
            assert len({(v.path_id, v.get_raw_data()) for v in matches}) == 1
            shaders = [v.read().m_Shader.deref() for v in matches]
            assert {s.read_typetree()['m_ParsedForm']['m_Name'] for s in shaders} == {'Particles/Standard Unlit'}
            assert len({s.path_id for s in shaders}) == 1
            row['duplicateShaderHashes'] = [hashlib.sha256(s.get_raw_data()).hexdigest() for s in shaders]
            matches = matches[:1]
        assert len(matches) == 1""")
exec(audit, namespace)
namespace['main']()

# Use the same native keyword and custom stream routes as the Mystic Realm importer.
routes = root/'tools/battle-system/assets/projectile-shaders'
streams = {r['particle'] for r in json.loads((routes/'vertex-streams.json').read_bytes())['roots']}
programs = json.loads((routes/'routes.json').read_bytes())['programs']
fallbacks = json.loads((routes/'materials.json').read_bytes())['existingProgramRoutes']
audit = json.loads((out/'shader-audit.json').read_bytes())
assert not audit['unresolved']
for material in audit['materials']:
    if material['nativeShader']:
        continue
    keywords = set(material['raw']['m_ValidKeywords'])
    direct = [r for r in programs if set(r['sourceKeywords']) == keywords]
    if direct:
        assert [r['program'] for r in direct] == material['programs']
    else:
        assert sum(set(r['keywords']) == keywords for r in fallbacks) == 1

def mark_dependencies(node):
    if 'material' in node:
        node['reuseDependencies'] = True
    for sprite in node.get('sprites', []):
        if sprite and (root/'client'/sprite['path']).is_file():
            sprite['reuseSprite'] = True
    if 'trail' in node:
        mark_dependencies(node['trail'])
    for child in node.get('children', []):
        mark_dependencies(child)

particles = json.loads((out/'effects-source.json').read_bytes())
for particle in particles:
    key, = (k for k in required_effects if k.split('/')[-1] == particle['name'])
    assert key in streams, key
    particle['originalParticle'] = key
    mark_dependencies(particle)
(out/'effects-source.json').write_text(json.dumps(particles,indent=2),encoding='utf8')
