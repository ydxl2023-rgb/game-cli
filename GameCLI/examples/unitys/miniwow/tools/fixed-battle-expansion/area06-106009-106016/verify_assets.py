"""Read back installed encounter assets without operating Unity or a user profile."""
import hashlib,json,sys
from pathlib import Path
from functools import lru_cache
root=Path(__file__).resolve().parents[3]
sys.path.insert(0,str(root/'tools/random-dungeon-system'))
sys.path.insert(0,str(root/'tools/hero-system/completion'))
from verify_area2 import read,keys,lines,guid,digest,client
from prepare_playback_config import original,exported
keys=lru_cache(None)(keys)
lines=lru_cache(None)(lines)
guid=lru_cache(None)(guid)
work=client/'Library/GameCLI/FixedBattles'
data=json.loads((work/'bindings.json').read_bytes())
widgets=client/'Assets/Data/Widgets'
hud=read(widgets/'Battle/UIFight.prefab')
for row in data['imports']:
    assert digest(client/row['destination'])==row['sha256']
for i in [6]:
    area=exported('ExploreArea')[i]
    for field in ['MapPath','DetailScene','IconPath']:
        assert (client/area[field]).exists(),area[field]
battles=original('battle')
members=original('monster')
groups=original('monstergroup')
models=exported('FightModel')
stages=exported('BattleEntry')
rules=exported('FightRule')
plays=original('skillplay')
effects=widgets/'Battle/RecoveredSkills'
import re
bounds={row['model']:row for row in json.loads((work/'bounds.json').read_bytes())['models']}

def skeleton(name):
    directory=client/'Assets/Data/Scenes/FirstBattle'/name
    for filename in ('Skeleton.asset','MysticSkeleton.asset'):
        asset=directory/filename
        if asset.exists() and float(re.search(r'^  scale: (.*)$',read(asset),re.M)[1])==bounds[name]['scale']:
            return asset
    raise AssertionError('No source scale for '+name)

rows=[]
cache={}
fixed=list(range(106009,106017))
assert [v['ID'] for v in stages.values() if v['Mode']==0][-9:]==[106008,*fixed]
for i in fixed:
    stage=battles[i]
    room=client/rules[i]['RoomPath']
    assert room.stem==stage['Scene']
    assert guid(room) in lines(hud,'stageRooms')[lines(hud,'roomPaths').index('  - '+rules[i]['RoomPath'])]
    if room not in cache:
        cache[room]=read(room)
    prefab=cache[room]
    ids=[m['Id'] for k in ['Normal','Elite'] for g in stage[k+'MonsterGroup'] for m in groups[g]['Monster']]+stage['BossMonster']
    for key,fields in [('monsterIds',['monsterModels']),('textModelIds',['textPoints','buffPoints','footPoints','upPoints']),
                       ('nativeModelIds',['nativeMeshPositions','nativeMeshRotations','nativeMeshScales']),
                       ('sourceEffectKeys',['sourceCastEffects','sourceHitEffects','sourceProjectileEffects'])]:
        for field in fields:
            assert len(keys(prefab,key))==len(lines(prefab,field)),(i,key,field)
    for j in ids:
        model=members[j]['Model'][0].split('/')[0]
        assert guid(skeleton(model)) in lines(prefab,'monsterModels')[keys(prefab,'monsterIds').index(j)]
        assert j in keys(prefab,'nativeModelIds') and j in keys(prefab,'textModelIds') and models[j]['DisplayHeight']>0
        for play in [members[j]['AttackPlayId'],*members[j]['Skill']]:
            p=plays[play]
            idx=keys(prefab,'sourceEffectKeys').index(play)
            for field,name in [('sourceCastEffects',(p['Particles'] or [{}])[0].get('Name')),
                               ('sourceHitEffects',(p['HitParticle'] or {}).get('Name')),
                               ('sourceProjectileEffects',(p['BulletParam'] or {}).get('Particle'))]:
                if name:
                    binding,=[v for v in data['plays'] if v['id']==play]
                    if field=='sourceHitEffects' and 'hitPath' in binding:
                        ref=guid(client/binding['hitPath'])
                    else:
                        ref=guid(effects/(name.split('/')[-1]+'.prefab'))
                    assert ref in lines(prefab,field)[idx],(i,play,field,name)
    assert len(ids)==(8 if stage['BossMonster'] else 7)
    for j in ids:
        for play in [members[j]['AttackPlayId'],*members[j]['Skill']]:
            if not plays[play]['Particles']:
                continue
            name=plays[play]['Particles'][0]['Name']
            idx=lines(prefab,'sourceParticleKeys').index('  - '+name)
            assert guid(effects/(name.split('/')[-1]+'.prefab')) in lines(prefab,'sourceParticlePrefabs')[idx]
    row=dict(stage=i,room=rules[i]['RoomPath'],sha256=digest(room),guid=guid(room),members=ids,
             requiredWins=rules[i]['WinsNeeded'],power=stage['RecommendPower'],task=stages[i]['TutorialTaskID'])
    assert rules[i]['WinsNeeded']==stage['PassedNeedWinTeamNum']
    assert rules[i]['RewardItemIDs']==[r['Id'] for r in stage['Reward']]
    assert rules[i]['RewardAmounts']==[r['Num'] for r in stage['Reward']]
    rows.append(row)
