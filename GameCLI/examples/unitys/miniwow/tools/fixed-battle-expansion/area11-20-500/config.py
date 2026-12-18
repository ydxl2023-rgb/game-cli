"""Build the incremental D-FIX areas 11-20 workbook plan from the original stages and measured assets."""
import csv,json,sys,struct
assert __debug__
from pathlib import Path
root=Path(__file__).resolve().parents[3]
work=root/'client/Library/GameCLI/DFIX500Assets'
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
raw=original('battlearea')
fixed=[i for k in range(11,21) for i in raw[k]['Boss']]
assert len(set(fixed))==len(fixed)==500
for k in range(11,21):
    area=raw[k]
    assert exported('ExploreArea')[k]['BossIDs']==area['Boss']
    assert area['AreaDesc'] and not area['AreaDescNPC']
    rows['CommonText'].append(dict(ID=f'TEXT_BATTLE_AREA_DESCRIPTION_{k}',NumID=18510000+k,Context=area['AreaDesc']))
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
snapshot=json.loads(Path(__file__).with_name('input.json').read_bytes())
assert [r['id'] for r in snapshot['stages']]==fixed
added_plays=set(snapshot['missing']['FightPlay'])
assert len(added_plays)==28
assert set(p['id'] for p in data['plays'])==set(snapshot['plays'])
for binding in data['plays']:
    play=plays[binding['id']]
    if binding['id'] in added_plays:
        rows['FightPlay'].append(dict(new_play(play,skills),**play_fields(play)))
    else:
        assert binding['id'] in base['FightPlay']
    if play['FireBullet']:
        actual=projectiles[play['ID']]
        for key,val in projectile(play).items():
            assert val==actual[key],(key,val,actual[key])
assert {r['ID'] for r in rows['FightPlay']}==added_plays
assert {p for i in models for p in (models[i]['AttackPlayID'],models[i]['SkillPlayID']) if p} <= {p['id'] for p in data['plays']}
areas=exported('ExploreArea')
for seq,i in enumerate(fixed,305):
    stage=stages[i]
    area=areas[stage['AreaId']]
    first=area['BossIDs'][0]
    assert stage['Sequence']==seq and i in area['BossIDs']
    assert stage['FailTips']==stages[103001]['FailTips'] and stage['SceneName']==stages[first]['SceneName']
    if i in snapshot['missing']['FightSettlement']:
        number=372000+seq
        alias=f'TEXT_BATTLE_SETTLEMENT_SOURCE_{number}'
        text=dict(ID=alias,NumID=number,Context=stage['BattleName'])
        rows['CommonText'].append(text)
        prototype=next(settlements[j] for j in area['BossIDs'] if j not in snapshot['missing']['FightSettlement'])
        assert prototype['AreaID']==area['ID'] and prototype['FinalBossID']==area['BossIDs'][-1]
        settlement=dict(prototype,ID=i,StageNameTextID=number)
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
        DescriptionTextID=18510000+area['ID'],DescriptionSourceTextID=0,
        AreaTitleTextID=area['NameTextID'],PreviewItemIDs=area['RewardItemIDs'],DropTipItemID=stage['DropTips'],
        RecommendPower=stage['RecommendPower'],TitleTextID=settlement['MapNameTextID'],NameTextID=settlement['StageNameTextID']))
    entry=rows['BattleEntry'][-1]
    assert len(normal)==5 and len(elite)==2
    assert len(stage['NormalMonsterGroup'])==len(stage['EliteMonsterGroup'])==1
    waves=[x['Monsters'] for x in rows['FightWave'][-3:]]
    join=lambda seq:'|'.join(map(str,seq))
    battles_csv.append(dict(stage=i,sequence=seq,area=area['ID'],position=join([area['FixedBossX'],area['FixedBossY']]),previous=(area['RequiredBossIDs']+area['BossIDs'])[area['BossIDs'].index(i)],
        descriptionTextID=entry['DescriptionTextID'],descriptionSourceTextID=entry['DescriptionSourceTextID'],
        name=stage['BattleName'],nameTextID=entry['NameTextID'],mapTextID=entry['TitleTextID'],map=stage['SceneName'],scene=stage['Scene'],
        room=rule['RoomPath'],boss=boss,recommendPower=entry['RecommendPower'],wins=rule['WinsNeeded'],
        normalGroup=stage['NormalMonsterGroup'][0],normal=join(normal),eliteGroup=stage['EliteMonsterGroup'][0],
        elite=join(elite),sourceCounts=join(str(w['Num']['Min'])+'-'+str(w['Num']['Max']) for w in stage['WaveRule']),
        lanes=join(r['ID'] for r in rows['FightLane'][-3:]),wave1=join(waves[0]),wave2=join(waves[1]),wave3=join(waves[2]),
        dropTips=entry['DropTipItemID'],reward=join(str(r['Id'])+'x'+str(r['Num']) for r in rewards),
        settlement='reuse' if settlement['StageNameTextID']!=372000+seq else 'add',tutorial=entry['TutorialTaskID']))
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
assert len(monsters_csv)==len(models)==4000
assert len(rows['FightSettlement'])==400 and len(rows['CommonText'])==410
assert len(set(r['NumID'] for r in rows['CommonText']))==410
for filename,records in [('battles.csv',battles_csv),('monsters.csv',monsters_csv)]:
    with Path(__file__).with_name(filename).open('w',newline='',encoding='utf-8-sig') as stream:
        writer=csv.DictWriter(stream,list(records[0]),lineterminator='\n')
        writer.writeheader()
        writer.writerows(records)
