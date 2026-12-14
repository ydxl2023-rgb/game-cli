"""Independent observations over source rows, native traces and detached outputs."""
from collections import Counter
from copy import deepcopy
from pathlib import Path
import json

ROOT=Path(__file__).resolve().parents[3]


def source(name):
    return json.loads((ROOT/'research/config-study/tables'/('tb'+name+'.json')).read_bytes())


def check_trade(path, hero, item, recipe):
    records=[json.loads(row) for row in path.read_text(encoding='utf-8-sig').splitlines() if row.strip()]
    assert not any('samplerError' in row for row in records)
    frames=[row for row in records if row.get('homePresent')]
    assert records[-1]['samplerStopped'] and len(frames)>3
    assert all(a['frame']<b['frame'] for a,b in zip(frames,frames[1:]))
    def order(frame):
        return next((row for row in frame['purchases'] if row['equipmentId']==item['id'] and row['heroId']==hero),None)
    def route(frame):
        return frame['actualOwnerFields']['routes'].get(str(hero))
    pending=[i for i,row in enumerate(frames) if order(row)]
    assert pending[0]>0 and len({order(frames[i])['purchaseId'] for i in pending})==1
    arrival=next(i for i in pending if route(frames[i]) and route(frames[i])['arrived'])
    paid=next(i for i in pending if order(frames[i])['committed'])
    retired=pending[-1]+1
    assert pending[0]<arrival<paid<retired<len(frames)
    start=frames[arrival]
    person=str(hero)
    actor=route(start)['actorId']
    def buyer(row):
        return next(a for a in row['actors'] if a['actorId']==actor)
    assert buyer(start)['phase']=='Waiting'
    assert sum((x-y)**2 for x,y in zip(buyer(start)['position'],route(start)['destination']))<.040001
    assert any(buyer(frame)['route'] and buyer(frame)['position']!=buyer(start)['position']
               for frame in frames[pending[0]:arrival])
    destination=next(p for p in start['counterPoints'] if p['name']=='Point_'+str(recipe['BuildingID']))
    assert sum((x-y)**2 for x,y in zip(destination['position'],route(start)['destination']))<9.01
    assert route(frames[paid-1])['arrivedSeconds']<.5<=route(frames[paid])['arrivedSeconds']+.000001
    assert route(frames[retired-1])['arrivedSeconds']+frames[retired]['deltaTime']+.002>=2.5
    base=frames[pending[0]-1]['economy']
    assert all(row['economy']['blacksmith']==base['blacksmith'] for row in frames[pending[0]:paid])
    expected=deepcopy(base['blacksmith'])
    owners=expected[['armor','equipped','rings'][recipe['Slot']]]
    expected['shelf'].remove(item)
    if person in owners:
        expected['shelf'].append(owners[person])
    owners[person]=item
    key=str(item['recipeId'])
    expected['sold'][key]=expected['sold'].get(key,0)+1
    shop=str(recipe['BuildingID'])
    if shop=='60002':
        expected['revenue']+=recipe['Price']
    else:
        expected['income'][shop]=expected['income'].get(shop,0)+recipe['Price']
    assert all(row['economy']['blacksmith']==expected for row in frames[paid:])
    assert base['heroId']==hero
    assert all(row['economy']['heroGold']==base['heroGold'] for row in frames[pending[0]:paid])
    assert all(row['economy']['heroGold']==base['heroGold']-recipe['Price'] for row in frames[paid:])
    assert frames[paid]['economy']['items']['70001']==frames[paid-1]['economy']['items']['70001']
    assert frames[paid]['economy']['healthPoints'][person]<=frames[paid-1]['economy']['healthPoints'][person]
    assert any(person in v['fields']['results'] for frame in frames[paid:] for v in frame['purchaseViews'])
    assert not route(frames[-1]) and all(person not in v['fields']['visuals'] and person not in v['fields']['results']
                                        for v in frames[-1]['purchaseViews'])
    return {name:{k:frames[i][k] for k in ('ticks','frame','gameTime','realTime')}
            for name,i in [('reserved',pending[0]),('arrived',arrival),('paid',paid),('retired',retired)]}


def recover(row):
    return Counter({str(item['Id']):item['Num'] for item in row['EquipmentDisassembly']})


