"""Offline reporting only. Read sealed ledger indices, original data and installed resources."""
import csv,json,hashlib,html
from pathlib import Path
from collections import Counter,defaultdict
assert __debug__
d=Path(__file__).resolve().parents[1]
root=d.parents[2]
client=root/'client'
def read(file): return json.loads(file.read_bytes())
def matrix(name):
    with (d/(name+'.csv')).open(encoding='utf-8-sig',newline='') as stream:
        return list(csv.DictReader(stream))
def original(name): return {r['ID']:r for r in read(root/f'research/config-study/tables/tb{name}.json')}
def table(name):
    f=client/f'Assets/Data/Jsons/Excels/{name}Config.bytes'
    raw=read(f)['data']
    assert all(int(k)==r['ID'] for k,r in raw.items())
    return {int(k):v for k,v in raw.items()}
def sha(f): return hashlib.sha256(f.read_bytes()).hexdigest()
areas=original('battlearea')
stages=original('battle')
ordered=[s for k in range(6,11) for s in areas[k]['Boss'][16 if k==6 else 0:]]
assert len(set(ordered))==len(ordered)==174
battles=matrix('battles')
assert [int(x['stage']) for x in battles]==ordered
scenes={r['scene']:r for r in matrix('scenes')}
assert Counter(x['scene'] for x in battles)=={k:int(v['count']) for k,v in scenes.items()}
resources=matrix('resources')
assert len(scenes)==10 and len({r['GUID'] for r in resources})==len(resources)
for row in resources:
    p=client/row['target']
    assert sha(p)==row['targetSHA256'] and 'guid: '+row['GUID'] in Path(str(p)+'.meta').read_text(),p
models=defaultdict(list)
for m in matrix('monsters'): models[int(m['stage'])].append(m)
entries,rules,waves,lanes,settlements,identities,plays,skills=[table(k) for k in
    ('BattleEntry','FightRule','FightWave','FightLane','FightSettlement','FightModel','FightPlay','FightSkill')]
fixed={k for k,r in entries.items() if r['Mode']==0}
missing={a:sorted(set(v['Boss'])-fixed) for a,v in areas.items() if set(v['Boss'])-fixed}
assert {a:len(ids) for a,ids in missing.items()}==dict.fromkeys(range(11,21),50)
assert len(fixed)==304 and len(entries)-len(fixed)==223
assert table('TaskChapter')[40]['NextChapterID']==0
fights=defaultdict(list)
for r in matrix('fights'):
    if r['mode']=='formal': fights[int(r['stage'])].append(r)
rewards=Counter()
paid=Counter()
logic=d/'report/logic'
assert sha(logic/'logic.jsonl')==read(logic/'logic-check.json')['sha256']
reports=[json.loads(s) for s in (logic/'logic.jsonl').read_bytes().splitlines()]
assert [r['id'] for r in reports]==ordered
for r in reports:
    assert not r['error'] and not r['grantedRewards'] and len(r['roads'])==3
    assert r['roomPath']==rules[r['id']]['RoomPath']
    assert r['wins']==sum(l['won'] for l in r['roads'])
    assert r['won']==(r['wins']>=rules[r['id']]['WinsNeeded'])
results=[]
for index,row in enumerate(battles):
    i=int(row['stage'])
    a=int(row['area'])
    src=stages[i]
    assert a==src['AreaId']==entries[i]['AreaID']==settlements[i]['AreaID']
    assert src['Scene']==row['scene'] and rules[i]['RoomPath']==scenes[row['scene']]['target']
    assert entries[i]['RecommendPower']==src['RecommendPower'] and int(row['previous'])==([106016]+ordered)[index]
    assert list(zip(rules[i]['RewardItemIDs'],rules[i]['RewardAmounts'],strict=True))==[(x['Id'],x['Num']) for x in src['Reward']]
    rewards.update(dict(zip(rules[i]['RewardItemIDs'],rules[i]['RewardAmounts'])))
    assert len(models[i])==len({x['monster'] for x in models[i]})==8
    for m in models[i]:
        item=identities[int(m['monster'])]
        assert item['DisplayHeight']>0 and item['AttackPlayID'] in plays
        if item['SkillID']: assert skills[item['SkillID']]['PlayID']==item['SkillPlayID'] in plays
    for j in (1,2,3):
        w=waves[i*100+j]
        assert lanes[i*100+j]['MonsterID']==int(row['boss'])
        assert w['Monsters']==w['MiddleMonsters']==w['LowerMonsters']==list(map(int,row[f'wave{j}'].split('|')))
    runs=fights[i]
    wins=[r for r in runs if r['first']=='True']
    assert len(wins)<=1
    if wins:
        assert wins[0]['granted']==row['reward'] and wins[0]['receipts']=='1'
        paid.update(dict(zip(rules[i]['RewardItemIDs'],rules[i]['RewardAmounts'])))
    def join(k):return ' / '.join(x[k] for x in runs)
    status='首通核奖' if wins else '挑战未胜' if runs else '未挑战'
    block='' if wins else '战斗失败' if runs else '日期及前置' if a>=9 else '代表抽样外或前置'
    results.append(dict(area=a,stage=i,logicWins=reports[index]['wins'],logicError=reports[index]['error'],mode='隔离副本真实挑战' if runs else '隔离装配检查',previous=row['previous'],
        actualPrevious=join('required'),battle=status,lanes=join('lanes'),first=join('first'),settlement=join('status'),
        granted=join('granted'),before=join('before'),after=join('after'),unlockedAreas=join('unlocked'),
        nextStage=ordered[index+1] if index+1<len(ordered) else '地区11资格',nextObserved='后续已挑战' if index+1<len(ordered) and fights[ordered[index+1]] else '未证实',
        run=join('run'),checkpoint=join('paid'),returned=join('returned'),media=join('fixed-settlementPTS'),blocker=block,
        scene=row['scene'],boss=row['boss']+' '+next(x['name'] for x in models[i] if x['monster']==row['boss']),
        models=' '.join(sorted(set(x['model'].split('/')[0] for x in models[i]))),resources='装配已核',
        config='导出已核',reward=row['reward'],acceptance='战报已核' if wins else '业务未通过' if runs else '业务未验'))
assert rewards=={70047:348,70008:17400,83101:3,83102:10,83103:10,83104:10,83105:10}
stats=dict(logic=read(logic/'logic-check.json')['summary'],areas=dict(Counter(x['area'] for x in results)),scenes=len(scenes),resources=len(resources),
    newResources=sum(r['status']=='new' for r in resources),rewards=rewards,paid=paid,
    challenged=sum(bool(fights[i]) for i in ordered),cleared=sum(x['battle']=='首通核奖' for x in results),
    remaining=sum(map(len,missing.values())),missingByArea={k:len(v) for k,v in missing.items()},
    evidence=dict(Counter(r['battle'] for r in results)),sessions=matrix('quick-sessions'))
with (d/'results.csv').open('w',encoding='utf-8-sig',newline='') as f:
    writer=csv.DictWriter(f,fieldnames=list(results[0]))
    writer.writeheader()
    writer.writerows(results)
(d/'validation.json').write_text(json.dumps(stats,indent=2,ensure_ascii=False)+'\n',encoding='utf8')
page=(d/'report/template.html').read_text(encoding='utf8')
(d/'index.html').write_text(page.replace('DATA_HERE',json.dumps(results,ensure_ascii=False).replace('<',r'\u003c')),encoding='utf8')
print({k:v for k,v in stats.items() if k!='sessions'})

