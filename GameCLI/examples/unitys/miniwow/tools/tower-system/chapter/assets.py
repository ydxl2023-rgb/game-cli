import json,sys,subprocess,inspect,importlib.util
from pathlib import Path
root=Path(__file__).resolve().parents[3]
out=root/'client/Library/GameCLI/TowerSystem/mine'
out.mkdir(exist_ok=True,parents=True)
for folder in ['tools/random-dungeon-system','tools/battle-system/assets','tools/hero-system/completion']:
    sys.path.insert(0,str(root/folder))
from prepare_playback_config import original
from prepare_area2 import model_row,digest
import prepare_assets

stage=original('battle')[102001]
members=original('monster')
groups=original('monstergroup')
ids=[m['Id'] for k in ['Normal','Elite'] for g in stage[k+'MonsterGroup'] for m in groups[g]['Monster']]+stage['BossMonster']
assert len(ids)==8 and stage['Scene']=='map_1'
reader=root/'tools/multi-party-battle/b'
probe=out/'measure'
probe.mkdir(exist_ok=True)
project=(reader/'NativeGeometry.csproj').read_text().replace('../../../client/',(root/'client').as_posix()+'/')
(probe/'NativeGeometry.csproj').write_text(project)
source=(reader/'NativeGeometry.cs').read_text()
boss=members[stage['BossMonster'][0]]['Model'][0].split('/')[0]
source=source[:source.index('string[] models')]+'string[] models = { "'+boss+'" };\n        '+source[source.index('var records'):]
source=source.replace('tools/multi-party-battle/b/native-bounds.json',(out/'bounds.json').as_posix())
(probe/'NativeGeometry.cs').write_text(source)
subprocess.run(['dotnet','run','--project',str(probe/'NativeGeometry.csproj'),'-c','Release','--',str(root)],check=True)
bounds=json.loads((out/'bounds.json').read_bytes())['models'][0]
inputs=[]
# Group bosses enter through BattleLaneView.BeginEntrance and have no walk-in cycle.
namespace=dict(model_row.__globals__)
exec(inspect.getsource(model_row).replace('"run"', '"birth","skill","death","evade"'),namespace)
model=namespace['model_row'](stage['BossMonster'][0],members[stage['BossMonster'][0]],bounds,inputs)
model['isBoss']=True
assert 'skill' in {c['name'] for c in bounds['clips']}
prior=json.loads((root/'tools/random-dungeon-system/area2-refs.json').read_bytes())['models']
models=[]
for i in ids[:-1]:
    ref,=[r for r in prior if members[r['id']]['Model']==members[i]['Model']]
    assert members[i]['AttackPlayId']==members[ref['id']]['AttackPlayId']
    models.append(dict(ref,id=i,aliasFromModelId=ref['id'],monsterQuality=members[i]['MonsterQuality'],column=members[i]['Column']))
models.append(model)
prepare_assets.HERE=out
source=inspect.getsource(prepare_assets.rooms).replace("('map_10', 'map_14')","(stage['Scene'],)")
source=source[:source.index('    for entry in read(')]+source[source.index('    write(HERE'):]
namespace=dict(vars(prepare_assets),stage=stage)
exec(source,namespace)
namespace['rooms']()
inputs.extend(json.loads((out/'room-source.json').read_bytes())['imports'])
plays=[]
boss_effects=set()
for p in [members[ids[-1]]['AttackPlayId'],*members[ids[-1]]['Skill']]:
    play=original('skillplay')[p]
    assert not play['FireBullet'] and len(play['Particles'])==1
    cast=play['Particles'][0]['Name']
    hit=play['HitParticle']['Name']
    plays.append(dict(id=p,cast=cast,hit=hit,bullet=''))
    for fx in [cast,hit]:
        if fx.startswith('skill/'):
            boss_effects.add(fx)
        else:
            assert (root/'client/Assets/Data/Widgets/Battle/RecoveredSkills'/(fx+'.prefab')).is_file()
assert len(boss_effects)==3
data=dict(models=models,plays=plays,imports=inputs,existingRooms=[dict(path='Assets/Data/Scenes/Battle/map_2.prefab')])
(out/'bindings.json').write_text(json.dumps(data,indent=2))
print('Boss effects',sorted(boss_effects))

cache=root/'client/Library/GameCLI/Continuous/cache106'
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
