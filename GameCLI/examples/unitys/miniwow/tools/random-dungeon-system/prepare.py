"""Project the supplied MW-072 snapshot into the MW-070 source plan format."""
import json
import shutil
import sys
from pathlib import Path

import openpyxl

root = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(root / 'tools/hero-system/completion'))
from prepare_playback_config import original, exported, new_play, play_fields, projectile, monster_speed

out = root / 'client/Library/GameCLI/RandomDungeon'
out.mkdir(parents=True, exist_ok=True)
sheets = []
def sheet(book, name, rows, fields=()):
    sheets.append(dict(file='prop'+book+'.xlsx', sheet=name, fields=fields, rows=rows))

def source(name):
    return json.loads((root / 'research/config-study/tables'/('tb'+name+'.json')).read_bytes())

language = openpyxl.load_workbook(root/'config/propLanguage.xlsx', read_only=True)
assert not any(any(row[4:8]) for row in list(language.active.values)[3:])
shutil.copy2(root/'config/propLanguage.xlsx', out/'language-before.xlsx') if not (out/'language-before.xlsx').exists() else None
texts = {r[0]:r[1] for r in list(openpyxl.load_workbook(root/'config/propCommonText.xlsx',read_only=True).active.values)[3:] if r[0]}
added = []
def label(alias, value):
    alias = 'TEXT_'+alias
    if alias not in texts:
        texts[alias] = max(texts.values())+1
        added.append(dict(ID=alias,NumID=texts[alias],Context=value))
    return texts[alias]

for alias, value in dict(TAX_DAILY_TOTAL='今日 {0}', TAX_HISTORY='历史', TAX_MATERIAL_COUNT='物资×{0}',
        TAX_COLLECTED='已领取税金 {0}', TAX_AVAILABLE='可领取税金 {0}', BATTLE_SEARCH='副本搜索', BATTLE_SEARCH_REFRESH='刷新',
        BATTLE_SEARCH_TIME='下次自动刷新: {0}', BATTLE_SEARCH_BUSY='集结完成，请出发！',
        BATTLE_SEARCH_FULL='暂无可替换的事件', BATTLE_SEARCH_LACK='副本随机券不足', BATTLE_SEARCH_COST='x{0}').items():
    label(alias,value)
global_row = source('global')[0]
ticket = global_row['AdventureEventRefreshNeedItem']
search = dict(ID=1, TicketID=ticket['Id'], Cost=ticket['Num'], Capacity=global_row['AdventureRandomEventShowNum'],
              AliveSeconds=global_row['AdventureRandomEventAliveTime'],
              Hours=[v['Hour'] for v in global_row['AdventureRandomEventRefreshStage']], RequiredTaskID=60432)
assert search['Capacity']==global_row['AdventureRandomEventRefreshNum']
sheet('Explore','ExploreSearch',[search],[(k,'List<int>' if k=='Hours' else 'int') for k in search])
events, battles, groups, monsters, items, plays, attrs = map(original,
    ['adventurerandomevent','battle','monstergroup','monster','item','skillplay','attribute'])
areas = exported('ExploreArea')
existing = {name:exported(name) for name in ('FightRule','FightLane','FightModel','FightWave','BattleEntry',
    'FightSettlement','FightPlay','FightModelSkill','FightProjectile','HomeBuildingItem')}
new = {name:[] for name in existing}
def append(name,row):
    if row['ID'] not in existing[name]:
        new[name].append(row)
        existing[name][row['ID']]=row

def template(name,i,**values):
    row = existing[name][i].copy()
    row.update(values)
    append(name,row)

localized = {row['ID']: row['SimpleChinese'] for row in source('language')}

def reward_name(reward):
    name = items[reward['Id']]['Name']
    return localized.get(name, name)

pool, models, scenes, use_groups = set(),set(),set(),set()
projected=[]
for i,e in events.items():
    b = battles[e['TypeEffect']['BattleId']]
    stage,area=b['ID'],b['AreaId']
    assert area==e['AreaId'] and len(b['WaveRule'])==5
    scenes.add(b['Scene'])
    materials=[p for p in b['RewardPreview'] if p['Num']>0 and items[p['Id']]['ItemType']['name']=='Material']
    assert materials
    pool.update(p['Id'] for p in materials)
    projected.append(dict(ID=i,MaterialItemIDs=[p['Id'] for p in materials],MaterialWeights=[p['Num'] for p in materials],
        BonusDraws=b['BattleDrop']['Num'],DropID=b['BattleDrop']['DropID'],ConsumerAvailable=int(i in (1,2,3,4))))
    title=label('RANDOM_STAGE_'+str(stage),b['BattleName'])
    desc='、'.join(reward_name(r)+'×'+str(r['Num']) for r in e['Reward'])
    template('BattleEntry',201002,ID=stage,AreaID=area,RecommendPower=b['RecommendPower'],NameTextID=title,
        AreaTitleTextID=areas[area]['NameTextID'],DescriptionSourceTextID=label('RANDOM_REWARD_'+str(stage),
        '探索事件奖励：'+desc+'（胜利后手动领取）' if desc else '无额外事件奖励'))
    template('FightRule',201002,ID=stage,RoomPath='Assets/Data/Scenes/'+('FirstBattle/' if b['Scene']=='map_11' else 'Battle/')+b['Scene']+'.prefab')
    template('FightSettlement',201002,ID=stage,AreaID=area,FinalBossID=areas[area]['BossIDs'][-1],
             MapNameTextID=label('RANDOM_MAP_'+b['Scene'].upper(),b['SceneName']),StageNameTextID=title,FailTipIDs=b['FailTips'])
    for lane in (1,2,3):
        template('FightLane',20100200+lane,ID=stage*100+lane,StageID=stage)
    def group(key):
        ids=b[key+'MonsterGroup']
        assert len(ids)==1
        use_groups.update(ids)
        return groups[ids[0]]['Monster']
    normal,elite=group('Normal'),group('Elite')
    models.update(v['Id'] for v in normal+elite)
    for w in b['WaveRule']:
        append('FightWave',dict(ID=stage*100+w['Wave'],StageID=stage,Wave=w['Wave'],Monsters=[],Health=[],
            DamageDivisor=1,MiddleMonsters=[],LowerMonsters=[],MinCount=w['Num']['Min'],MaxCount=w['Num']['Max'],
            WaveRule=w['Rule']['value'],NormalMonsters=[v['Id'] for v in normal],NormalWeights=[v['Num'] for v in normal],
            EliteMonsters=[v['Id'] for v in elite],EliteWeights=[v['Num'] for v in elite]))
