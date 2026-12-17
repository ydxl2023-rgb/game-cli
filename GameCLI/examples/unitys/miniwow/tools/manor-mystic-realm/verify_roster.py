"""Read persisted Unity references by GUID. No Editor calls or writes to Assets."""
from pathlib import Path
import re
import struct
from roster_all import ROOT, ALL, ids, deployment, exported, heroes, save, native

assert __debug__
client=ROOT/'client'
widgets=client/'Assets/Data/Widgets'
links={}
for meta in (client/'Assets/Data').rglob('Skeleton.asset.meta'):
    guid=re.search(r'^guid: (\w+)',meta.read_text(),re.M)[1]
    links[guid]=meta.parent.name


def keys(s):
    return list(struct.unpack('<'+'i'*(len(s)//8),bytes.fromhex(s)))


def values(raw,field):
    data=re.search('^  '+field+r':\n((?:  - .*\n)+)',raw,re.M)
    assert data,field
    return [line[4:] for line in data[1].splitlines()]


def catalog(path,key):
    data=(widgets/(path+'.prefab')).read_text(encoding='utf8')
    order=keys(re.search('^  '+key+r': (\w+)',data,re.M)[1])
    assert set(order)==set(ALL) and len(order)==len(ALL),(path,len(order),set(ALL)-set(order))
    return order,data


def models(path,key,field):
    order,data=catalog(path,key)
    for k,row in zip(order,values(data,field),strict=True):
        guid=re.search(r'guid: (\w+)',row)[1]
        assert links[guid]==heroes[k]['FightModel'][0].split('/')[0],(path,k,links[guid])
    return dict(page=path,field=field,count=len(order),sha256=native.digest(widgets/(path+'.prefab')))


order,data=catalog('Battle/UIBattleDeployment','appearanceIds')
for field,key in [('bodyPaths','body'),('halfPaths','half'),('cardFramePaths','frame'),('nameBackingPaths','ribbon')]:
    for k,row in zip(order,values(data,field),strict=True):
        assert row and (client/row).is_file(),(field,k,row)
        if k in ids:
            assert row==deployment(k)[key]
pages=[models(*args) for args in [('Battle/UIFight','heroIds','heroes'),
    ('Battle/UIBattleEntry','heroIds','heroModels'),('Hero/UIHero','modelIds','models'),
    ('Recruit/UIRecruitCall','modelIds','models'),('Recruit/UIHeroReward','heroIds','skeletons')]]
order,data=catalog('Battle/UIBattleEntry','modelIds')
for field in ['portraits','rawPortraits','portraitBackings']:
    for k,v in zip(order,values(data,field),strict=True):
        assert 'guid:' in v,(k,field,v)
town=client/exported('Scene')[10002]['Path']
data=town.read_text(encoding='utf8')
actors={int(a):(int(h),s) for a,h,s in re.findall(
    r'  - actorId: (\d+)\n    configId: (\d+)\n(?:    .*\n)*?    shape: \{fileID: (\d+)\}',data)}
recruits=values(data,'recruits')
configured=exported('RecruitHero')
assert len(set(recruits))==len(recruits)==56
for k,row in configured.items():
    if k==125:
        continue
    owner,shape=actors[row['ActorID']]
    assert owner==k and '{fileID: '+shape+'}' in recruits,(k,owner,shape)
services=re.findall(r'^  (?:heroIds|resultHeroIds): (\w+)',data,re.M)
assert len(services)==3 and all(sorted(keys(service))==list(ALL) for service in services)
report=dict(pages=pages,world=len(recruits),starter=125,services=len(services),nativeDeployment=len(order),
            sceneSha256=native.digest(town))
save(Path(__file__).with_name('hero-bindings.json'),report)
print(report)

