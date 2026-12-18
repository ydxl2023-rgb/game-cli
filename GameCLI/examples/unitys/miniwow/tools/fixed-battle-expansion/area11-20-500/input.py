"""Read-only D-FIX inputs from original tables, pinned pre-batch exports and current chapter dependencies."""
import csv
import hashlib
import json
import subprocess
import sys
from collections import Counter
from pathlib import Path
from openpyxl import load_workbook

assert __debug__
out = Path(__file__).resolve().parent
root = out.parents[2]
sys.path[:0] = [str(root/'tools/hero-system/completion'), str(root/'tools/explore-system/configuration')]
from prepare_playback_config import original, exported

head = '9421c12bc954fb561f6161faa1c0ebbbd327fd7d'
source = root/'research/config-study/tables'
def git(*args):
    return subprocess.check_output(['git', *args], cwd=root)

def before(name):
    path = f'client/Assets/Data/Jsons/Excels/{name}Config.bytes'
    return set(map(int, json.loads(git('show', f'{head}:./{path}'))['data']))

def raw(name):
    return json.loads((source/f'tb{name}.json').read_bytes())

a,b,g,m,s,p=[original(x) for x in ('battlearea','battle','monstergroup','monster','heroskill','skillplay')]
ids=[i for j in range(11,21) for i in a[j]['Boss']]
gs={u for i in ids for k in ('NormalMonsterGroup','EliteMonsterGroup') for u in b[i][k]}
ms={r['Id'] for u in gs for r in g[u]['Monster']}|{u for i in ids for u in b[i]['BossMonster']}
sk={u for i in ms for u in m[i]['Skill']}
pl={s[u]['PlayId'] for u in sk}|{m[i]['AttackPlayId'] for i in ms}
models={model for i in ms for model in m[i]['Model']}

fixed = [i for j in sorted(a) for i in a[j]['Boss']]
assert len(fixed)==len(set(fixed))
assert len(ids)==500 and all(i in b and b[i]['Boss'] for i in ids)
assert [b[i]['Sequence'] for i in ids]==list(range(305,805))
assert not set(ids)&before('BattleEntry')
assert len(gs)==1000 and len(ms)==4000
scenes = Counter(b[i]['Scene'] for i in ids)
bullet = {u for u in pl if p[u]['FireBullet']}
particles = {q['Name'] for u in pl for q in [*p[u]['Particles'],p[u]['HitParticle']] if q}
particles.update(p[u]['BulletParam']['Particle'] for u in bullet)
sounds = original('monstersound')
audio = {m[i]['SoundID'] for i in ms}
assert not any(p[u]['Sounds'] for u in pl)
effects = original('heroskilleffect')
effect_ids = {e for u in sk for e in s[u]['Effects']}
assert all(effects[e]['EffectType']['name']=='ImmediateDamageBase' for e in effect_ids)
existing_entries=before('BattleEntry')
assert len(fixed)==804 and [i for i in fixed if i not in existing_entries]==ids
assert all(len(a[j]['Boss'])==50 and all(b[i]['AreaId']==j for i in a[j]['Boss']) for j in range(11,21))
assert all(len(m[j]['Skill'])<=1 and len(m[j]['Model'])==1 for j in ms)
assert all(q['Num']==100 for j in gs for q in g[j]['Monster'])
formal_skills=exported('FightSkill')
formal_effects=exported('FightSkillEffect')
for u in sorted(sk):
    source_skill=s[u]
    actual=formal_skills[u]
    trigger,target=source_skill['Trigger'],source_skill['Target']
    for key,value in dict(SkillType=source_skill['SkillType']['value'],Cooldown=source_skill['CD'],
            InitCooldown=source_skill['InitCD'],Order=source_skill['Order'],AddAct=source_skill['AddAct'],
            TriggerType=trigger['Type']['value'],TriggerNum=trigger['Num'],TriggerPercent=trigger['Percent'],
            TargetType=target['Type']['value'],TargetNum=target['Num'],TargetIDs=target['Ids'],
            PlayID=source_skill['PlayId'],EffectIDs=source_skill['Effects']).items():
        assert actual[key]==value,(u,key,value,actual[key])
