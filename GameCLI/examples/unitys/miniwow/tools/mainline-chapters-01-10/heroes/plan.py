"""Assemble only selected source rows. Never assign an estimated geometry or modify Excel."""
import argparse
import json
from openpyxl import load_workbook
from prepare import (ROOT, WORK, input_path, ids, heroes, mappings, levels, skills, exported,
                     hero_speed, new_play, projectile, play_fields, save)
from pathlib import Path

def plan():
    report=json.loads(input_path.read_bytes())
    world={}
    final={}
    def put(group,sheet,row):
        group.setdefault(sheet,[]).append(row)
    def write(group,name):
        sheets=[]
        for sheet,rows in group.items():
            file='prop'+next(x for x in ['Recruit','ExploreDispatch','Hero','Blacksmith','Fight'] if sheet.startswith(x))+'.xlsx'
            ws=load_workbook(ROOT/'config'/file,read_only=True)[sheet]
            keys=set(x.value for x in ws[2] if x.value)
            for row in rows:
                assert not row.keys()-keys,(sheet,row.keys()-keys)
                if row['ID'] not in exported(sheet):
                    assert keys==row.keys(),(sheet,keys-row.keys())
            sheets.append(dict(file=file,sheet=sheet,fields=[],rows=rows))
        save(WORK/(name+'.json'),dict(sheets=sheets))
        print(name,[(x['sheet'],len(x['rows'])) for x in sheets])
    roster=exported('RecruitHero')
    for index,identity in enumerate(ids):
        hero=heroes[identity]
        model=next(row for row in report['models'] if row['heroId']==identity)
        p=next(row for row in report['consumerPortraits'] if row['heroId']==identity)
        actor=14+index
        assert not any(k!=identity and v['ActorID']==actor for k,v in roster.items())
        x=(-20.8,-23.2)[index]
        y,z=35.3,-5.33
        put(world,'RecruitHero',dict(ID=identity,ActorID=actor,Model=model['name'],
            SkeletonPath='Assets/Data/Scenes/FirstBattle/'+model['name']+'/Skeleton.asset',
            StartX=x,StartY=y,StartZ=z,EndX=x,EndY=y,EndZ=z))
        put(world,'HeroResource',dict(ID=identity,WorldReady=True))
        put(world,'ExploreDispatchHero',dict(ID=identity,ActorID=actor,ReturnX=x,ReturnY=y,ReturnZ=z))
        put(world,'BlacksmithHero',dict(ID=identity,HeadIconPath=p['raw'],HeadFramePath=p['frame']))
        learned=mappings[identity]['StarMapToSkillList'][str(hero['InitStar'])]
        active=skills[next(k for k in learned if skills[k]['SkillType']['value']==1)]
        row={k:False if isinstance(v,bool) else 0 for k,v in exported('FightModel')[125].items() if k!='DisplayHeight'}
        row.update(ID=identity, AttackPlayID=hero['AttackPlayId'],SkillPlayID=active['PlayId'],
            SkillID=active['ID'],SkillRounds=active['CD'],InitialSkillRound=active['InitCD'],
            TradeType=hero['TradeType']['value'],Column=hero['Column'],Level=1,
            RebirthPlayID=hero['RebirthPlayId'],Speed=hero_speed(levels,hero))
        put(final,'FightModel',row)
        put(final,'FightModelSkill',dict(ID=identity,SkillIDs=learned,BasicSkillID=0,InitialBuffIDs=[]))
        put(final,'HeroResource',dict(ID=identity,BattleReady=True,WorldReady=True))
    for p in report['plays']:
        row=new_play(p,exported('FightSkill'))
        row.update(play_fields(p))
        put(final,'FightPlay',row)
        if p['FireBullet']: put(final,'FightProjectile',projectile(p))
    args=argparse.ArgumentParser()
    args.add_argument('--native',type=Path)
    path=args.parse_args().native
    if not path:
        write(world,'world')
        save(WORK/'geometry-required.json',final)
        return
    result=json.loads(path.read_bytes())
    assert result['ok'] and result['rooms'] and result['consumerBindings']
    for row in final['FightModel']:
        g=next(v for v in result['geometry'] if v['heroId']==row['ID'])
        assert g['displayHeight']>0 and g['guid'] and g['skeletonPath']==exported('RecruitHero')[row['ID']]['SkeletonPath']
        row['DisplayHeight']=g['displayHeight']
    write(final,'ready')

if __name__=='__main__': plan()


