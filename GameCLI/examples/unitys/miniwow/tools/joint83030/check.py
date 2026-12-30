"""Index observed transactions and verify route, releases and the four initial transitions."""
import csv,json,hashlib
from pathlib import Path
here=Path(__file__).resolve().parent
root=Path('client/Library/GameCLI/Joint83030')
def read(p):
    return json.loads(p.read_bytes())
def get(prefix,file):
    p,=root.glob(f'{prefix}-*/{file}.json')
    return read(p)
def phase(prefix,i):
    return get(prefix,'phase-'+str(i))
def state(prefix,i):
    ledger=get(prefix,'ledger-'+str(i))
    return json.loads(ledger['home.homeentity.village']),json.loads(ledger['task.taskcollectionentity.chapterid'])
def status(t):
    return {row['id']:row['status'] for row in t['tasks']}
assert __debug__
for i in (3,4):
    assert not any(get(174722,f'Opening{i}').values())
    s=get(174722,f'Session{i}')
    assert s['loginInstances']==1 and not s['input'] and not s['homeOpen']
    t=get(174722,f'Town{i}')
    assert not any(t[k] for k in ('actors','shapes','visitors','sceneLoaded','contexts'))
for m in ['VerifyPointerCapture','VerifyCancellation']:
    assert get(174722,m)=='True'
for run,i in [(174722,2),(174722,6),(175117,1)]:
    s=phase(run,i)
    assert s['phase']=='CarryWater' and s['water']==10 and s['wellCollected']
for run,i,name,water in [(175210,2,'Thanks',0),(175210,4,'Claim',0),(175210,6,'FetchSecondWater',0),
                       (175248,1,'CarryHotelWater',10),(175248,4,'HotelThanks',5),
                       (175248,6,'CarryHospitalWater',5),(175248,9,'SecondClaim',0),
                       (175248,11,'ClearDebris',0),(175359,1,'RescuePerson',0)]:
    s=phase(run,i)
    assert (s['phase'],s['water'])==(name,water)
    assert s['restoredModel'] and s['merchantVisible'] and not s['damagedModel']
assert phase(175248,4)['hotelOwnerVisible'] and phase(175248,4)['hotelRescued']
assert phase(175359,0)['clearingSmoke'] and phase(175359,1)['hospitalCleared']
for run,i,expected in [(175210,4,[1,0]),(175210,6,[2,0]),(175248,9,[2,1]),(175248,11,[2,2])]:
    v,t=state(run,i)
    assert [status(t)[k] for k in (60001,60002)]==expected
    assert v['items']=={'70001':19000,'70049':1} and v['heroId']==0
rows=[]
for path in sorted(root.glob('1*-*/ledger-*.json'),key=lambda p:p.stat().st_mtime_ns):
    ledger=read(path)
    if not ledger.get('home.homeentity.village'):continue
    v=json.loads(ledger['home.homeentity.village'])
    t=json.loads(ledger['task.taskcollectionentity.chapterid'])
    s=path.with_name(path.name.replace('ledger-','phase-'))
    obs=read(s) if s.exists() else {}
    rows.append([path.parent.name,path.stem[7:],obs.get('phase'),obs.get('water'),obs.get('fire'),obs.get('task'),
        *(status(t).get(k) for k in [60001,60002,60003,60004,60101]),v['heroId'],v['recruitmentAcknowledged'],
        v['items'].get('70001'),v['buildings'].get('60018'),v['buildingUpgradeReceipts'],v['receipts'],hashlib.sha256(path.read_bytes()).hexdigest()])
with (here/'ledger.csv').open('w',newline='',encoding='utf8') as f:
    writer=csv.writer(f)
    writer.writerow('run step phase water fire tracked 60001 60002 60003 60004 60101 hero acknowledged gold hospital upgrades receipts sha256'.split())
    writer.writerows(rows)
print(len(rows),'ledger snapshots')
for run,name in [(180348,'TaskClick'),(180748,'BackClick')]:
    for idx,height in enumerate([1920,2160,2340,2400]):
        for off in [1,2]:
            if run==180748 and idx==3 and off==2:off=0
            j=3*idx+off
            geom=get(run,'geometrypage-'+str(j))
            assert geom['renderSize']==[1080,height]
            if off:
                inset=get(run,'inset-'+str(j))
                assert inset['count'] and (run==180348 or inset['chapters'])
                assert inset['height']==height-(168 if off==1 else 0)
            buttons=get(run,'Boundspage-'+str(j))
            b,=[b for b in buttons if b['name']==name]
            assert b['x0']>=0 and b['x1']<=1080 and b['y0']>=(72 if off==1 else 0) and b['y1']<=height-96
            assert abs(b['y0']-(261 if run==180348 else 57)-(72 if off==1 else 0))<.1