books={'CommonText':'propCommonText.xlsx','BattleEntry':'propRecruit.xlsx'}
sheets=[dict(file=books.get(k,'propFight.xlsx'),sheet=k,fields=[],rows=rows[k]) for k in tables]
(work/'chapter-plan.json').write_text(json.dumps(dict(sheets=sheets),ensure_ascii=False,indent=2),encoding='utf8')
print({k:len(v) for k,v in rows.items()})
def preserve_precision(book):
    # openpyxl normally prints 16 significant digits. A few source doubles need 17.
    for page in book:
        for row in page:
            for cell in row:
                value=cell.value
                if isinstance(value,float) and float(format(value,'.16g'))!=value:
                    cell.value=format(value,'.17g')
                    cell.data_type='n'

def stage_workbooks(apply,precision=False):
    import hashlib,shutil,tempfile
    from openpyxl import load_workbook
    from prepare_regions import encode
    staging=Path(tempfile.mkdtemp(prefix='staged-',dir=work))
    print(staging,flush=True)
    digest=lambda path:hashlib.sha256(path.read_bytes()).hexdigest()
    files=sorted({s['file'] for s in sheets})
    if precision:
        files=['propFight.xlsx']
    before={name:digest(root/'config'/name) for name in files}
    for name in files:
        source=root/'client/Library/GameCLI/Fixed500/before'/name if precision else root/'config'/name
        book=load_workbook(source)
        expected={page.title:list(page.values) for page in book}
        for spec in sheets:
            if spec['file']!=name:
                continue
            table=spec['sheet']
            page=book[table]
            old=expected[table]
            fields=old[1]
            assert fields[0]=='ID' and len(fields)==len(set(fields))
            keys={row[0] for row in old[3:] if row[0] is not None}
            assert len(keys)==sum(row[0] is not None for row in old[3:]),table
            nums={row[1] for row in old[3:]} if table=='CommonText' else set()
            for row in spec['rows']:
                assert set(fields)==set(row),(table,fields,row)
                assert row['ID'] not in keys,(table,row['ID'])
                keys.add(row['ID'])
                if table=='CommonText':
                    assert row['NumID'] not in nums,row
                    nums.add(row['NumID'])
                cells=tuple(encode(row[field]) for field in fields)
                page.append(cells)
                old.append(cells)
        preserve_precision(book)
        book.save(staging/name)
        book.close()
        check=load_workbook(staging/name,read_only=True)
        assert list(expected)==check.sheetnames
        for page in check:

            for n,(left,right) in enumerate(zip(expected[page.title],page.values,strict=True),1):
                for a,b in zip(left,right,strict=True):
                    assert a==b or (a=='' and b is None),(page.title,n,a,b)
        check.close()
        if precision:
            installed=load_workbook(root/'config'/name,read_only=True)
            assert list(expected)==installed.sheetnames
            for page in installed:
                for n,(left,right) in enumerate(zip(expected[page.title],page.values,strict=True),1):
                    for a,b in zip(left,right,strict=True):
                        if a==b or (a=='' and b is None):
                            continue
                        assert isinstance(a,float) and struct.pack('<f',a)==struct.pack('<f',b),(page.title,n,a,b)
                        print('Restoring source precision',page.title,n,b,a)
            installed.close()
        print('Verified',name,before[name],digest(staging/name),flush=True)
    assert all(digest(root/'config'/name)==before[name] for name in files)
    if apply:
        for name in files:
            shutil.copyfile(staging/name,root/'config'/name)
            assert digest(staging/name)==digest(root/'config'/name)
if '--precision' in sys.argv:
    assert '--apply' not in sys.argv
    stage_workbooks(False,True)
elif '--stage' in sys.argv or '--apply' in sys.argv:
    stage_workbooks('--apply' in sys.argv)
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
