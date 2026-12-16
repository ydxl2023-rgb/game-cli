"""Recover mine scenery, captain and exact area 2 identities using the installed asset tools."""
import hashlib,inspect,json,subprocess,sys
from pathlib import Path

root=Path(__file__).resolve().parents[2]
out=root/'client/Library/GameCLI/MineExpansion'
cache=root/'client/Library/GameCLI/Continuous/cache106'
out.mkdir(exist_ok=True,parents=True)
for folder in ['tools/random-dungeon-system','tools/battle-system/assets','tools/hero-system/completion']:
    sys.path.insert(0,str(root/folder))
from prepare_playback_config import original,exported
from prepare_area2 import model_row,digest
import prepare_assets,UnityPy

b=original('battle')
members=original('monster')
groups=original('monstergroup')
boss=members[b[102007]['BossMonster'][0]]['Model'][0].split('/')[0]
bundle,=cache.glob('assets_data_spines_'+boss+'_*.bundle')
assert hashlib.md5(bundle.read_bytes()).hexdigest()==bundle.stem.split('_')[-1]
base=out/'extracted-resources/assets/data/spines'/boss
base.mkdir(exist_ok=True,parents=True)
for obj in UnityPy.load(str(bundle)).objects:
    kind=obj.type.name
    if kind=='TextAsset':
        name=obj.peek_name()
        (base/(name+('.txt' if name.endswith('.atlas') else '.bytes'))).write_bytes(obj.read().m_Script.encode('utf8','surrogateescape'))
    elif kind=='Texture2D':
        obj.read().image.save(base/(boss+'.png'))
    elif kind=='MonoBehaviour' and obj.peek_name().endswith('_SkeletonData'):
        (base/(boss+'_skeletondata.asset.json')).write_text(json.dumps(obj.read_typetree()))
    elif kind in ('GameObject','Transform','MeshRenderer'):
        path=base/'_subassets'/kind/(str(obj.path_id)+'__source.json')
        if obj.peek_name()==boss:
            path=base/(boss+'.prefab.json')
        path.parent.mkdir(exist_ok=True,parents=True)
        path.write_text(json.dumps(obj.read_typetree()))
reader=root/'tools/multi-party-battle/b'
probe=out/'measure'
probe.mkdir(exist_ok=True)
project=(reader/'NativeGeometry.csproj').read_text().replace('../../../client/',(root/'client').as_posix()+'/')
(probe/'NativeGeometry.csproj').write_text(project)
source=(reader/'NativeGeometry.cs').read_text()
source=source[:source.index('string[] models')]+'string[] models = { "'+boss+'" };\n        '+source[source.index('var records'):]
source=source.replace('tools/multi-party-battle/b/native-bounds.json',(out/'bounds.json').as_posix())
(probe/'NativeGeometry.cs').write_text(source)
subprocess.run(['dotnet','run','--project',str(probe/'NativeGeometry.csproj'),'-c','Release','--',str(out)],check=True)
bounds=json.loads((out/'bounds.json').read_bytes())['models'][0]
inputs=[]
namespace=dict(model_row.__globals__,root=out)
exec(inspect.getsource(model_row).replace('"run"', '"birth","skill","death","evade"'),namespace)
captain=namespace['model_row'](50019,members[50019],bounds,inputs)
captain['isBoss']=True
prior=json.loads((root/'tools/random-dungeon-system/area2-refs.json').read_bytes())['models']
old=json.loads((root/'client/Library/GameCLI/TowerSystem/mine/bindings.json').read_bytes())['models'][-1]
rooms={s:[] for s in ('map_1','map_2','map_12','map_13')}
previews=[]
for stage in [*range(102002,102013),*range(202002,202005)]:
    r=b[stage]
    ids=[m['Id'] for k in ['Normal','Elite'] for g in r[k+'MonsterGroup'] for m in groups[g]['Monster']]+r['BossMonster']
    for i in ids:
        m=members[i]
        ref,=[v for v in prior+[old,captain] if members[v['id']]['Model']==m['Model']]
        assert members[ref['id']]['AttackPlayId']==m['AttackPlayId']
        rooms[r['Scene']].append(dict(ref,id=i,aliasFromModelId=ref['id'] if ref['id']!=50019 else 0,
                                   column=m['Column'],monsterQuality=m['MonsterQuality'],isElite=m['MonsterQuality']['name']=='Elite'))
    if r['MonsterShow']:
        previews.append(dict(stage=stage,preview=r['MonsterShow'],model=members[r['MonsterShow']]['Model'][0].split('/')[0],
            offset=(r['Transform'][0]-b[201001]['Transform'][0])*1.5,scale=r['Transform'][1]/b[201001]['Transform'][1]))