audit=json.loads((work/'shader-audit.json').read_bytes())
assert not audit['unresolved']
routes=root/'tools/battle-system/assets/projectile-shaders'
fallbacks=json.loads((routes/'materials.json').read_bytes())['existingProgramRoutes']
for material in audit['materials']:
    native=read(effects/(material['name']+'.mat'))
    if material['nativeShader']:
        continue
    assert len(material['programs'])==1
    variants=[row for row in fallbacks if set(row['keywords'])==set(material['raw']['m_ValidKeywords'])]
    if variants:
        name=variants[0]['shader'].split('/')[-1]
    else:
        name='SourceBattleProjectileParticle'
        assert 'SOURCE_PROGRAM_'+str(material['programs'][0]) in native,material['name']
    assert guid(widgets/'Battle'/(name+'.shader')) in native,material['name']

import csv, math, subprocess
sys.path.insert(0,str(root/'research/python-libs'))
sys.path.insert(0,str(root/'tools/full-game-gap-audit'))
import UnityPy
from asset_sources import manifest
packages=manifest(root/'research/chapter-two-original/DefaultPackage_106.202611191278.bytes')
cache_dir=client/'Library/GameCLI/Continuous/cache106'
bundles={}
resources=[]
tracked=set(subprocess.check_output(['git','ls-tree','-r','--name-only','01f4490d','client/Assets/Data'],
    cwd=root,encoding='utf8').splitlines())

@lru_cache(None)
def bundle(key):
    md,size=packages[key+'.bundle']
    file=cache_dir/(key+'_'+md+'.bundle')
    assert file.stat().st_size==size and hashlib.md5(file.read_bytes()).hexdigest()==md
    bundles[file.name]=digest(file)
    return file

def add(kind,source,origin,destination,binding):
    existing=destination.relative_to(root).as_posix() in tracked
    resources.append([kind,source.name,bundles[source.name],origin,destination.relative_to(client).as_posix(),
                      guid(destination),digest(destination),binding,'reuse' if existing else 'new','see ACCEPTANCE.md'])

def verify_vector(field,idx,source):
    raw=lines(prefab,field)[idx]
    for axis,v in source.items():
        value=float(re.search(axis+r': ([^,}]+)',raw)[1])
        assert math.isclose(value,v,abs_tol=1e-6),(field,idx,axis,value,v)

for room,prefab in cache.items():
    source=bundle('assets_data_models_room')
    origin='assets/data/models/room/'+room.name
    assert origin in UnityPy.load(str(source)).container
    add('room',source,origin,room,'UIFight.stageRooms + roomPaths')
    old=subprocess.check_output(['git','show','01f4490d:./'+room.relative_to(root).as_posix()],
                                cwd=root,encoding='utf8')
    for field in ['monsterModels','textPoints','buffPoints','footPoints','upPoints','nativeMeshScales',
                  'nativeMeshRotations','nativeMeshPositions','sourceCastEffects','sourceHitEffects',
                  'sourceProjectileEffects','sourceParticleKeys','sourceParticlePrefabs']:
        assert lines(old,field)==lines(prefab,field)[:len(lines(old,field))],field
    for field in ['monsterIds','textModelIds','nativeModelIds','sourceEffectKeys']:
        assert keys(old,field)==keys(prefab,field)[:len(keys(old,field))],field
    for member in data['rooms'][room.stem]:
        identity=member['id']
        assert math.isclose(models[identity]['DisplayHeight'],member['displayHeight'],abs_tol=1e-6)
        for field,src in [('textPoints','text'),('buffPoints','center'),('footPoints','foot'),('upPoints','up')]:
            verify_vector(field,keys(prefab,'textModelIds').index(identity),member[src])
        for field,src in [('nativeMeshScales','scale'),('nativeMeshRotations','rotation'),('nativeMeshPositions','position')]:
            verify_vector(field,keys(prefab,'nativeModelIds').index(identity),member['mesh'][src])

