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
work=client/'Library/GameCLI/ChapterBattles'
data=json.loads((work/'bindings.json').read_bytes())
widgets=client/'Assets/Data/Widgets'
hud=read(widgets/'Battle/UIFight.prefab')
entry=read(widgets/'Battle/UIBattleEntry.prefab')
tip=exported('HomeBuildingItem')[83005]
assert (client/tip['IconPath']).is_file()
assert len(lines(entry,'qualityPreviews'))==len(keys(entry,'previewStageIds'))==25
for row in data['previews']:
    assert row['stage'] in keys(entry,'previewStageIds')
    assert 'm_Name: PreviewMonster'+str(row['preview']) in entry
    assert guid(client/'Assets/Data/Scenes/FirstBattle'/row['model']/'Skeleton.asset') in entry
for row in data['imports']:
    assert digest(client/row['destination'])==row['sha256']
for i in [4,5,6]:
    area=exported('ExploreArea')[i]
    for field in ['MapPath','DetailScene','IconPath']:
        assert (client/area[field]).exists(),area[field]
battles=original('battle')
members=original('monster')
groups=original('monstergroup')
models=exported('FightModel')
events=exported('ExploreRandomEvent')
stages=exported('BattleEntry')
rules=exported('FightRule')
plays=original('skillplay')
effects=widgets/'Battle/RecoveredSkills'
rows=[]
cache={}
fixed=[*range(104001,104031),*range(105001,105031),*range(106001,106009)]
assert [v['ID'] for v in stages.values() if v['Mode']==0][-69:]==[103030,*fixed]
for i in [*fixed, *range(204001,204006), *range(205001,205006),206001,206002,206004]:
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
        assert guid(client/'Assets/Data/Scenes/FirstBattle'/model/'Skeleton.asset') in lines(prefab,'monsterModels')[keys(prefab,'monsterIds').index(j)]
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
    if i>200000:
        event,=[entry for entry in events.values() if entry['BattleID']==i]
        assert event['BattleID']==i and event['ConsumerAvailable']
        row['event']=event
    else:
        assert rules[i]['WinsNeeded']==stage['PassedNeedWinTeamNum']
        assert rules[i]['RewardItemIDs']==[r['Id'] for r in stage['Reward']]
        assert rules[i]['RewardAmounts']==[r['Num'] for r in stage['Reward']]
        row['rewards']=stage['Reward']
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
    if material['name']=='huan_01_zhb':
        assert material['programs']==[10]
        assert 'frac(_Time.yy * _Ani.zw)' in read(widgets/'Battle/SourceBattleParticle.shader')
        assert all('  - '+k+'\n' in native for k in material['raw']['m_ValidKeywords'])
        name='SourceBattleParticle'
    elif variants:
        name=variants[0]['shader'].split('/')[-1]
        # Existing mine materials already use the equivalent program 4 in SourceBattleParticle.
        if material['programs']==[4] and guid(widgets/'Battle/SourceBattleParticle.shader') in native:
            assert all('  - '+k+'\n' in native for k in material['raw']['m_ValidKeywords'])
            name='SourceBattleParticle'
    else:
        name='SourceBattleProjectileParticle'
        assert 'SOURCE_PROGRAM_'+str(material['programs'][0]) in native,material['name']
    assert guid(widgets/'Battle'/(name+'.shader')) in native,material['name']
print('Read back',len(rows),'battles,',len(data['imports']),'original imports, 13 new previews, region 4/5/6 maps.')
Path(__file__).with_name('battle-assets.json').write_text(json.dumps(rows,indent=2,ensure_ascii=False)+'\n',encoding='utf8')

bundles = {}
def record(file):
    assert file.stem.rsplit('_',1)[-1] == hashlib.md5(file.read_bytes()).hexdigest()
    bundles[file.name] = digest(file)
for row in json.loads((work/'effects-imports.json').read_bytes())['bundles']:
    bundle = root/row['path']
    record(bundle)
    assert bundles[bundle.name] == row['sha256']
for name in {r['model'] for rr in data['rooms'].values() for r in rr} | {r['model'] for r in data['previews']}:
    bundle,=(client/'Library/GameCLI/Continuous/cache106').glob('assets_data_spines_'+name+'_*.bundle')
    record(bundle)
for bundle in (root/'tools/explore-system/world-ui/recovery/research/downloaded-bundles').glob('assets_data_models_room_*.bundle'):
    record(bundle)
archive=dict(bundles=dict(sorted(bundles.items())),sourceTables={name:digest(root/'research/config-study/tables'/('tb'+name+'.json'))
    for name in ['battle','battlearea','monster','monstergroup','skillplay','task','chaptertask','adventurerandomevent']},
    inputs={r['destination']:r['sha256'] for r in data['imports']},programs=audit['selectedPrograms'])
Path(__file__).with_name('provenance.json').write_text(json.dumps(archive,indent=2,sort_keys=True)+'\n',encoding='utf8')