for e in effect_ids:
    assert formal_effects[e]['EffectType']==effects[e]['EffectType']['value']
    assert formal_effects[e]['Value']==effects[e]['Effect']['Value']
    assert not formal_effects[e]['BuffID']
rows = []
totals = Counter()
for i in ids:
    r = b[i]
    j = r['AreaId']
    pos = a[j]['Boss'].index(i)
    ng, = r['NormalMonsterGroup']
    eg, = r['EliteMonsterGroup']
    normal, elite = [[q['Id'] for q in g[t]['Monster']] for t in [ng,eg]]
    boss, = r['BossMonster']
    assert len(normal)==5 and len(elite)==2
    assert [(w['Rule']['name'],w['Num']['Min']) for w in r['WaveRule']]==[('Normal',3),('NormalAndElite',3)]
    assert r['PassedNeedWinTeamNum']==3 and [(w['Wave'],w['Num']['Max']) for w in r['WaveRule']]==[(1,5),(2,5)]
    for q in r['Reward']:
        totals[q['Id']]+=q['Num']
    rows.append(dict(id=i,area=j,ordinal=pos+1,previous=fixed[fixed.index(i)-1],
        sequence=r['Sequence'],scene=r['Scene'],boss=boss,groups=[ng,eg],normal=normal,elite=elite,
        localWavesPerLane=[normal[:3],[normal[0],*elite],[boss]],ranges=[(w['Num']['Min'],w['Num']['Max']) for w in r['WaveRule']],
        reward=[[q['Id'],q['Num']] for q in r['Reward']],battleDrop=r['BattleDrop'],preview=r['RewardPreview'],
        qualityDrop=r['MonsterQualityDrop'],dropTips=r['DropTips'],power=r['RecommendPower']))
assert totals=={70047:1000,70008:50000,**{i:10 for i in range(83106,83116)}}
files = set(git('ls-tree','-r','--name-only',head,'--','client/Assets/Data/Scenes').decode().splitlines())
missing = {}
for name, group in [('BattleEntry',ids), ('FightRule',ids), ('FightSettlement',ids), ('FightModel',ms),
                    ('FightModelSkill',ms), ('FightPlay',pl), ('FightSkill',sk), ('FightProjectile',bullet)]:
    missing[name]=sorted(set(group)-before(name))
summary = dict(head=head,sourceCount=len(fixed),beforeCount=len(set(fixed)&before('BattleEntry')),
    sceneCount=scenes,missingRooms=sorted(t for t in scenes if f'client/Assets/Data/Scenes/Battle/{t}.prefab' not in files),
    missingNative={name:sorted(t for t in models if f'client/Assets/Data/Scenes/FirstBattle/{t.split("/")[0]}/{name}' not in files)
                   for name in ['Skeleton.mat','Skeleton.asset','Atlas.asset']},
    groupCount=len(gs),monsterCount=len(ms),models=sorted(models),plays=sorted(pl),projectiles=sorted(bullet),
    skillEffects={u:s[u]['Effects'] for u in sorted(sk)},particles=sorted(particles),monsterSounds={u:sounds[u] for u in sorted(audio)},
    total=totals,lanes=len(ids)*3,wavesPerLane=3,missing=missing,
    sourceSha256={f:hashlib.sha256((source/f'tb{f}.json').read_bytes()).hexdigest() for f in
        'battle battlearea item language attribute monster monstergroup monstersound skillplay heroskill heroskilleffect chaptertask task featureunlock'.split()},
    stages=rows)
