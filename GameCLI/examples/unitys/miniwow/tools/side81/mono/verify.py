"""Read the closed four-process sandbox and cross-check the live projections."""
import json
import sqlite3
import sys
from collections import Counter
from hashlib import sha256
from pathlib import Path

if not __debug__:
    raise RuntimeError('Assertions required')
base = Path(__file__).resolve().parents[3] / 'client/Library/GameCLI/Side81/mono'
root = (base / sys.argv[1]).resolve()
assert root.parent == base
def read(name):
    return json.loads((root / (name+'.json')).read_bytes())

dbpath = root / 'checkpoint/miniwow.db'
db = sqlite3.connect(dbpath.as_uri()+'?mode=ro', uri=True)
db.execute('pragma query_only=ON')
assert db.execute('pragma integrity_check').fetchone() == ('ok',)
assert db.execute('select initialized,chapter from profile').fetchall() == [(2,40)]
def section(name):
    return json.loads(db.execute('select payload from section where name=?', (name,)).fetchone()[0])

first, active, enhanced, drawn, poor, paid, claim, final = map(read, [
    'issue-before','issue-dispatch','business-enhanced','business-drawn',
    'business-poor','business-after','claim-after','reopen-after'])
initial = first['rows']
assert len(initial) == 330 and final['rows'][:len(initial)] == initial
assert sorted(tuple(row[k] for k in ('ID','progress','status')) for row in final['rows']) == db.execute(
    'select id,progress,status from task order by id').fetchall()
assert [(n['id'],n['completed']) for n in active['notices']] == [(150002,False),(150005,False),(150006,False)]
assert [(n['id'],n['completed']) for n in paid['notices']] == [(150005,True),(150002,True),(150006,True)]
assert all(not read(n)['notices'] for n in ['business-dispatch','claim-dispatch','reopen-dispatch'])
assert [s['tracked'] for s in [first,active,enhanced,drawn,poor,paid,claim,final]] == [None,150006,150005,150005,150005,150006,None,None]
assert final['rows']==claim['rows'] and final['items']==claim['items']
assert set(final['receipts'])-set(first['receipts']) == {150002,150005,150006}
assert set(final['receipts'])=={r[0] for r in db.execute('select id from ledger_receipts')}
assert final['items']=={str(k):v for k,v in db.execute('select id,amount from ledger_items')}
assert section('blacksmith')['equipped']['125']==enhanced['blacksmith']['equipped']['125']
batch=drawn['relicDraw']['pending']
assert batch == read('claim-before')['relicDraw']['pending'] and batch['cost']==10 and len(batch['results'])==10
assert section('relicDraw')['pending'] is None and section('relicDraw')['totalDraws']==10
items = Counter()
for reward in batch['results']:
    if reward['relicId']:
        assert str(reward['relicId']) in drawn['relicDraw']['owned']
    else:
        items[str(reward['itemId'])] += reward['amount']
for key, amount in items.items():
    assert drawn['items'][key]-enhanced['items'].get(key,0)==amount
trades=section('materialTrades')[-12:]
assert all((t['shopType'],t['offerId'],t['packs'],t['cost'])==(6,6016,100,90000) for t in trades)
assert poor['items']['77006']-drawn['items'].get('77006',0)==1200
assert poor['items']['70001']==drawn['items']['70001']-sum(t['cost'] for t in trades)==35766
assert section('shop')['receipts'][-1]==paid['shop']['receipts'][-1]
assert [(t['offerId'],t['packs'],t['cost'],t['amount']) for t in paid['shop']['receipts'][-1:]]==[(425,1,40000,100)]
assert final['items']['70008']==24130
db.close()
print('PASS SQL integrity and ledger agreement, 330 original rows preserved, notices, draw results, 12 auction purchases, 1 gold purchase and 3 claims')
print('SHA256',sha256(dbpath.read_bytes()).hexdigest())