def check_boundary(group,result):
    assert result['noLiveChange'] and result['detached'] and result['category']==group
    first=result['first']
    hero=str(result['hero'])
    rows={event['name']:event for event in result['events']}
    config={r['ID']:r for r in source('heroequip')}
    level={r['ID']:r for r in source('equipmentenhancelevel')}
    affix={r['ID']:r for r in source('equipmentaffixpack')}
    libs=source('equipmentaffixlib')
    def data(name):
        return rows[name]['data']
    def save(name):
        return data(name)['blacksmith']
    def worn(name):
        return save(name)['equipped'][hero]
    def reject(before,after):
        assert rows[after]['code']!=0 and data(before)==data(after), after
    def delta(before,after):
        out=Counter(data(after)['items'])
        out.subtract(data(before)['items'])
        return {key:value for key,value in out.items() if value}
    def allowed(lib,identity):
        return any(row['Lib']==lib and row['PackId']==affix[identity]['Pack'] for row in libs)
    reject('two-papers','reject-short')
    assert rows['forge']['code']==0 and save('forge')['nextId']==first+3
    made=sorted((row for row in save('forge')['shelf'] if row['id']>=first),key=lambda row:row['id'])
    assert [row['id'] for row in made]==list(range(first,first+3))
    assert all(row['recipeId']==520401 and len(row['affixes'])==1 and allowed(511,row['affixes'][0]) for row in made)
    assert save('forge')['randomState']!=save('three-papers')['randomState']
    costs={str(pair['Id']):-3*pair['Num'] for pair in config[520401]['FormulaCost']}
    assert delta('three-papers','forge')==dict(costs,**{'520401':-3})
    if group=='stock':
        reject('forge','replay-without-input')
        for before,after in [('lock','locked-batch'),('lock','duplicate'),('reserve','compete'),
                             ('reserve','reserved'),('overflow','capacity')]:
            reject(before,after)
        assert rows['reserve']['code']==rows['lock']['code']==rows['batch']['code']==0
        assert len(rows['reserve']['orders'])==1 and len(save('capacity')['shelf'])==301
        assert delta('declared-level-nine','batch')==recover(config[520401])+recover(config[520401])+recover(level[52040109])+recover(level[52040100])
    if group=='enhance':
        reject('declared-equipped','locked-region')
        reject('from-0','stale-level')
        reject('from-8','from-9')
        reject('declared-no-next','no-next')
        for old in range(9):
            before='declared-equipped' if old==0 else 'from-'+str(old-1)
            after='from-'+str(old)
            left,right=worn(before),worn(after)
            assert rows[after]['code']==0 and right['level']==old+1
            assert delta(before,after)=={str(p['Id']):-p['Num'] for p in level[52040100+old]['UpgradeNeed']}
            unlocked={1:511,4:512,7:513}.get(old+1)
            assert len(right['affixes'])==len(left['affixes'])+int(bool(unlocked))
            if unlocked:
                assert allowed(unlocked,right['affixes'][-1])
            for a,b in zip(left['affixes'],right['affixes']):
                assert affix[a]['Pack']==affix[b]['Pack']
                high=max(row['UpgradeNeed'] for row in affix.values() if row['Pack']==affix[a]['Pack'])
                assert min(affix[a]['UpgradeNeed']+1,high)<=affix[b]['UpgradeNeed']<=min(affix[a]['UpgradeNeed']+3,high)
    if group=='resale':
        assert rows['wallet-changed']['code']!=0 and save('wallet-changed')==save('reserve')
        assert rows['complete']['code']==rows['buy']['code']==rows['second']['code']==0
        listing=save('complete')['listings'][0]
        assert listing['item']==worn('before') and str(listing['seller'])==hero
        assert listing['price']==config[listing['item']['recipeId']]['AuctionPrice']
        assert listing['item'] in save('buy')['shelf'] and not save('buy')['listings']
        assert delta('complete','buy')=={'70001':-listing['price']}
        assert data('buy')['heroGold']==data('complete')['heroGold']+listing['price']
        assert save('complete')['sold']==save('buy')['sold']
        reject('buy','repeat')
        reject('second','at-expiry')
        assert rows['expire']['code']==1 and not save('expire')['listings']
        assert save('second')['listings'][0]['item'] in save('expire')['shelf']
        assert data('expire')['heroGold']==data('second')['heroGold']
        reject('expire','rollback')
    if group=='supply':
        reject('changed','stale')
        reject('buy','repeat')
        quote=rows['quote']['request']
        assert quote['materials'] and set(quote['materials'])<={'76055','76077','76078','76079'}
        assert quote['price']==100*sum(quote['materials'].values())
        assert delta('before','buy')==dict(quote['materials'],**{'70008':-quote['price']})
        assert save('before')==save('buy')
    return dict(rows=len(rows),detached=True,group=group,formalVerdict=False)

def check_attributes(rows):
    from cases import table
    pack={entry['ID']:entry for entry in source('equipmentaffixpack')}
    expected={entry['AttributeId'] for entry in pack.values()}
    assert len(rows)==len(expected)==42 and {row['AttributeID'] for row in rows}==expected
    for item in rows:
        projection=item['projected']
        hero=table('HeroGrowth')[str(projection['heroId'])]
        level=table('HeroLevel')[str(hero['LevelGroup']*1000+projection['level'])]
        star=table('HeroStar')[str(hero['StarGroup']*1000+projection['star'])]
        flat=dict(zip(level['AttributeIDs'],level['Values']))
        piece=projection['equipment'][0]
        assert piece['affixes']==[item['ID']] and piece['recipeId']==520401 and len(projection['equipment'])==1
        quality=table('BlacksmithEnhance')['52040100']
        attribute=item['AttributeID']
        assert pack[item['ID']]['AttributeId']==attribute
        amount=pack[item['ID']]['AttributeValue']
        assert amount>0 and projection['modifiers']=={str(attribute):amount}
        for name,basic,percent in [('Attack',4100,4112),('Health',4101,4113),('Armor',4107,4114)]:
            initial=flat.get(basic,0)
            base=initial*(10000+star[name])//10000
            value=(initial+quality[name]+(amount if basic==attribute else 0))
            scaled=value*(10000+star[name]+(amount if percent==attribute else 0))//10000
            assert projection['base'+name]==base and projection['equipment'+name]==scaled-base
    return dict(projected=sorted(expected),direct=[4100,4101,4107,4112,4113,4114],independentSignoff=False)
