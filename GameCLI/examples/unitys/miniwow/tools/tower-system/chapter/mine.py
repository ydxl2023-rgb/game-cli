"""Project the first mine stage with the existing version 4 fixed encounter and original monster references."""
import json
from pathlib import Path
import sys
root=Path(__file__).resolve().parents[3]
work=root/'client/Library/GameCLI/TowerSystem/mine'
sys.path.insert(0,str(root/'tools/hero-system/completion'))
sys.path.insert(0,str(root/'tools/explore-system/configuration'))
from prepare_playback_config import original,exported,play_fields,new_play,monster_speed
from prepare_regions import apply_plan
data=json.loads((work/'bindings.json').read_bytes())
tables=['FightModel','FightModelSkill','FightRule','FightWave','FightLane','FightPlay','BattleEntry']
rows={k:[] for k in tables}
base={k:exported(k) for k in tables}
skills=exported('FightSkill')
stage=original('battle')[102001]
area=exported('ExploreArea')[stage['AreaId']]
settlement=exported('FightSettlement')[stage['ID']]
assert area['RequiredBossIDs']==[101012] and stage['Sequence']==13 and stage['Scene']=='map_1'
assert [r['Rule']['name'] for r in stage['WaveRule']]==['Normal','NormalAndElite']
assert [r['Num']['Min'] for r in stage['WaveRule']]==[3,3]
def add(sheet,ref,**values):
    row=dict(base[sheet][ref],**values)
    rows[sheet].append(row)
    return row
def model(i):
    return next(x for x in rows['FightModel'] if x['ID']==i)
groups=original('monstergroup')
monsters=original('monster')
attributes=original('attribute')
for binding in data['models']:
    i=binding['id']
    m=monsters[i]
    stats={r['AttributeID']:r['Min'] for r in m['BaseAttributeRange']}
    skill=skills[m['Skill'][0]] if m['Skill'] else None
    assert binding['isBoss']==bool(skill)
    add('FightModel',binding['aliasFromModelId'] or 50012,ID=i,SkillID=m['Skill'][0] if skill else 0,
        SkillRounds=skill['Cooldown'] if skill else 0,InitialSkillRound=skill['InitCooldown'] if skill else 0,
        AttackPlayID=m['AttackPlayId'],SkillPlayID=skill['PlayID'] if skill else 0,DisplayHeight=binding['displayHeight'],
        Column=m['Column'],Level=m['MonsterLevel'],IsElite=m['MonsterQuality']['name']=='Elite',
        IsBoss=m['MonsterQuality']['name']=='Boss',EnemyHealth=stats[4101],EnemyArmor=stats[4107],
        EnemyAttack=stats[4100],Speed=monster_speed(m,attributes),Gold=m['Gold'])
    add('FightModelSkill',30190,ID=i,SkillIDs=m['Skill'])
for binding in data['plays']:
    play=original('skillplay')[binding['id']]
    rows['FightPlay'].append(dict(new_play(play,skills),**play_fields(play)))
rewards=stage['Reward']
rule=add('FightRule',101012,ID=stage['ID'],WinsNeeded=stage['PassedNeedWinTeamNum'],
         RoomPath='Assets/Data/Scenes/Battle/'+stage['Scene']+'.prefab',
         RewardItemID=rewards[0]['Id'],RewardAmount=rewards[0]['Num'],ExtraRewardItemID=rewards[1]['Id'],
         ExtraRewardAmount=rewards[1]['Num'],RewardItemIDs=[v['Id'] for v in rewards],RewardAmounts=[v['Num'] for v in rewards])
def hp(i):
    return (model(i)['EnemyHealth']*rule['HealthOutput']+rule['HealthInput']-1)//rule['HealthInput']
boss,=stage['BossMonster']
for lane in (1,2,3):
    add('FightLane',10101200+lane,StageID=stage['ID'],ID=stage['ID']*100+lane,MonsterID=boss,
        EnemyHP=hp(boss),EnemyDamage=model(boss)['EnemyAttack']*rule['AttackOutput']//rule['AttackInput'])
normal,elite=([v['Id'] for v in groups[stage[k+'MonsterGroup'][0]]['Monster']] for k in ('Normal','Elite'))
for wave,ids in enumerate([normal[:3],[normal[0],*elite],[boss]],1):
    add('FightWave',10101200+wave,ID=stage['ID']*100+wave,StageID=stage['ID'],Monsters=ids,
        MiddleMonsters=ids,LowerMonsters=ids,Health=[hp(i) for i in ids])
add('BattleEntry',101012,ID=stage['ID'],AreaID=area['ID'],TutorialTaskID=61506,RecommendPower=stage['RecommendPower'],
    TitleTextID=settlement['MapNameTextID'],NameTextID=settlement['StageNameTextID'],DescriptionTextID=18510002,
    DescriptionSourceTextID=0,AreaTitleTextID=area['NameTextID'],PreviewItemIDs=area['RewardItemIDs'])
sheets=[dict(file='propRecruit.xlsx' if k=='BattleEntry' else 'propFight.xlsx',sheet=k,fields=[],rows=rows[k]) for k in tables]
(work/'mine-plan.json').write_text(json.dumps(dict(sheets=sheets),ensure_ascii=False,indent=2),encoding='utf8')
if '--apply' in sys.argv:
    apply_plan(dict(sheets=sheets),work)
if '--verify' in sys.argv:
    for k in tables:
        for row in rows[k]:
            import struct
            actual=base[k][row['ID']]
            assert actual.keys()==row.keys()
            for name,expected in row.items():
                value=actual[name]
                if isinstance(expected,float):
                    assert struct.pack('<f',value)==struct.pack('<f',expected),(k,name,expected,value)
                else:
                    assert value==expected,(k,name,expected,value)
print({k:len(v) for k,v in rows.items()})
