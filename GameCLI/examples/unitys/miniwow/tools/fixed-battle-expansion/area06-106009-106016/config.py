"""Build the incremental D-FIX area 6 workbook plan from the original stages and measured assets."""
import csv,json,sys,struct
assert __debug__
from pathlib import Path
root=Path(__file__).resolve().parents[3]
work=root/'client/Library/GameCLI/FixedBattles'
sys.path.insert(0,str(root/'tools/hero-system/completion'))
sys.path.insert(0,str(root/'tools/explore-system/configuration'))
from prepare_playback_config import original,exported,play_fields,new_play,monster_speed,projectile
import prepare_playback_config
if '--staged' in sys.argv:
    prepare_playback_config.BYTES=root/'client/Library/SceneConfigExport/output/json'
data=json.loads((work/'bindings.json').read_bytes())
tables=['FightModel','FightModelSkill','FightRule','FightWave','FightLane','FightPlay','BattleEntry','FightSettlement','CommonText']
rows={k:[] for k in tables}
base={k:exported(k) for k in tables}
skills=exported('FightSkill')
stages=original('battle')
settlements=exported('FightSettlement')
groups=original('monstergroup')
monsters=original('monster')
attributes=original('attribute')
fixed=range(106009,106017)
area=original('battlearea')[6]
assert area['Boss'][8:16]==list(fixed)
assert exported('ExploreArea')[6]['BossIDs']==area['Boss']
assert (area['FixedBossLocation']['X'],area['FixedBossLocation']['Y'])==(553,536)
assert area['AreaDesc'] and not area['AreaDescNPC']
description=dict(ID='TEXT_BATTLE_AREA_DESCRIPTION_6',NumID=18510006,Context=area['AreaDesc'])
rows['CommonText'].append(description)
models={}
native={}
plays=original('skillplay')
sounds=original('monstersound')
projectiles=exported('FightProjectile')
monsters_csv=[]
battles_csv=[]
for room in data['rooms'].values():
    for binding in room:
        binding['displayHeight']=float(format(binding['displayHeight'],'.15g'))
for room,bindings in data['rooms'].items():
    for binding in bindings:
        i=binding['id']
        m=monsters[i]
        assert binding['model']==m['Model'][0].split('/')[0] and binding['displayHeight']>0
        assert i not in native and binding['column']==m['Column']
        native[i]=(room,binding)
        stats={r['AttributeID']:r['Min'] for r in m['BaseAttributeRange']}
        skill=skills[m['Skill'][0]] if m['Skill'] else None
        assert binding['isBoss']==bool(skill)
        models[i]=dict(base['FightModel'][30428 if not skill else 50013],ID=i,
            SkillID=m['Skill'][0] if skill else 0,SkillRounds=skill['Cooldown'] if skill else 0,
            InitialSkillRound=skill['InitCooldown'] if skill else 0,AttackPlayID=m['AttackPlayId'],
            SkillPlayID=skill['PlayID'] if skill else 0,DisplayHeight=binding['displayHeight'],
            Column=m['Column'],Level=m['MonsterLevel'],IsElite=m['MonsterQuality']['name']=='Elite',
            IsBoss=m['MonsterQuality']['name']=='Boss',EnemyHealth=stats[4101],EnemyArmor=stats[4107],
            EnemyAttack=stats[4100],Speed=monster_speed(m,attributes),Gold=m['Gold'])
        rows['FightModel'].append(models[i])
        rows['FightModelSkill'].append(dict(base['FightModelSkill'][30190],ID=i,SkillIDs=m['Skill']))
for binding in data['plays']:
    play=plays[binding['id']]
    if binding['id'] in (80028,8000028):
        assert not play['FireBullet']
        rows['FightPlay'].append(dict(new_play(play,skills),**play_fields(play)))
    else:
        assert binding['id'] in base['FightPlay']
    if play['FireBullet']:
        actual=projectiles[play['ID']]
        for key,val in projectile(play).items():
            assert val==actual[key],(key,val,actual[key])