for suffix in ['_material','_mesh','_textures']:
    bundle('assets_data_models_room'+suffix)

for name in sorted({m['model'] for group in data['rooms'].values() for m in group}):
    source=bundle('assets_data_spines_'+name)
    folder=client/'Assets/Data/Scenes/FirstBattle'/name
    origin='assets/data/spines/'+name+'/'+name
    env=UnityPy.load(str(source))
    assert origin+'.prefab' in env.container
    use=' '.join(str(m['id']) for group in data['rooms'].values() for m in group if m['model']==name)
    add('skeleton',source,origin+'.prefab',skeleton(name),use)
    for target,asset in [(skeleton(name).name,'Atlas.asset'),(skeleton(name).name,name+'.skel.bytes'),
                         ('Atlas.asset',name+'.atlas.txt'),('Atlas.asset','Skeleton.mat'),('Skeleton.mat',name+'.png')]:
        assert guid(folder/asset) in read(folder/target)
        add('spine',source,'assets/data/spines/'+name+'/',folder/asset,name+'/'+target)

effect_sources={}
for play in data['plays']:
    for key in filter(None,[play['cast'],play['hit'],play['bullet']]):
        effect_sources.setdefault(key,[]).append(play['id'])
for key,ids in sorted(effect_sources.items()):
    source=bundle('assets_data_effects_prefabs_'+key.replace('/','_'))
    origin='assets/data/effects/prefabs/'+key+'.prefab'
    assert origin in UnityPy.load(str(source)).container
    add('effect',source,origin,effects/(key.split('/')[-1]+'.prefab'),' '.join(map(str,ids)))

dependencies=json.loads((work/'effects-imports.json').read_bytes())
cabs={}
for row in dependencies['bundles']:
    file=bundle(Path(row['path']).stem.rsplit('_',1)[0])
    assert bundles[file.name]==row['sha256']
    for obj in UnityPy.load(str(file)).objects:
        cabs[obj.assets_file.name]=file

for material in audit['materials']:
    target=effects/(material['name']+'.mat')
    consumers={c['effect'] for c in material['consumers']}
    for effect in consumers:
        assert guid(target) in read(effects/(effect+'.prefab')),effect
    identity=material['identity']
    add('material',cabs[identity['cab']],identity['cab']+'/'+identity['pathId'],target,' '.join(sorted(consumers)))
for item in dependencies['assets']:
    target=client/item['destination']
    assert digest(target)==item['sha256']
    used=[r[4] for r in resources if r[0] in ('material','effect') and guid(target) in read(client/r[4])]
    assert used,target
    add(item['type'],cabs[item['source_file']],item['source_file']+'/'+item['path_id'],target,
        ' '.join(Path(path).name for path in sorted(used)))

with Path(__file__).with_name('resources.csv').open('w',newline='',encoding='utf-8-sig') as out:
    writer=csv.writer(out)
    writer.writerow('kind bundle bundleSHA256 source target GUID targetSHA256 binding status runtime'.split())
    writer.writerows(resources)
archive=dict(bundles=bundles,stages=rows,programs=audit['selectedPrograms'],
             models=json.loads((work/'bounds.json').read_bytes())['models'])
Path(__file__).with_name('provenance.json').write_text(json.dumps(archive,indent=2)+'\n',encoding='utf8')
print(len(rows),'stages,',len(bundles),'bundles,',len(resources),'assets,',
      sum(r[8]=='new' for r in resources),'new, programs',audit['selectedPrograms'])
