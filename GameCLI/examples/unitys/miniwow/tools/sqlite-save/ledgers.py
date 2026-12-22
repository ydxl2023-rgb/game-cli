"""Read-only checks against the retained Editor runs. No personal paths or database writes."""
from pathlib import Path
import sqlite3, json, sys, hashlib
from contextlib import closing

base = Path('D:/MWBuild-20261222')
def read(run):
    folder=base/run
    with closing(sqlite3.connect((folder/'miniwow.db').as_uri()+'?mode=ro',uri=True)) as db:
        db.execute('pragma query_only=on')
        assert db.execute('pragma integrity_check').fetchall()==[('ok',)]
        assert db.execute('pragma foreign_key_check').fetchall()==[]
        assert db.execute('select initialized,hasVillage from profile').fetchall()==[(2,1)]
        assert db.execute('pragma user_version').fetchone()==(2,)
        data={name:json.loads(text) for name,text in db.execute('select name,payload from section')}
        for name in ('items','healthPoints','heroGoldById'):
            data[name]={str(k):v for k,v in db.execute('select id,amount from ledger_'+name)}
        data['task']=dict(db.execute('select id,status from task'))
        data['receipts']=[x[0] for x in db.execute('select id from ledger_receipts')]
        for digest,blob in db.execute('select digest,payload from reports'):
            assert hashlib.sha256(blob).digest()==digest
        print('PASS',run,'integrity, identity, v2, reports')
    src=folder/'home.homeentity.village.json'
    return json.loads(src.read_bytes()) if src.exists() else None,data

assert __debug__
src,game=read('after-20261222-171856')
for system,item,qty in [('hospital','77101',2),('inn','77111',6)]:
    assert game[system]['automatic']
    assert (src[system]['crafts'][item],game[system]['crafts'][item])==(qty,qty+5)
    print('PASS production',item,qty,qty+5)

for hero in ('125','129','133','139'):
    a,b=[v['explore']['dispatches'][hero] for v in (src,game)]
    assert a['phase']==0 and b['phase']==(2 if hero=='129' else 1)
    assert b['dispatchId'] and a['dispatchId']!=b['dispatchId']
print('PASS 4 fresh automatic departures, hero 129 moving')

src,game=read('after-20261222-172821')
assert (src['heroGoldById']['133'],game['heroGoldById']['133'])==(499512,499399)
assert src['blacksmith']['equipped']['133']['id']==13
assert game['blacksmith']['equipped']['133']['id']==2
assert not any(row['id']==2 for row in game['blacksmith']['shelf'])
for hero in ['126','134','145','176']:
    a,b=[v['explore']['dispatches'][hero] for v in (src,game)]
    assert a['phase'] in (2,3) and a['dispatchId']==b['dispatchId']
    assert b['phase']==0 and b['stamina']==0
assert [len(v['explore']['eventReceipts']) for v in (src,game)]==[70,82]
print('PASS trade -113, equipment 13 -> 2, 4 routes returned, events 70 -> 82')

src,game=read('after-20261222-172416')
assert [v['explore']['areaLevels']['6'] for v in (src,game)]==[53,54]
assert [v['items'].get('83101',0) for v in (src,game)]==[1,0]
assert game['tower']['pending']['attemptId']=='tower:154'
_,end=read('resume-20261222-173010/play')
for v in (game,end):
    assert v['task'][63826]==2 and v['receipts'].count(63826)==1
assert [(v['tower']['currentId'],v['tower']['revision']) for v in (game,end)]==[(10176,154),(10177,155)]
assert not end['tower']['pending'] and end['tower']['victories']['10176']=='tower:154'
print('PASS area 53 -> 54, task 63826 once, tower:154 settled once')

src,game=read('after-20261222-173950')
visit=src['hospital']['visits']['129']['visitId']
for i,v in enumerate((src,game)):
    current=v['hospital']['visits']['129']
    assert current['visitId']==visit and current['phase']==[3,5][i]
    assert v['hospital']['treatmentReceipts'].count(visit)==i
    assert v['hospital']['treatments']==13+i
    assert v['heroGoldById']['129']==498119 and v['items']['77101']==20
    assert v['healthPoints']['129']==1797+i*1009
print('PASS treatment once, +1009 HP, wallet and medicine unchanged')

if len(sys.argv)>1:
    src,game=read(sys.argv[1])
    a,b=src['recruit'],game['recruit']
    assert a['pendingCall']==137 and not b['pendingCall']
    assert a['pendingCallReceipt'] in b['callReceipts']
    assert sorted(a['callReceipts'])==sorted(b['callReceipts'])
    print('PASS restored paid call 137, acknowledged with unchanged receipt set')



if len(sys.argv)>2:
    src,game=read(sys.argv[2])
    doc=json.loads((base/sys.argv[2]/'task.taskcollectionentity.chapterid.json').read_bytes())
    with closing(sqlite3.connect((base/sys.argv[2]/'miniwow.db').as_uri()+'?mode=ro',uri=True)) as db:
        order=[r[0] for r in db.execute("select id from task order by ordinal")]
        assert order==[x['id'] for x in doc['tasks']]
        assert len(order)==336 and game['task'][63826]==2 and game['receipts'].count(63826)==1
        with closing(sqlite3.connect((base/'after-20261222-174301/miniwow.db').as_uri()+'?mode=ro',uri=True)) as earlier:
            sql='select id,status,progress,baseline,carry from task order by id'
            assert list(db.execute(sql))==list(earlier.execute(sql))
    print('PASS stable order and identical final task values across all 336 rows')
