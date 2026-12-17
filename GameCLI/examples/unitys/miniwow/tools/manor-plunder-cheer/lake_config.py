"""Build the incremental area 3 workbook plan from the original stages and measured assets."""
import json,sys,struct
from pathlib import Path
root=Path(__file__).resolve().parents[2]
work=root/'client/Library/GameCLI/LakeCompletion'
sys.path.insert(0,str(root/'tools/hero-system/completion'))
sys.path.insert(0,str(root/'tools/explore-system/configuration'))
from prepare_playback_config import original,exported,play_fields,new_play,monster_speed,projectile
from prepare_regions import apply_plan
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
goals={v['FinishConditionValues']['Param1']:v['TaskID'] for v in tasks
       if v['FinishConditionType']['name']=='PassedBattleId' and 103007<=v['FinishConditionValues']['Param1']<=103030}
assert exported('ExploreArea')[2]['BossIDs']==list(range(102001,102013))
assert exported('ExploreArea')[3]['RequiredBossIDs']==[102012]
models={}
for room,bindings in data['rooms'].items():
    for binding in bindings:
        i=binding['id']
        m=monsters[i]
        if 30428 <= i <= 30462:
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
    if binding['id'] not in (80014,8000014):
        assert binding['id'] in base['FightPlay']
        continue
    play=original('skillplay')[binding['id']]
    rows['FightPlay'].append(dict(new_play(play,skills),**play_fields(play)))
    assert not play['FireBullet']
area=exported('ExploreArea')[3]
assert area['BossIDs']==list(range(103001,103031))
assert set(goals)=={103008,103010,103012,103014,103016,103018,103020,103024,103030}
for i in range(103007,103031):
    stage=stages[i]
    assert stage['Sequence']==i-103000+24 and stage['AreaId']==area['ID']
    assert stage['FailTips']==stages[103001]['FailTips'] and stage['SceneName']==stages[103001]['SceneName']
    if i not in goals:
        number=371000+i-103000
        alias=f'TEXT_BATTLE_SETTLEMENT_SOURCE_{number}'
        text=dict(ID=alias,NumID=number,Context=stage['BattleName'])
        rows['CommonText'].append(text)
        settlement=dict(settlements[103001],ID=i,StageNameTextID=number)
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
assert levels[13]['CostItemID']==83005 and levels[13]['CostAmount']==1 and levels[13]['NextID']==14
assert {q for n in range(13,19) for q,w in enumerate(levels[n]['QualityWeights']) if w}=={0,1,2,3,4}
for i in [9,10,12]:
    event=base['ExploreRandomEvent'][i]
    assert (event['AreaID'],event['Quality'],event['BattleID'])==(3,i-8,203000+i-7)
    rows['ExploreRandomEvent'].append(dict(ID=i,ConsumerAvailable=True))
books={'CommonText':'propCommonText.xlsx','BattleEntry':'propRecruit.xlsx','ExploreRandomEvent':'propExplore.xlsx'}
sheets=[dict(file=books.get(k,'propFight.xlsx'),sheet=k,fields=[],rows=rows[k]) for k in tables]
(work/'lake-plan.json').write_text(json.dumps(dict(sheets=sheets),ensure_ascii=False,indent=2),encoding='utf8')
print({k:len(v) for k,v in rows.items()})
if '--apply' in sys.argv:
    sys.path.insert(0,str(root/'tools/manor-mystic-realm'))
    import fight_config
    fight_config.OUT = work
    append = {s['sheet']:[r for r in s['rows'] if len(r)>2] for s in sheets if s['file']=='propFight.xlsx'}
    for model in append['FightModel']:
        height = model['DisplayHeight']
        model['DisplayHeight'] = float(format(height, '.15g'))
        assert struct.pack('<f',height) == struct.pack('<f',model['DisplayHeight'])
    fight_config.stage(append, True)
    changes = [s for s in sheets if s['file']!='propFight.xlsx']
    changes.append(dict(file='propFight.xlsx',sheet='FightModel',fields=[],
                        rows=[r for r in rows['FightModel'] if len(r)==2]))
    import tempfile
    apply_plan(dict(sheets=changes), Path(tempfile.mkdtemp(dir=work,prefix='updates')))
if '--verify' in sys.argv:
    for k in tables:
        for row in rows[k]:
            if k=='CommonText':
                actual=base[k][row['NumID']]
                language=json.loads((root/'client/Assets/Data/Jsons/Excels/LanguageConfig.bytes').read_bytes())['data']
                assert language[actual['Context']]==row['Context']
                continue
            actual=base[k][row['ID']]
            for name,expected in row.items():
                value=actual[name]
                if isinstance(expected,float):
                    assert struct.pack('<f',value)==struct.pack('<f',expected),(k,name,expected,value)
                else:
                    assert value==expected,(k,name,expected,value)
