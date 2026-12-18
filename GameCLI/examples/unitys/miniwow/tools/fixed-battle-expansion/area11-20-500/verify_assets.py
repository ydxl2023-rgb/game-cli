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
digest=lru_cache(None)(digest)
read=lru_cache(None)(read)
work=client/'Library/GameCLI/DFIX500Assets'
data=json.loads((work/'bindings.json').read_bytes())
widgets=client/'Assets/Data/Widgets'
hud=read(widgets/'Battle/UIFight.prefab')
for row in data['imports']:
    assert digest(client/row['destination'])==row['sha256']
for i in range(11,21):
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

@lru_cache(None)
def skeleton(name):
    directory=client/'Assets/Data/Scenes/FirstBattle'/name
    for filename in ('Skeleton.asset','MysticSkeleton.asset'):
        asset=directory/filename
        if asset.exists() and abs(float(re.search(r'^  scale: (.*)$',read(asset),re.M)[1])-bounds[name]['scale'])<1e-7:
            return asset
    raise AssertionError('No source scale for '+name)

rows=[]
cache={}
areas=original('battlearea')
fixed=[i for a in range(11,21) for i in areas[a]['Boss']]
skills=original('heroskill')
def play_ids(j):
    return [members[j]['AttackPlayId'],*[skills[s]['PlayId'] for s in members[j]['Skill']]]
assert len(fixed)==500

assert [v['ID'] for v in stages.values() if v['Mode']==0][-501:]==[areas[10]['Boss'][-1],*fixed]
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
        for play in play_ids(j):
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
        for play in play_ids(j):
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
import subprocess
from repair_materials import routes as variants_by_source

def material_file(material):
    name=material['name']
    if name in variants_by_source:
        assert material['programs']==[variants_by_source[name]]
        name+='_SourceProgram'+str(variants_by_source[name])
    return effects/(name+'.mat')

def verify_legacy(path):
    baseline=subprocess.check_output(['git','show','9421c12bc:./'+path.relative_to(root).as_posix()],cwd=root)
    assert baseline.decode('utf8').splitlines()==read(path).splitlines(),path

for material in audit['materials']:
    native=read(material_file(material))
    if material['nativeShader']:
        assert material['name']=='Default-ParticleSystem'
        assert len(material['duplicateSources'])==26
        continue
    assert len(material['programs'])==1
    variants=[row for row in fallbacks if set(row['keywords'])==set(material['raw']['m_ValidKeywords'])]
    if material['name'] in variants_by_source:
        verify_legacy(effects/(material['name']+'.mat'))
    if material['programs'][0] in (4,146) and guid(widgets/'Battle/SourceBattleParticle.shader') in native:
        # Legacy matches program 4 (clamp) or 146 (animated UV and UI clip).
        verify_legacy(material_file(material))
        assert set(material['raw']['m_ValidKeywords'])==set(re.findall('^  - ([A-Z_]+)$',native,re.M))
        name='SourceBattleParticle'
    elif variants:
        name=variants[0]['shader'].split('/')[-1]
    else:
        name='SourceBattleProjectileParticle'
        assert 'SOURCE_PROGRAM_'+str(material['programs'][0]) in native,material['name']
    assert guid(widgets/'Battle'/(name+'.shader')) in native,material['name']
    for slot,path in material['textures'].items():
        if slot in ('_MainTex','_DissolveSrc') and (slot=='_MainTex' or material['programs']==[66]):
            assert guid(client/path) in native,(material['name'],slot)

