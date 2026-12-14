"""Read supplied typed checkpoints. Never grants rewards or modifies a save."""
import argparse
import json
from collections import Counter, defaultdict
from datetime import datetime, timedelta
from pathlib import Path
from hashlib import sha256

ROOT = Path(__file__).resolve().parents[3]


def raw(name):
    return json.loads((ROOT / f'research/config-study/tables/tb{name}.json').read_bytes())


def village(path):
    obj = json.loads(path.read_bytes())
    if 'home.homeentity.village' in obj:
        return json.loads(obj['home.homeentity.village'])
    if 'village' in obj:
        obj = obj['village']
    if isinstance(obj, str):
        obj = json.loads(obj)
    return obj


def items(rows):
    total = Counter()
    for row in rows or []:
        assert row['amount'] > 0, 'zero or negative reward'
        total[row['itemId']] += row['amount']
    return total


def accounts(v):
    tax = v['tax']
    histories = defaultdict(Counter)
    totals = Counter()
    for key, row in tax['entries'].items():
        assert key == row['receiptId']
        assert row['gross'] == row['net'] + row['tax']
        totals.update({k:row[k] for k in ('net','tax','gross')})
        materials = items(row.get('materials'))
        stamp = row.get('submittedUtcTicks',0)
        if row['submitted']:
            day = (datetime.min + timedelta(microseconds=stamp//10,hours=8)).date().isoformat() if stamp else 'undated'
            histories[day].update({'tax':row['tax'],'materials':sum(materials.values())})
            totals['deliveredTax'] += row['tax']
            totals['deliveredMaterials'] += sum(materials.values())
        else:
            assert stamp == 0, key
            totals['pendingTax'] += row['tax']
            totals['pendingMaterials'] += sum(materials.values())
    totals['claimed'] = sum(tax['collectionReceipts'].values())
    assert totals['deliveredTax'] == totals['claimed'] + tax['balance'], 'delivered tax conservation'
    assert len(tax['collectionReceipts']) == tax['collections'], 'duplicate claim'
    return dict(totals=totals,days=histories,balance=tax['balance'])


def battle(v, report):
    attempt = report['attemptId']
    assert v['fightReceipts'].count(attempt) == 1, attempt
    source = next(r for r in raw('battle') if r['ID']==report['stageId'])
    materials = {i['Id'] for i in raw('item') if i['ItemType']['name']=='Material'}
    pool = {i['Id'] for i in source['RewardPreview'] if i['Id'] in materials and i['Num']>0}
    monsters = {m['ID']:m for m in raw('monster')}
    rows = {r['heroId']:r for r in v['tax']['entries'].values() if r['attemptId']==attempt}
    drops = report.get('materialDrops')
    lanes = sorted(report['formation'],key=lambda x:x['number'])
    assert len(lanes)==3 and (sum(bool(l['won']) for l in lanes)>=2)==report['won']
    members = [[p['ownedHeroId'] for p in sorted(l['members'],key=lambda x:x['slot'])] for l in lanes]
    roster = sum(members,[])
    assert len(roster)==len(set(roster)) and all(members)
    expected = defaultdict(Counter)
    if drops:
        assert len(drops['bonusItems'])==source['BattleDrop']['Num']
        assert set(drops['bonusItems'])<=pool
        if report['won']:
            for n,k in enumerate(drops['bonusItems']):
                expected[roster[n%len(roster)]][k]+=1
    summary = []
    recipients = set()
    for lane, heroes in zip(lanes,members):
        dead = {t['instanceId'] for wave in lane['encounters'] for turn in wave['rounds']
                for action in turn['actions'] for effect in action['effects'] for t in effect['targets'] if t['health']==0}
        seen={}
        for wave in lane['encounters']:
            for enemy in wave['enemies']:
                model=monsters[enemy['modelId']]
                assert model['Gold']==enemy['gold']
                assert (model['MonsterQuality']['name']=='Elite')==enemy['isElite']
                seen.setdefault(enemy['instanceId'],enemy)
        elite=[i for i,m in seen.items() if m['isElite']]
        killed=[i for i in elite if i in dead]
        if drops:
            draws = drops['eliteItems'][str(lane['number'])]
            assert len(draws)>=len(elite) and set(draws)<=pool
            if lane['won']:
                for n,i in enumerate(killed):
                    expected[heroes[n%len(heroes)]][draws[elite.index(i)]]+=1
        gold=sum(m['gold'] for i,m in seen.items() if i in dead) if lane['won'] else 0
        taxes=0
        for n,hero in enumerate(heroes):
            if not lane['won'] and not expected[hero]:
                continue
            recipients.add(hero)
            row=rows[hero]
            assert (row['eventId'],row['lane'])==(report['eventId'],lane['id'])
            share=gold//len(heroes)+int(n<gold%len(heroes))
            tax=share*report['taxRate']//100
            taxes+=tax
            assert (row['gross'],row['net'],row['tax'])==(share,share-tax,tax), (attempt,hero)
            assert items(row.get('materials'))==expected[hero], (attempt,hero,expected[hero])
        bag=sum((expected[h] for h in heroes),Counter())
        if drops:
            result=next(r for r in report['settlement']['teamResults'] if r['laneNumber']==lane['number'])
            assert (result['grossGold'],result['netGold'],result['taxGold'])==(gold,gold-taxes,taxes)
            assert items(result['dropItems'])==bag
        summary.append(dict(lane=lane['number'],victory=lane['won'],eliteKills=len(killed),
                            gross=gold,tax=taxes,materials=bag))
    assert set(rows)==recipients
    return dict(id=attempt,stage=report['stageId'],legacy=drops is None,lanes=summary,
                frozenSha256=sha256(json.dumps(drops,sort_keys=True).encode()).hexdigest())


def audit(paths):
    previous=None
    frozen={}
    results=[]
    for path in paths:
        v=village(path)
        result=accounts(v)
        result['sourceSha256']=sha256(path.read_bytes()).hexdigest()
        if previous:
            for key,row in previous['tax']['entries'].items():
                current=v['tax']['entries'][key]
                for field in ('receiptId','attemptId','eventId','heroId','gross','net','tax','lane','slot'):
                    assert current[field]==row[field], (key,field)
                assert items(current.get('materials'))==items(row.get('materials'))
                if row['submitted']:
                    assert current['submitted'] and current.get('submittedUtcTicks',0)==row.get('submittedUtcTicks',0)
            for key,value in previous['tax']['collectionReceipts'].items():
                assert v['tax']['collectionReceipts'][key]==value
        for event in v['explore']['randomEvents'].values():
            paid=event.get('assembly')
            if not paid:
                continue
            attempt=paid['attemptId']
            assert attempt in event['assemblies']
            assert frozen.setdefault(attempt,paid.get('materialDrops'))==paid.get('materialDrops')
        f=v.get('lastFight')
        if f and f['mode']==1:
            assert frozen.setdefault(f['attemptId'],f.get('materialDrops'))==f.get('materialDrops')
            result['battle']=battle(v,f)
        results.append(result)
        previous=v
    return results


if __name__=='__main__':
    parser=argparse.ArgumentParser()
    parser.add_argument('checkpoints',type=Path,nargs='+',help='Chronological snapshots of the same chain only')
    args=parser.parse_args()
    print(json.dumps(audit(args.checkpoints),indent=2))