assert get(180536,'ui-1')['active'] and not get(180536,'ui-1')['interactive']
assert not get(180536,'ui-2')['active']
assert phase(180536,6)['phase']=='RescuePerson' and phase(180536,7)['third']=='Claimed'
for i in (7,8):
    u=get(180536,'ui-'+str(i))
    assert u['hero'] and u['hp'] and u['bar'] and u['progress']==0.2
    assert u['width']==48 and u['mount']==u['offset']==-.08
for i,k in [(1,0),(2,1),(3,1),(4,2),(5,2)]:
    v,t=state(180620,i)
    assert status(t)[60003]==2 and status(t)[60004]==k
    assert v['heroId']==(125 if k else 0) and 125 not in v['recruit']['heroes']
    assert not v['recruitmentAcknowledged']
    u=get(180620,'ui-'+str(i))
    assert u['hero']==u['hp']==(not k)
assert state(180620,5)==state(180717,1)
assert get(180620,'ui-5')['dialogue']==get(180717,'ui-1')['dialogue']
s=phase(180717,3)
assert s['fire']==0 and not s['wellCollected'] and not s['wellAvailable'] and s['hospitalInitial']
v,t=state(180717,3)
assert v['recruitmentAcknowledged'] and v['heroId']==125 and not v['buildings'].get('60018')
assert v['items']['70001']==19000 and status(t)[60101]==0
for i in ('before',0,1):
    v,t=state(180854,i)
    assert v['buildings']['60018']==1 and v['buildingUpgradeReceipts']==[60018001]
    assert v['items']['70001']==18720 and status(t)[60101]==1
print('PASS 16 viewport samples, pending, rescue, ownership, dialogue restart, repair')
for run,i in [(180916,0),(180916,1),(180959,0),(180959,2)]:
    v,t=state(run,i)
    assert v['heroId']==125 and 125 not in v['recruit']['heroes']
    assert v['items']['70001']==18740 and v['buildings']['60018']==1
    assert v['buildingUpgradeReceipts']==[60018001] and v['receipts']==[60101]
    assert status(t)[60101]==2 and phase(run,i)['task']==60102
print('PASS single upgrade and claim following full editor restart')
for run,indices in [(181047,range(4)),(181301,range(6))]:
    for i in indices:
        v,t=state(run,i)
        assert v['items']['70001']==279 and not v['buildings'].get('60018')
        assert v['buildingUpgradeReceipts']==[] and status(t)[60101]==0
        assert state(run,i)==state(run,0)
assert any(x['text']=='金币不足，无法修复医院' for x in get(181047,'ui-3')['dialogue'])
print('PASS shortage immutable before and after notice fix')
for i,amount,code in [(1,19000,0),(2,19000,0),(3,18720,1),(5,18720,1),(6,18740,2),(7,18740,2)]:
    v,t=state(181416,i)
    assert v['items']['70001']==amount and status(t)[60101]==code
    assert v['buildingUpgradeReceipts']==([60018001] if code else [])
    assert v['receipts']==([60101] if code==2 else [])
    assert v['buildings'].get('60018',0)==int(bool(code))
print('PASS positive bubble, repair receipt, task claim after final notice fix')
p,=root.glob('1*-*/transition.json')
run=p.parent.name.split('-')[0]
trace=read(p)
assert state(182010,1)==state(180620,3)
assert state(182010,3)==state(180620,5)==state(run,0)
assert status(state(run,0)[1])[60004]==2
first=next(x for x in trace if x['overlay'])
ready=next(x for x in trace if x['ack'])
quiet=next(x for x in trace if not x['fires'])
end=next(x for x in trace if x['ack'] and not x['overlay'])
assert first['fires'] and not first['ack'] and ready['alpha']==quiet['alpha']==1
assert quiet['people']>first['people']
assert not any(x['input'] for x in trace if x['overlay'])
assert end['input'] and not end['fires']
assert all(not x['fires'] and x['ack'] for x in trace if x['frame']>=quiet['frame'])
assert 0.7 < ready['time']-first['time'] < 1.3
assert 2.6 < end['time']-first['time'] < 3.3
origin=read(p.parent/'manifest.json')['capture']['inputStartUnix']
for x in [first,ready,quiet,end]:
    print(x['frame'],round((x['stamp']-621355968000000000)/1e7-origin,3),x['fires'],x['people'],x['alpha'],x['input'])
for i in range(1,5):
    assert state(182202,i)==state(180717,3)
for i in range(3):
    s=phase(182307,i)
    assert not s['fire'] and not s['wellAvailable'] and not s['wellCollected']
    assert s['task']==60101 and get(182307,'Session'+str(i))['input']
    assert state(182307,i)==state(182202,4)
    assert not any(b['name']=='ContinueClick' for b in get(182307,'state-'+str(i))['controls'])
print('PASS R2 pre- and post-transition process restarts without duplicate receipt or narration')