import csv, math, subprocess
sys.path.insert(0,str(root/'research/python-libs'))
sys.path.insert(0,str(root/'tools/full-game-gap-audit'))
import UnityPy
from asset_sources import manifest
packages=manifest(root/'research/chapter-two-original/DefaultPackage_106.202611191278.bytes')
cache_dir=client/'Library/GameCLI/Continuous/cache106'
bundles={}
resources=[]
tracked=set(subprocess.check_output(['git','ls-tree','-r','--name-only','9421c12bc','client/Assets/Data'],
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
    oldpath=room if room.relative_to(root).as_posix() in tracked else client/'Assets/Data/Scenes/Battle/map_30.prefab'
    old=subprocess.check_output(['git','show','9421c12bc:./'+oldpath.relative_to(root).as_posix()],
                                cwd=root,encoding='utf8')
    if oldpath==room:
        ref=subprocess.check_output(['git','show','9421c12bc:./'+room.relative_to(root).as_posix()+'.meta'],cwd=root,encoding='utf8')
        assert guid(room) in ref
    for field in ['blockSounds','missSounds','criticalSounds','heroDeathSounds','heroFleeSounds','soundKeys','soundClips','buffParticleKeys','buffParticlePrefabs','monsterModels','textPoints','buffPoints','footPoints','upPoints','nativeMeshScales',
                  'nativeMeshRotations','nativeMeshPositions','sourceCastEffects','sourceHitEffects',
                  'sourceProjectileEffects','sourceParticleKeys','sourceParticlePrefabs']:
        assert lines(old,field)==lines(prefab,field)[:len(lines(old,field))],field
    for field in ['monsterIds','textModelIds','nativeModelIds','sourceEffectKeys']:
        assert keys(old,field)==keys(prefab,field)[:len(keys(old,field))],field
    assert keys(prefab,'voicedHeroIds')==keys(old,'voicedHeroIds')
    assert '  reactionVolume: 0.5' in prefab
    assert guid(client/'Assets/Data/Scenes/FirstBattle/Effects/ef_guai_dead.prefab') in re.search(r'^  defeatDebris: (.*)$',prefab,re.M)[1]
    for field in ['battleAudio','laneCamera','rooms']:
        assert re.search('  '+field+r': {fileID: -?[1-9]',prefab)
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
    paths={p['hitPath'] for p in data['plays'] if p['hit']==key and p.get('hitPath')}
    target=client/next(iter(paths)) if paths else effects/(key.split('/')[-1]+'.prefab')
    add('effect',source,origin,target,' '.join(map(str,ids)))

dependencies=json.loads((work/'effects-imports.json').read_bytes())
cabs={}
for row in dependencies['bundles']:
    file=bundle(Path(row['path']).stem.rsplit('_',1)[0])
    assert bundles[file.name]==row['sha256']
    for obj in UnityPy.load(str(file)).objects:
        cabs[obj.assets_file.name]=file

for material in audit['materials']:
    target=material_file(material)
    consumers={c['effect'] for c in material['consumers']}
    for effect in consumers:
        native=read(effects/(effect+'.prefab'))
        assert guid(target) in native,(effect,target)
        if material['name'] in variants_by_source:
            assert guid(effects/(material['name']+'.mat')) not in native,(effect,target)
    identity=material['identity']
    add('material',cabs[identity['cab']],identity['cab']+'/'+identity['pathId'],target,' '.join(sorted(consumers)))
for item in dependencies['assets']:
    target=client/item['destination']
    assert digest(target)==item['sha256']
    used=[r[4] for r in resources if r[0] in ('material','effect') and guid(target) in read(client/r[4])]
    if not used:
        # Original serialized materials retain editor-only texture slots even
        # when the selected compiled program declares no such sampler.
        inactive=[(m,key) for m in audit['materials'] for key,path in m['textures'].items()
                  if path==item['destination']]
        assert inactive,target
        for m,key in inactive:
            assert len(m['programs'])==1 and key in ('_DissolveSrc','_DissolveSrc2','_Tex2','_Tex3','_UVNoiseTex'),(target,key,m['programs'])
            program=str(m['programs'][0])
            assert not re.search(r'sampler2D\s+'+re.escape(key)+r'\s*;', read(work/('shader-source/program-'+program+'.glsl'))),(target,key,program)
            used.append('inactive-program'+program+':'+m['name']+':'+key)
    add(item['type'],cabs[item['source_file']],item['source_file']+'/'+item['path_id'],target,
        ' '.join(Path(path).name for path in sorted(used)))

# Re-decode all thirteen source graphs, independent of the subset prepared for import.
import inspect
sys.path.insert(0,str(root/'tools/battle-system/assets'))
import prepare_assets
scope=dict(vars(prepare_assets), HERE=work/'verify', SOURCE=root)
decoder=inspect.getsource(prepare_assets.rooms).replace("('map_10', 'map_14')",repr(tuple(data['rooms'])))
decoder=decoder[:decoder.index('    for entry in read(')]+decoder[decoder.index('    write(HERE'):]
exec(decoder.replace('tools/explore-system/world-ui/recovery/research/downloaded-bundles',
                     'client/Library/GameCLI/Continuous/cache106'),scope)
scope['rooms']()
graphs=json.loads((work/'verify/room-source.json').read_bytes())
scenes=[]
audio=original('monstersound')[30002]
assert all(members[j]['SoundID']==30002 for r in rows for j in r['members'])
clips={'blockSounds':audio['BlockSound'],'missSounds':audio['MissSound'],'criticalSounds':audio['CritSound']}
assert audio['MissSound']==audio['EvadeSound']
audio_bundle=bundle('assets_data_audios_sound')
audio_sources=UnityPy.load(str(audio_bundle)).container
for group,names in clips.items():
    for name in names:
        origin,=[p for p in audio_sources if Path(p).stem.lower()==name.lower()]
        target=widgets/'Battle/Sounds'/(name+'.wav')
        add('sound',audio_bundle,origin,target,group)

def walk(node):
    yield node
    for child in node['children']:
        yield from walk(child)

def joined(seq):
    return '|'.join(map(str,seq))

for graph in graphs['rooms']:
    room=client/graph['destination']
    prefab=cache[room]
    for group,names in clips.items():
        assert [guid(widgets/'Battle/Sounds'/(name+'.wav')) for name in names]==re.findall(r'guid: (\w+)', '\n'.join(lines(prefab,group)))
    used=[]
    for field,group in [('mesh','meshes'),('materials','materials')]:
        indices=set()
        for node in walk(graph):
            if field in node:
                indices.update([node[field]] if field=='mesh' else node[field])
        assert indices
        for key in sorted(indices):
            item,=[r for r in graphs[group] if r['id']==key]
            target=client/item['destination']
            assert guid(target) in prefab,(room,target)
            used.append(target.name)
            add(field,bundle('assets_data_models_room_'+('mesh' if field=='mesh' else 'material')),key,target,room.stem)
            for path in item.get('textures',{}).values():
                texture=client/path
                entry,=[r for r in graphs['imports'] if r['destination']==path]
                assert guid(texture) in read(target) and digest(texture)==entry['sha256']
                used.append(texture.name)
                add('terrain',bundle('assets_data_models_room_textures'),entry['cab']+'/'+entry['pathId'],texture,target.name)
    for field,node in [('heroTeamPosition','team_0'),('enemyTeamPosition','team_1')]:
        position,=[c['position'] for c in graph['children'] if c['name']==node]
        line=re.search('^  '+field+': (.*)$',prefab,re.M)[1]
        for axis,value in position.items():
            assert math.isclose(float(re.search(axis+r': ([^,}]+)',line)[1]),value,abs_tol=1e-6)
    stages_here=[r['stage'] for r in rows if r['room']==graph['destination']]
    scenes.append(dict(scene=room.stem,source='assets/data/models/room/'+room.name,
        cab=graph['sourceIdentity']['cab'],target=graph['destination'],guid=guid(room),sha256=digest(room),
        status='reuse' if room.relative_to(root).as_posix() in tracked else 'new',
        stages=joined(stages_here),count=len(stages_here),dependencies=joined(used),
        newIdentities=len(data['rooms'][room.stem]),reactionClips=6,
        nativeCheck='HUD,teams,mesh,material,texture,models,mounts,plays,audio',runtime='see ACCEPTANCE.md'))

skillrows=[]
formal=exported('FightPlay')
source_effects=original('heroskilleffect')
for binding in sorted(data['plays'],key=lambda r:r['id']):
    p=binding['id']
    record=plays[p]
    consumers=[m for group in data['rooms'].values() for m in group if p in play_ids(m['id'])]
    names=sorted({m['model'] for m in consumers})
    active=sorted({s for m in consumers for s in members[m['id']]['Skill'] if skills[s]['PlayId']==p})
    effect_ids=[e for s in active for e in skills[s]['Effects']]
    assert all(source_effects[e]['Effect']['$type'].endswith('EffectPercentValue') for e in effect_ids)
    animation,=record['Animations']
    assert not record['Sounds']
    assert formal[p]['Clip']==animation['Name'],p
    clips_here=[]
    for name in names:
        clip,=[c for c in bounds[name]['clips'] if c['name']==animation['Name']]
        clips_here.append(clip)
    skillrows.append(dict(play=p,type='active' if active else 'attack',skills=joined(active),
        effects=joined(effect_ids),buffs='none',clip=animation['Name'],duration=animation['Time'],
        eventCount=sum(len(c['events']) for c in clips_here),hitTimes=joined(record['HitTimes']),
        cast=binding['cast'],hit=binding['hit'],projectile=binding['bullet'],
        bullet=json.dumps(record['BulletParam'],separators=(',',':')),sounds='none',reactions=30002,
        rooms=joined(binding['rooms']),models=joined(names),consumers=joined(m['id'] for m in consumers),
        binding='checked',runtime='see ACCEPTANCE.md'))

# Compare the native Editor pass with source geometry and animation measurements.
native_dir=client/'Library/GameCLI/Fixed500'
sample=json.loads((native_dir/'fixed-late-sample.json').read_bytes())
assert sample['ok'] and sample['operation']=='fixed-late-sample'
runtime=sample['result']
assert set(runtime)=={'skeletons',*data['rooms']}
for room,models_here in data['rooms'].items():
    assert runtime[room]['loads']==2 and runtime[room]['identities']==len(models_here)
    assert runtime[room]['meshes']>0
native_clips=runtime['skeletons']
assert len(native_clips)==len(bounds)==81
for name,record in bounds.items():
    played=native_clips[skeleton(name).relative_to(client).as_posix()]
    assert set(played)=={clip['name'] for clip in record['clips']}
    for clip in record['clips']:
        observed=played[clip['name']]
        assert observed['events']==clip['events']
        assert math.isclose(observed['duration'],clip['duration'],abs_tol=1e-7)
assert sum(len(v) for v in native_clips.values())==434
repair=json.loads((native_dir/'fixed-late-material-apply.json').read_bytes())
assert repair['ok'] and len(repair['result'])==5
assert sum(row['slots'] for row in repair['result'].values())==6
for name,row in repair['result'].items():
    assert read(effects/(name+'.prefab')).count(guid(client/row['material']))==row['slots']

unique={}
for row in resources:
    old=unique.setdefault(row[5],row)
    assert old[:7]==row[:7], (old,row)
    old[7]=' '.join(sorted(set((old[7]+' '+row[7]).split())))
resources=list(unique.values())
assert len(rows)==500 and len(scenes)==13 and len(skillrows)==95
for file,records in [('scenes',scenes),('skills',skillrows)]:
    with Path(__file__).with_name(file+'.csv').open('w',newline='',encoding='utf-8-sig') as out:
        writer=csv.DictWriter(out,list(records[0]))
        writer.writeheader()
        writer.writerows(records)

with Path(__file__).with_name('resources.csv').open('w',newline='',encoding='utf-8-sig') as out:
    writer=csv.writer(out)
    writer.writerow('kind bundle bundleSHA256 source target GUID targetSHA256 binding status runtime'.split())
    writer.writerows(resources)
archive=dict(bundles=bundles,stages=rows,programs=audit['selectedPrograms'],
             models=json.loads((work/'bounds.json').read_bytes())['models'])
Path(__file__).with_name('provenance.json').write_text(json.dumps(archive,indent=2)+'\n',encoding='utf8')
print(len(rows),'stages,',len(bundles),'bundles,',len(resources),'assets,',
      sum(r[8]=='new' for r in resources),'new, programs',audit['selectedPrograms'])