assert {r['ID'] for r in rows['FightPlay']}=={80028,8000028}
assert {p for i in models for p in (models[i]['AttackPlayID'],models[i]['SkillPlayID']) if p} <= {p['id'] for p in data['plays']}
areas=exported('ExploreArea')
for seq,i in enumerate(fixed,123):
    stage=stages[i]
    area=areas[stage['AreaId']]
    first=area['BossIDs'][0]
    assert stage['Sequence']==seq and i in area['BossIDs']
    assert stage['FailTips']==stages[103001]['FailTips'] and stage['SceneName']==stages[first]['SceneName']
    if i not in (106012,106016):
        number=372000+seq
        alias=f'TEXT_BATTLE_SETTLEMENT_SOURCE_{number}'
        text=dict(ID=alias,NumID=number,Context=stage['BattleName'])
        rows['CommonText'].append(text)
        settlement=dict(settlements[first+3],ID=i,StageNameTextID=number)
        rows['FightSettlement'].append(settlement)
    else:
        settlement=settlements[i]
    assert [r['Rule']['name'] for r in stage['WaveRule']]==['Normal','NormalAndElite']
    assert [r['Num']['Min'] for r in stage['WaveRule']]==[3,3]
    rewards=stage['Reward']
    rule=dict(base['FightRule'][102001],ID=i,WinsNeeded=stage['PassedNeedWinTeamNum'],
             RoomPath='Assets/Data/Scenes/Battle/'+stage['Scene']+'.prefab',
             RewardItemID=rewards[0]['Id'],RewardAmount=rewards[0]['Num'],ExtraRewardItemID=rewards[1]['Id'],
             ExtraRewardAmount=rewards[1]['Num'],RewardItemIDs=[v['Id'] for v in rewards],RewardAmounts=[v['Num'] for v in rewards])
    rows['FightRule'].append(rule)
    def hp(j):
        return (models[j]['EnemyHealth']*rule['HealthOutput']+rule['HealthInput']-1)//rule['HealthInput']
    boss,=stage['BossMonster']
    for lane in (1,2,3):
        rows['FightLane'].append(dict(base['FightLane'][10200100+lane],StageID=i,ID=i*100+lane,MonsterID=boss,
            EnemyHP=hp(boss),EnemyDamage=models[boss]['EnemyAttack']*rule['AttackOutput']//rule['AttackInput']))
    normal,elite=([v['Id'] for v in groups[stage[k+'MonsterGroup'][0]]['Monster']] for k in ('Normal','Elite'))
    for wave,ids in enumerate([normal[:3],[normal[0],*elite],[boss]],1):
        rows['FightWave'].append(dict(base['FightWave'][10200100+wave],ID=i*100+wave,StageID=i,Monsters=ids,
            MiddleMonsters=ids,LowerMonsters=ids,Health=[hp(j) for j in ids]))
    rows['BattleEntry'].append(dict(base['BattleEntry'][102001],ID=i,AreaID=area['ID'],TutorialTaskID=0,
        DescriptionTextID=description['NumID'],DescriptionSourceTextID=0,
        AreaTitleTextID=area['NameTextID'],PreviewItemIDs=area['RewardItemIDs'],DropTipItemID=stage['DropTips'],
        RecommendPower=stage['RecommendPower'],TitleTextID=settlement['MapNameTextID'],NameTextID=settlement['StageNameTextID']))
    entry=rows['BattleEntry'][-1]
    assert len(normal)==5 and len(elite)==2
    assert len(stage['NormalMonsterGroup'])==len(stage['EliteMonsterGroup'])==1
    waves=[x['Monsters'] for x in rows['FightWave'][-3:]]
    join=lambda seq:'|'.join(map(str,seq))
    battles_csv.append(dict(stage=i,sequence=seq,area=area['ID'],position='553|536',previous=area['BossIDs'][area['BossIDs'].index(i)-1],
        descriptionTextID=entry['DescriptionTextID'],descriptionSourceTextID=entry['DescriptionSourceTextID'],
        name=stage['BattleName'],nameTextID=entry['NameTextID'],mapTextID=entry['TitleTextID'],map=stage['SceneName'],scene=stage['Scene'],
        room=rule['RoomPath'],boss=boss,recommendPower=entry['RecommendPower'],wins=rule['WinsNeeded'],
        normalGroup=stage['NormalMonsterGroup'][0],normal=join(normal),eliteGroup=stage['EliteMonsterGroup'][0],
        elite=join(elite),sourceCounts=join(str(w['Num']['Min'])+'-'+str(w['Num']['Max']) for w in stage['WaveRule']),
        lanes=join(r['ID'] for r in rows['FightLane'][-3:]),wave1=join(waves[0]),wave2=join(waves[1]),wave3=join(waves[2]),
        dropTips=entry['DropTipItemID'],reward=join(str(r['Id'])+'x'+str(r['Num']) for r in rewards),
        settlement='reuse' if i in (106012,106016) else 'add',tutorial=entry['TutorialTaskID']))
    for j in normal+elite+[boss]:
        room,n=native[j]
        assert room==stage['Scene']
        m=monsters[j]
        model=models[j]
        attack=plays[model['AttackPlayID']]
        skill=plays.get(model['SkillPlayID'],{})
        monsters_csv.append(dict(stage=i,monster=j,name=m['Name'],kind=m['MonsterQuality']['name'],model=m['Model'][0],
            column=m['Column'],level=m['MonsterLevel'],activeWaves=join(w+1 for w,ids in enumerate(waves) if j in ids),
            scale=n['mesh']['scale']['x'],skeletonScale=n['skeletonScale'],height=model['DisplayHeight'],
            hp=model['EnemyHealth'],armor=model['EnemyArmor'],attack=model['EnemyAttack'],speed=model['Speed'],
            attackPlay=attack['ID'],clip=attack['Animations'][0]['Name'],duration=attack['Animations'][0]['Time'],
            hitTimes=join(attack['HitTimes']),projectile=attack['FireBullet'],soundID=m['SoundID'],
            sound=join(sounds[m['SoundID']]['AttackSound']) if m['SoundID'] else '',
            skills=join(m['Skill']),skillPlay=model['SkillPlayID'],skillHits=join(skill.get('HitTimes',[])),
            skillEffects=join(e for s in m['Skill'] for e in skills[s]['EffectIDs']),
            skillCooldown=model['SkillRounds'],initial=model['InitialSkillRound']))
assert len(monsters_csv)==len(models)==64
for filename,records in [('battles.csv',battles_csv),('monsters.csv',monsters_csv)]:
    with Path(__file__).with_name(filename).open('w',newline='',encoding='utf-8-sig') as stream:
        writer=csv.DictWriter(stream,list(records[0]),lineterminator='\n')
        writer.writeheader()
        writer.writerows(records)
books={'CommonText':'propCommonText.xlsx','BattleEntry':'propRecruit.xlsx'}
sheets=[dict(file=books.get(k,'propFight.xlsx'),sheet=k,fields=[],rows=rows[k]) for k in tables]
(work/'chapter-plan.json').write_text(json.dumps(dict(sheets=sheets),ensure_ascii=False,indent=2),encoding='utf8')
print({k:len(v) for k,v in rows.items()})
if '--apply' in sys.argv:
    sys.path.insert(0,str(root/'tools/manor-mystic-realm'))
    import fight_config
    fight_config.OUT = work
    sys.path.insert(0,str(root/'tools/mainline-chapters-27-40/battle'))
    from updates import append_text
    import inspect,updates
    # The chapter updater normally expects empty cells. Only accept the known first-round
    # area-2 description on these eight rows, preserving its dry-run and full-sheet check.
    previous=fight_config.provider.read(root/'config/propRecruit.xlsx','BattleEntry')
    col=previous[1].index('DescriptionTextID')
    repair=[]
    for record in previous[3:]:
        if record[0] in fixed and record[col]!=description['NumID']:
            assert record[1]==6 and record[col]==18510002
            repair.append(dict(ID=record[0],DescriptionTextID=description['NumID']))
    append_text(fight_config.provider,work,rows['CommonText'])
    if repair:
        scope=dict(vars(updates))
        code=inspect.getsource(updates.update).replace('cells[pos][col] in (0, None)',
            "field=='DescriptionTextID' and cells[pos][col]==18510002")
        exec(code,scope)
        scope['update'](fight_config.provider,work,'propRecruit.xlsx','BattleEntry',repair)
    for book in ('propFight.xlsx','propRecruit.xlsx'):
        fight_config.BOOK=root/'config'/book
        append={s['sheet']:[r for r in s['rows'] if len(r)>2] for s in sheets if s['file']==book}
        fight_config.stage(append, True)
if '--verify' in sys.argv:
    language=json.loads((prepare_playback_config.BYTES/'LanguageConfig.bytes').read_bytes())['data']
    for r in battles_csv:
        for key,value in [('nameTextID','name'),('mapTextID','map')]:
            assert language[base['CommonText'][r[key]]['Context']]==r[value],r

    for k in tables:
        for row in rows[k]:
            if k=='CommonText':
                actual=base[k][row['NumID']]
                assert language[actual['Context']]==row['Context']
                continue
            actual=base[k][row['ID']]
            for name,expected in row.items():
                value=actual[name]
                if isinstance(expected,float):
                    assert struct.pack('<f',value)==struct.pack('<f',expected),(k,name,expected,value)
                else:
                    assert value==expected,(k,name,expected,value)