prepare_assets.HERE=out
source=inspect.getsource(prepare_assets.rooms).replace("('map_10', 'map_14')","('map_12', 'map_13')")
source=source[:source.index('    for entry in read(')]+source[source.index('    write(HERE'):]
namespace=dict(vars(prepare_assets))
exec(source,namespace)
namespace['rooms']()
inputs.extend(json.loads((out/'room-source.json').read_bytes())['imports'])
plays=[]
boss_effects=set()
for p in [members[50019]['AttackPlayId'],*members[50019]['Skill']]:
    play=original('skillplay')[p]
    cast=play['Particles'][0]['Name']
    hit=(play['HitParticle'] or {}).get('Name','')
    bullet=play['BulletParam']['Particle']
    plays.append(dict(id=p,cast=cast,hit=hit,bullet=bullet))
    boss_effects.update(filter(None,(cast,hit,bullet)))
assert len(boss_effects)==5
data=dict(rooms=rooms,previews=previews,plays=plays,imports=inputs,existingRooms=[dict(path='Assets/Data/Scenes/Battle/map_1.prefab')])
(out/'bindings.json').write_text(json.dumps(data,indent=2))
fxdir='Assets/Data/Widgets/Battle/RecoveredSkills'
import hashlib
for key in boss_effects:
    bundle,=cache.glob('assets_data_effects_prefabs_'+key.replace('/','_')+'_'+'?'*32+'.bundle')
    assert hashlib.md5(bundle.read_bytes()).hexdigest()==bundle.stem.split('_')[-1]
subprocess.run([sys.executable,str(root/'tools/prebattle-fidelity/collect-effects.py'),*sorted(boss_effects),
    '--folder',fxdir,'--bundle-directory',str(cache),'--mesh-identity-paths','--output-root',str(out/'staging'),
    '--evidence-prefix',str(out/'effects')],check=True)
import UnityPy
effects=json.loads((out/'effects-imports.json').read_bytes())
tex,=[root/b['path'] for b in effects['bundles'] if 'assets_data_effects_textures_' in b['path']]
env=UnityPy.load(str(tex))
samplers={str(obj.path_id):obj.read_typetree()['m_TextureSettings'] for obj in env.objects
    if obj.type.name=='Texture2D' and str(obj.path_id) in {a['path_id'] for a in effects['assets']}}
for asset in effects['assets']:
    path=out/'staging/client'/asset['destination']
    assert asset['sha256']==digest(path)
    if (root/'client'/asset['destination']).exists():
        assert asset['sha256']==digest(root/'client'/asset['destination'])
        continue
    row=dict(asset,source=str(path),kind=asset['type'])
    if asset['type']=='Texture2D':
        row['sampler']=samplers[asset['path_id']]
    inputs.append(row)
(out/'bindings.json').write_text(json.dumps(data,indent=2))

import audit_shaders
audit_shaders.HERE=out
namespace=dict(vars(audit_shaders))
audit=inspect.getsource(audit_shaders.main).replace("HERE / 'SourceBattleFoundationParticle.shader'",
    "SOURCE / 'client/Assets/Data/Widgets/Battle/SourceBattleParticle.shader'").replace(
    'Assets/Data/Widgets/Battle/SourceBattleFoundationParticle.shader','Assets/Data/Widgets/Battle/SourceBattleParticle.shader')
exec(audit,namespace)
namespace['main']()

