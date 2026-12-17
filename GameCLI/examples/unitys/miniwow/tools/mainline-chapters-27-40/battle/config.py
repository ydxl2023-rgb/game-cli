"""Build the incremental MW-056 workbook plan from the original stages and measured assets."""
import json,sys,struct
from pathlib import Path
root=Path(__file__).resolve().parents[3]
work=root/'client/Library/GameCLI/ChapterBattles'
sys.path.insert(0,str(root/'tools/hero-system/completion'))
sys.path.insert(0,str(root/'tools/explore-system/configuration'))
from prepare_playback_config import original,exported,play_fields,new_play,monster_speed,projectile
import prepare_playback_config
if '--staged' in sys.argv:
    prepare_playback_config.BYTES=root/'client/Library/SceneConfigExport/output/json'
data=json.loads((work/'bindings.json').read_bytes())
tables=['FightModel','FightModelSkill','FightRule','FightWave','FightLane','FightPlay','BattleEntry','ExploreRandomEvent','FightSettlement','CommonText']
rows={k:[] for k in tables}
base={k:exported(k) for k in tables}
skills=exported('FightSkill')
stages=original('battle')
settlements=exported('FightSettlement')
groups=original('monstergroup')
monsters=original('monster')
attributes=original('attribute')
tasks=json.loads((root/'research/config-study/tables/tbtask.json').read_bytes())
mainline={task for row in original('chaptertask').values() if 33<=row['ID']<=40 for task in row['TaskId']}
goals={v['FinishConditionValues']['Param1']:v['TaskID'] for v in tasks if v["TaskID"] in mainline
       if v['FinishConditionType']['name']=='PassedBattleId' and 104001<=v['FinishConditionValues']['Param1']<=106008}
assert exported('ExploreArea')[2]['BossIDs']==list(range(102001,102013))
assert exported('ExploreArea')[3]['RequiredBossIDs']==[102012]
models={}
random_monsters={v['Id'] for p in data['previews'] for k in ('Normal','Elite')
                 for j in stages[p['stage']][k+'MonsterGroup'] for v in groups[j]['Monster']}
assert len(random_monsters)==91
for room in data['rooms'].values():
    for binding in room:
        binding['displayHeight']=float(format(binding['displayHeight'],'.15g'))
for room,bindings in data['rooms'].items():
    for binding in bindings:
        i=binding['id']
        m=monsters[i]
        if i in random_monsters:
            assert base['FightModel'][i]['AttackPlayID']==m['AttackPlayId']
            rows['FightModel'].append(dict(ID=i,DisplayHeight=binding['displayHeight']))
            continue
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
    if binding["id"] not in (80005,80007,80008,80011,80013,8000005,8000007,8000008,8000011,8000013):
        assert binding['id'] in base['FightPlay']
        continue
    play=original('skillplay')[binding['id']]
    rows['FightPlay'].append(dict(new_play(play,skills),**play_fields(play)))
    if play['FireBullet']:
        actual=exported('FightProjectile')[play['ID']]
        for key,val in projectile(play).items():
            assert val==actual[key],(key,val,actual[key])
fixed=[*range(104001,104031),*range(105001,105031),*range(106001,106009)]
assert set(goals)=={104004,104008,104012,104016,104020,104030,105004,105008,105012,105016,105020,105024,105028,105030,106004,106008}
areas=exported('ExploreArea')
for seq,i in enumerate(fixed,55):
    stage=stages[i]
    area=areas[stage['AreaId']]
    first=area['BossIDs'][0]
    assert stage['Sequence']==seq and i in area['BossIDs']
    assert stage['FailTips']==stages[103001]['FailTips'] and stage['SceneName']==stages[first]['SceneName']
    if i not in goals:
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
    rows['BattleEntry'].append(dict(base['BattleEntry'][102001],ID=i,AreaID=area['ID'],TutorialTaskID=goals.get(i,0),
        AreaTitleTextID=area['NameTextID'],PreviewItemIDs=area['RewardItemIDs'],DropTipItemID=stage['DropTips'],
        RecommendPower=stage['RecommendPower'],TitleTextID=settlement['MapNameTextID'],NameTextID=settlement['StageNameTextID']))
levels=exported('ExploreLevel')
for area,start,end in [(4,19,26),(5,31,38),(6,51,53)]:
    qualities={q for n in range(start,end+1) for q,w in enumerate(levels[n]['QualityWeights']) if w}
    for q in sorted(qualities):
        i=13+5*(area-4)+q
        event=base['ExploreRandomEvent'][i]
        battle=200000+area*1000+q+1
        assert (event['AreaID'],event['Quality'],event['BattleID'])==(area,q,battle)
        assert battle in [p['stage'] for p in data['previews']]
        rows['ExploreRandomEvent'].append(dict(ID=i,ConsumerAvailable=True))
books={'CommonText':'propCommonText.xlsx','BattleEntry':'propRecruit.xlsx','ExploreRandomEvent':'propExplore.xlsx'}
sheets=[dict(file=books.get(k,'propFight.xlsx'),sheet=k,fields=[],rows=rows[k]) for k in tables]
(work/'chapter-plan.json').write_text(json.dumps(dict(sheets=sheets),ensure_ascii=False,indent=2),encoding='utf8')
print({k:len(v) for k,v in rows.items()})
if '--apply' in sys.argv:
    sys.path.insert(0,str(root/'tools/manor-mystic-realm'))
    import fight_config
    fight_config.OUT = work
    from updates import update,append_text
    append_text(fight_config.provider,work,rows['CommonText'])
    for book in ('propFight.xlsx','propRecruit.xlsx'):
        fight_config.BOOK=root/'config'/book
        append={s['sheet']:[r for r in s['rows'] if len(r)>2] for s in sheets if s['file']==book}
        fight_config.stage(append, True)
    for name in ['FightModel','ExploreRandomEvent']:
        update(fight_config.provider,work,books.get(name,'propFight.xlsx'),name,[r for r in rows[name] if len(r)==2])
if '--verify' in sys.argv:
    for k in tables:
        for row in rows[k]:
            if k=='CommonText':
                actual=base[k][row['NumID']]
                language=json.loads((prepare_playback_config.BYTES/'LanguageConfig.bytes').read_bytes())['data']
                assert language[actual['Context']]==row['Context']
                continue
            actual=base[k][row['ID']]
            for name,expected in row.items():
                value=actual[name]
                if isinstance(expected,float):
                    assert struct.pack('<f',value)==struct.pack('<f',expected),(k,name,expected,value)
                else:
                    assert value==expected,(k,name,expected,value)
