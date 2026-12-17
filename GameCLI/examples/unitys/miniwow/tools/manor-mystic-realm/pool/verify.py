"""Cross-check the original, workbook, installed tables, old receipts, and production calls in memory."""
from pathlib import Path
import hashlib
import json
import subprocess
import sys

assert __debug__
HERE=Path(__file__).resolve().parent
ROOT=HERE.parents[2]
sys.path.insert(0,str(ROOT/'tools/explore-system/configuration'))
from prepare_regions import read_sheet, encode


def source(name):
    return json.loads((ROOT/'research/config-study/tables'/('tb'+name+'.json')).read_bytes())


def table(name):
    return {int(i):r for i,r in json.loads((ROOT/'client/Assets/Data/Jsons/Excels'/(name+'Config.bytes')).read_bytes())['data'].items()}


def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def compare(name,expected):
    actual=table(name)
    assert actual=={r['ID']:r for r in expected},name
    workbook=read_sheet('propRecruit.xlsx',name)
    assert len(workbook)==len(actual)==len(expected)
    assert len({r['ID'] for r in workbook})==len(workbook)
    for row in workbook:
        configured=actual[row['ID']]
        assert set(configured)==set(row)
        for k,value in configured.items():
            assert row[k]==(encode(value) if type(value)==list else value),(name,row,k,value)


pool=table('RecruitCallPool')
original=source('herocallpool')
heroes={h['ID']:h['HeroQuality']['value'] for h in source('hero')}
growth=table('HeroGrowth')
old=set()
for r in original:
    old.add(r['HeroId'])
    assert pool[r['ID']]==dict(ID=r['ID'],PoolID=r['PoolId'],HeroID=r['HeroId'],
        Probability=r['Probability'],NeedActive=r['NeedActive'],WishWeight=r['WishWeight'])
assert len(old)==len(original)==41 and len(pool)==57
assert set(pool)==set(range(1,58)) and {r['HeroID'] for r in pool.values()}==set(heroes)==set(range(125,182))
assert len(set(r['HeroID'] for r in pool.values()))==len(pool)
added=sorted(set(heroes)-old)
assert [pool[n]['HeroID'] for n in range(42,58)]==added
for identity,row in pool.items():
    k=row['HeroID']
    assert row['PoolID']==heroes[k]==growth[k]['Quality']
    assert row['Probability']==20 and row['NeedActive'] is False and row['WishWeight']==0
    if k in added:
        assert row['PoolID']==4 and any(r['PoolId']==row['PoolID'] and r['Probability']==row['Probability']
               and r['NeedActive']==row['NeedActive'] and r['WishWeight']==row['WishWeight'] for r in original)
compare('RecruitCallPool',list(pool.values()))
levels=[dict(ID=r['ID'],NeedExp=r['NeedExp'],PoolIDs=[e['Id'] for e in r['Drop']],
             Weights=[e['Num'] for e in r['Drop']]) for r in source('herocalllevel')]
compare('RecruitCallLevel',levels)
g,=source('global')
quality=g['HeroCallQualityWeight']
compare('RecruitCallQuality',[dict(ID=i,Weight=quality[key])
    for i,key in enumerate(['Elite','Rare','Epic','Legendary','Star'])])
base=g['HeroCallBase']
repeat=g['HeroCallOnceAgain']
refresh=g['HeroCallRefresh']
whistle,=[r for r in source('item') if r['Id']==base['NeedItem']]
compare('RecruitCallSetting',[dict(ID=1,CostItemID=base['NeedItem'],CostCount=base['NeedNum'],
    Multiple=base['Multiple'],DiamondID=g['DiamondId'],WhistleDiamondPrice=whistle['Price'],
    SecondDiscount=repeat['SecondDiscount'],ThirdDiscount=repeat['ThirdDiscount'],
    FreeRefreshTimes=refresh['FreeRefreshTimes'],RefreshDiamondCount=refresh['RefreshNeedDiamondNum'],
    SystemRefreshTimes=refresh['SystemRefreshTimes'],InvalidSeconds=refresh['InvalidTime'],
    AutoDeployedHeroes=g['AutoDeployedHeroes'])])
assert len(levels)==100
groups=[]
for poolId in range(1,5):
    active=[r['ID'] for r in levels if r['Weights'][r['PoolIDs'].index(poolId)]>0]
    assert active==list(range(min(active),max(active)+1))
    group=[r['HeroID'] for r in pool.values() if r['PoolID']==poolId]
    groups.append(dict(pool=poolId,old=sorted(set(group)&old),added=sorted(set(group)-old),
                members=len(group),each=20,total=20*len(group),activeLevels=[min(active),max(active)]))
assert [r['members'] for r in groups]==[5,10,17,25]
result=dict(groups=groups,quality=quality,levels=len(levels),hashes={})
for folder,files in [('research/config-study/tables',['tbhero.json','tbherocallpool.json','tbherocalllevel.json','tbglobal.json']),
                     ('client/Assets/Data/Jsons/Excels',[f'RecruitCall{k}Config.bytes' for k in ('Level','Pool','Quality','Setting')]),
                     ('client/Assets/Scripts/Systems/Recruit',['RecruitEntity.cs','RecruitEntity.Dynamic.cs','RecruitEntity.Rewards.cs'])]:
    for file in files:
        result['hashes'][folder+'/'+file]=sha(ROOT/folder/file)
for path in [HERE/'Pool.csproj',HERE.parent/'restore/Restore.csproj']:
    run=subprocess.run(['dotnet','run','--project',str(path),'-c','Release'],cwd=ROOT,
                       encoding='utf8',capture_output=True)
    if run.returncode:
        raise RuntimeError(run.stdout+run.stderr)
    result[path.stem]=run.stdout.splitlines()
    print(run.stdout)
(HERE/'result.json').write_text(json.dumps(result,indent=2,ensure_ascii=False)+'\n',encoding='utf8')
print(groups)