(out/'input.json').write_text(json.dumps(summary,ensure_ascii=False,indent=1)+'\n',encoding='utf-8')
print(scenes,summary['missingRooms'],summary['missingNative'],len(particles),totals)
items=original('item')
with (out/'rewards.csv').open('w',encoding='utf-8-sig',newline='') as f:
    writer=csv.writer(f,lineterminator='\n')
    writer.writerow(['stage','area','ordinal','rewardIDs','amounts','names','dropTips','battleDrop','regularRewardPolicy'])
    for row in rows:
        writer.writerow([row['id'],row['area'],row['ordinal'],'|'.join(str(i) for i,n in row['reward']),
            '|'.join(str(n) for i,n in row['reward']),'|'.join(items[i]['Name'] for i,n in row['reward']),
            row['dropTips'],json.dumps(row['battleDrop'],ensure_ascii=False),0])
if '--source-only' in sys.argv:
    sys.exit(0)
# Validate the current handoff against both official inputs and generated exports.
def sheet(book,name,columns):
    wb = load_workbook(root/f'config/prop{book}.xlsx',read_only=True,data_only=True)
    try:
        wb[name].reset_dimensions()  # Historical XML appends may exceed the worksheet dimension.
        data = iter(wb[name].values)
        next(data)
        fields = next(data)
        next(data)
        db = exported(name)
        seen = set()
        for values in data:
            if not values[0]:
                continue
            key = int(values[0])
            assert key not in seen
            seen.add(key)
            for field in columns.split():
                actual = db[key][field]
                index = fields.index(field)
                value = values[index] if index < len(values) else None
                if isinstance(actual,list):
                    value = [int(x) for x in str(value or '').strip('{}').split(',') if x]
                assert (value or 0)==(actual or 0),(name,key,field,value,actual)
        assert seen==set(db)
        return db
    finally:
        wb.close()

tasks = sheet('Task','Task','SourceConditionType FinishValue Param1 Param2 Param3')
chapters = sheet('Task','TaskChapter','TaskIDs NextChapterID')
areas = sheet('Explore','ExploreArea','RequiredBossIDs RequiredServerDay BossIDs NeedServerOpenDay')
levels = sheet('Explore','ExploreLevel','AreaID Level CostItemID CostAmount AllowUpgrade NextID RequiredTaskID')
buildings = sheet('HomeBuilding','HomeBuildingLevel','BuildingID Level')
conditions = sheet('HomeBuilding','HomeBuildingCondition','OwnerKind OwnerID Type Value')
villages = sheet('Village','HomeSettlement','RequiredBossID CostItemID Cost RequiredTaskID')
rules = sheet('Fight','FightRule','WinsNeeded')
entries = sheet('Recruit','BattleEntry','AreaID Mode')
current = set(entries)&set(rules)&set(fixed)
assert all(entries[i]['AreaID']==b[i]['AreaId'] and entries[i]['Mode']==0 for i in current)
assert chapters[40]['NextChapterID']==0 and chapters[40]['TaskIDs'][-1]==63825
assert [k for k,v in entries.items() if v['Mode']==0]==[i for i in fixed if i in current]
assert current==set(fixed) and len(current)==804
assert set(fixed)&existing_entries==set(fixed[:304])
for table in ['BattleEntry','FightRule','FightWave','FightLane','FightModel','FightModelSkill','FightSkill','FightSkillEffect','FightPlay','FightProjectile','FightSettlement']:
    previous=json.loads(git('show',f'{head}:./client/Assets/Data/Jsons/Excels/{table}Config.bytes'))['data']
    now=exported(table)
    assert all(now[int(key)]==prior for key,prior in previous.items()),table
    assert [key for key in now if str(key) in previous]==list(map(int,previous)),table

for i in ids:
    r=rules[i]
    assert r['WinsNeeded']==3 and r['RegularRewardPolicy']==0
    assert list(zip(r['RewardItemIDs'],r['RewardAmounts'],strict=True))==[(x['Id'],x['Num']) for x in b[i]['Reward']]
    assert entries[i]['DropTipItemID']==b[i]['DropTips']
    assert entries[i]['RecommendPower']==b[i]['RecommendPower']
    assert entries[i]['RequiredTaskID']==60101