assert (len(events),len(areas),len(scenes),len(models),len(use_groups))==(223,20,23,1561,446)
sheet('Explore','ExploreRandomEvent',projected,[('MaterialItemIDs','List<int>'),('MaterialWeights','List<int>'),('BonusDraws','int'),('DropID','int')])
for i in sorted(models):
    m=monsters[i]
    assert not m['Skill']
    stats={r['AttributeID']:r['Min'] for r in m['BaseAttributeRange']}
    play=m['AttackPlayId']
    p=plays[play]
    if play not in existing['FightPlay']:
        append('FightPlay',dict(new_play(p,{}),**play_fields(p)))
    if p['FireBullet']:
        append('FightProjectile',projectile(p))
    ref=next((key for key in range(30085,30092) if monsters[key]['Model']==m['Model']),None)
    template('FightModel',ref or 30085,ID=i,AttackPlayID=play,Level=m['MonsterLevel'],Column=m['Column'],
        DisplayHeight=existing['FightModel'][ref]['DisplayHeight'] if ref else 0,
        IsElite=m['MonsterQuality']['name']=='Elite',IsBoss=False,EnemyAttack=stats[4100],EnemyHealth=stats[4101],
        EnemyArmor=stats[4107],Gold=m['Gold'],Speed=monster_speed(m,attrs))
    template('FightModelSkill',30085,ID=i)
for model in json.loads((Path(__file__).with_name('area2-refs.json')).read_bytes())['models']:
    row=existing['FightModel'][model['id']]
    if row in new['FightModel']:
        row['DisplayHeight']=model['displayHeight']
    elif abs(row['DisplayHeight']-model['displayHeight'])>1e-6:
        new['FightModel'].append(dict(ID=model['id'],DisplayHeight=model['displayHeight']))
icons={}
for i in sorted(pool | {83009}):
    r=items[i]
    icon=r['Icon'].split('/')[-1]+'.png'
    path='Assets/Data/Widgets/Common/Icons/'+icon
    original_path=root/'extracted-resources/fairygui/CommonIcon/material'/icon
    if i==83009:
        original_path=original_path.parent.parent/icon
        icons['Assets/Data/Widgets/Common/Icons/small_sousuo.png']=str(original_path.parent/'small_sousuo.png')
    if not (root/'client'/path).exists():
        assert original_path.exists(),icon
        icons[path]=str(original_path)
    q=r['Quality']['value']
    if i in existing['HomeBuildingItem']:
        prior=existing['HomeBuildingItem'][i]
        updates={}
        if not prior['SmallIconPath']:
            assert r['SmallIcon']==r['Icon']
            updates['SmallIconPath']=prior['IconPath']
        if not prior['QualityFramePath']:
            updates['QualityFramePath']=f'Assets/Data/Widgets/Common/Icons/common_bg_{21+q}.png'
        if updates:
            new['HomeBuildingItem'].append(dict(ID=i,**updates))
        continue
    append('HomeBuildingItem',dict(ID=i,NameTextID=label('RANDOM_ITEM_'+str(i),r['Name']),
        DescriptionTextID=label('RANDOM_ITEM_DESC_'+str(i),r['Desc'] or r['Name']),IconSource=r['Icon'],IconPath=path,
        UseSeconds=0,SmallIconPath=path if i!=83009 else 'Assets/Data/Widgets/Common/Icons/small_sousuo.png',QualityFramePath=f'Assets/Data/Widgets/Common/Icons/common_bg_{21+q}.png',
        SourceGuideID=0,SourceTextID=0,Tier=r['Tier'],Quality=q))
for name,rows in new.items():
    sheet('Recruit' if name=='BattleEntry' else 'HomeBuilding' if name=='HomeBuildingItem' else 'Fight',name,rows)
sheet('CommonText','CommonText',added)
print({s['sheet']:len(s['rows']) for s in sheets})
(out/'source.json').write_text(json.dumps(dict(sheets=sheets),ensure_ascii=False),encoding='utf8')
(out/'icons.json').write_text(json.dumps(icons),encoding='utf8')
if '--apply-icons' in sys.argv:
    for target,src in icons.items():
        shutil.copyfile(src,root/'client'/target)