assert exported('ExploreHornSetting')[1]['ResetUtcOffsetHours']==8
for j in range(6,21):
    area = areas[j]
    gates = {q['Type']['name']:q['Value'] for q in a[j]['UnlockNeedCondition']}
    assert area['BossIDs']==a[j]['Boss']
    assert gates=={'PassedBoss':a[j-1]['Boss'][-1],'ServerDay':area['RequiredServerDay']}
    assert area['RequiredBossIDs']==[gates['PassedBoss']]
    assert area['NeedServerOpenDay']==a[j]['NeedServerOpenDay']
events = exported('ExploreRandomEvent')
assert len(events)==223 and all(q['ConsumerAvailable'] for q in events.values())
tower = exported('TowerFloor')
unlock = raw('featureunlock')
original_tasks = {t['TaskID']:t for t in raw('task')}
order = original('chaptertask')
with (root/'tools/full-game-gap-audit/future-425.csv').open(encoding='utf-8-sig',newline='') as f:
    history = {int(r['task_id']):r for r in csv.DictReader(f)}

def join(seq):
    return '|'.join(map(str,seq))

def missing_for(ids,base):
    return [i for i in ids if i not in base]

handoff=[]
for ch in range(41,115):
    assert chapters[ch]['TaskIDs']==order[ch]['TaskId']
    for pos,key in enumerate(order[ch]['TaskId'],1):
        t = original_tasks[key]
        local = tasks[key]
        old = history[key]
        cond = t['FinishConditionType']['name']
        param = t['FinishConditionValues'].get('Param1',0)
        goal = t['FinishValue']
        assert (ch,pos,cond)==(int(old['chapter']),int(old['position']),old['condition'])
        assert local['SourceConditionType']==t['FinishConditionType']['value']
        assert local['FinishValue']==goal and local['Param1']==param
        assert local['Param2']==t['FinishConditionValues'].get('Param2',0)
        assert local['Param3']==t['FinishConditionValues'].get('Param3',0)
        target,region,cost,note,suppliers = 0,0,'','',[]
        if cond=='PassedBattleId':
            target=param
            note=f"需胜{b[target]['PassedNeedWinTeamNum']}路"
        elif cond=='GuildLevelTo':
            v=villages[goal]
            target=v['RequiredBossID']
            cost=f"{v['CostItemID']}×{v['Cost']}"
            note=f"村庄{goal}级"
        elif cond=='AreaExploreLevelTo':
            region=param
            levels_used=sorted((r for r in levels.values() if r['AreaID']==region and r['Level']<goal),key=lambda r:r['Level'])
            assert len(levels_used)==goal-1 and all(r['AllowUpgrade'] and r['RequiredTaskID']==60756 for r in levels_used)
            item,={r['CostItemID'] for r in levels_used}
            amount=sum(r['CostAmount'] for r in levels_used)
            supply=0
            for i in a[region]['Boss']:
                gained=sum(q['Num'] for q in b[i]['Reward'] if q['Id']==item)
                if gained:
                    suppliers.append(i)
                    supply+=gained
                if supply>=amount:
                    break
            assert supply>=amount
            target=suppliers[-1]
            cost=f"{item}×{amount}"
            note="从1级累计，须已领取60756并选中本区"
        elif cond=='CumulativeAdventureSelectArea':
            region=param
            target,=areas[region]['RequiredBossIDs']
            note='解锁后选区，需实测引导确认'
        elif cond=='BuildingUpLevelTo':
            owners={i for i,r in buildings.items() if r['BuildingID']==param and r['Level']<=goal}
            assert any(buildings[i]['Level']==goal for i in owners)
            requirements=sorted({(q['Type'],q['Value']) for q in conditions.values() if q['OwnerKind']==2 and q['OwnerID'] in owners})
            note='累计建筑条件 '+join(f'{u}={v}' for u,v in requirements)
            region=max((v for u,v in requirements if u==1),default=0)
            if region:
                target,=areas[region]['RequiredBossIDs']
        elif cond=='ClearDesignatedDungeonChapter':
            note=f"塔层{tower[param]['Layer']}，核钥匙及战力"
        elif cond=='AssembleAreaQualityRandomBoss':
            region=param
            target,=areas[region]['RequiredBossIDs']
            note=f"随机事件已启用{sum(r['AreaID']==region for r in events.values())}个，胜次和集结文案待核"
        else:
            note=old['prerequisite']
        if target and not region:
            region=b[target]['AreaId']
        required=[]
        if target:
            group=a[b[target]['AreaId']]['Boss']
            required=group[:group.index(target)+1]
        chain=fixed[:fixed.index(target)+1] if target else []
        before_gap=missing_for(chain,existing_entries)
        current_gap=missing_for(chain,current)
        assert not current_gap
        day=areas[region]['RequiredServerDay'] if region else 0
        state='按现有观察项核配表'
        if ch==114:
            state='先核MW-053末章计数与结束规则'
        elif cond=='CumulativeAdventureSelectArea':
            state='配表前核选区引导及历史选区'
        elif cond=='ForgeAnyEquipment':
            state='配表前联验MW-051激活基线'
        elif cond=='ClearDesignatedDungeonChapter':
            state='配表前核塔层、钥匙及战力'
        elif cond in ('BuildingUpLevelTo','GuildLevelTo'):
            state='配表前核升级条件、成本与耗时'
        features=[r['ID']['name'] for r in unlock if any(q['Type']['name']=='ChapterTask' and q['Value']==key for q in r['UnlockNeedCondition'])]
        handoff.append(dict(chapter=ch,position=pos,task=key,description=t['TaskDescription'],condition=cond,param1=param,
            param2=local['Param2'],goal=goal,region=region or '',serverDay=day or '',
            gate=join(areas[region]['RequiredBossIDs']) if region else '',target=target or '',inAreaChain=join(required),
            cost=cost,materialSources=join(suppliers),batchDependency=join(i for i in required if i in ids),
            firstGapBefore500=next(iter(before_gap),''),firstGapNow=next(iter(current_gap),''),
            totalPrerequisites=len(chain),immediatePrevious=chain[-2] if len(chain)>1 else '',
            recommendPower=b[target]['RecommendPower'] if target else '',
            batchChainCount=len(set(chain)&set(ids)),state=state,guide=local['GuideID'],jobs=old['jobs'],
            conditionType=local['TaskConditionType'],firstClearObserver='BattleSystem.ReportPassed/ReportProgress' if cond=='PassedBattleId' else '',
            sourceTaskID=key,
            feature=join(features),consumer=old['consumer'],note=note,
            assets='待配置' if current_gap else ('见本批资源及运行矩阵' if set(ids)&set(required) else '沿原系统核验'),
            dispatch='未派发，需联验' if ch<114 else '未派发，另核MW-053'))
assert len(handoff)==len(history)==425
anchor=next(row for row in handoff if row['task']==63952)
assert anchor['target']==111005 and anchor['inAreaChain']=='111001|111002|111003|111004|111005'
assert anchor['gate']=='110040' and anchor['serverDay']==15 and anchor['firstGapBefore500']==111001
with (out/'MAINLINE-HANDOFF.csv').open('w',encoding='utf-8-sig',newline='') as f:
    writer=csv.DictWriter(f,fieldnames=handoff[0],lineterminator='\n')
    writer.writeheader()
    writer.writerows(handoff)
for field in ['firstGapBefore500','firstGapNow']:
    print(field,next(((pos,r['chapter'],r['position'],r['task'],r[field]) for pos,r in enumerate(handoff) if r[field]),None))
print('remaining',len(set(fixed)-current),'by area',Counter(b[i]['AreaId'] for i in set(fixed)-current))


