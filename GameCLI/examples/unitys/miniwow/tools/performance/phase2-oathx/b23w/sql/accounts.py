"""Independent database accounting of the captured prefix, never opening a personal database."""
from pathlib import Path
import sys
import json
import csv
import hashlib
import re
import reconcile

base = Path(__file__).resolve().parent
sys.path.insert(0, str(base.parents[3]/'save-db'))
from save_db import reader, tables, digest

def check_refs(data, reports):
    n = 0
    if isinstance(data, dict):
        for key, value in data.items():
            if key == 'reportId' and value:
                assert value in reports
                n += 1
            else:
                n += check_refs(value, reports)
    if isinstance(data, list):
        for entry in data:
            n += check_refs(entry, reports)
    return n

def read(file):
    with reader(file) as db:
        assert db.execute('SELECT initialized FROM profile').fetchone()[0]==2
        allrows = {}
        for name in sorted(tables(db)):
            assert re.fullmatch(r'\w+', name)
            values = db.execute('SELECT * FROM "' + name + '" ORDER BY rowid').fetchall()
            allrows[name] = hashlib.sha256(repr(values).encode('utf-8')).hexdigest()
        def ledger(name):
            return {str(key):value for key,value in db.execute('SELECT id,amount FROM ledger_'+name)}
        reports = {row[0] for row in db.execute('SELECT id FROM reports')}
        latest = db.execute('SELECT reportId FROM village').fetchone()[0]
        assert not latest or latest in reports
        sections = {key:json.loads(row) for key,row in db.execute('SELECT name,payload FROM section')}
        tasks = dict(db.execute('SELECT id,status FROM task'))
        paid = {row[0] for row in db.execute('SELECT id FROM ledger_receipts')}
        progress = {str(key):value for key,value in db.execute('SELECT id,progress FROM task')}
        missing = sorted(key for key in paid if tasks.get(key)!=2)
        references = check_refs(sections, reports) + int(bool(latest))
        state = dict(buildings=ledger('buildings'),heroGoldById=ledger('heroGoldById'),items=ledger('items'),
                     healthPoints=ledger('healthPoints'),status={str(k):v for k,v in tasks.items()},
                     progress=progress,receipts=paid, **sections)
        return allrows,state,dict(receipts=len(paid),unreconciled=missing,reports=len(reports),
                                  reportReferences=references,taskCount=len(tasks))

def check(tag):
    assert tag.isalnum() and tag.startswith('sql')
    folder=Path('C:/MWB23w')/tag
    assert folder.resolve()==folder and (folder/'verified.json').exists()
    provenance=json.loads((folder/'provenance.json').read_bytes())
    assert Path(provenance['MINIWOW_SAVE_DIR'])==folder
    for name,key in provenance['files'].items():
        assert Path(name).name==name and digest(folder/name)==key
    before=json.loads((folder/'home.homeentity.village.json').read_bytes())
    notes=(folder/'notes.tsv').read_text(encoding='utf-8-sig')
    assert 'SQL COMPLETE' in notes and 'FAIL' not in notes
    fault=tag.startswith('sqlfault')
    if fault:
        db=folder/'failure.db'
        with (folder/'recovery.tsv').open() as log:
            events=list(csv.reader(log,delimiter='\t'))
        assert [r[0] for r in events]==['seed','pass','rollback','pass','lostReply','pass','pass','matched']
        assert events[1][2]==events[3][2]!=events[5][2] and events[2][1]==events[4][1]
        assert int(events[2][2]) & 255 ==19 and events[6][2]==events[7][1]
    else:
        db=folder/'round1.db'
    hashes,after,info = read(db)
    if not fault:
        for i in range(2,11):
            assert read(folder/f'round{i}.db')[0]==hashes
    else:
        info['recovery']=events
    info.update(input=provenance['source_sha256'],tables=hashes,extraReceipts=sorted(after['receipts']-set(before['receipts'])),
                lostReceipts=sorted(set(before['receipts'])-after['receipts']))
    info['inventoryChangedKeys']=sum(before['items'].get(k)!=after['items'].get(k)
                                      for k in set(before['items'])|set(after['items']))
    assert not info['lostReceipts'] and not info['unreconciled']
    assert json.loads((folder/'verified.json').read_bytes())['isolated']
    if fault:
        assert json.loads((folder/'failure.json').read_bytes())['isolated']
    for side in ['before','after']:
        assert json.loads((base.parent/'raw'/(tag+side+'.json')).read_bytes())['match']
    if tag.startswith(('sqlclaim','sqlfault','sqltask')):
        info['requests']=[x for x in notes.splitlines() if x.startswith(('receipt ','before ','after ','upgrade '))]
    if tag.startswith(('sqltrade','sqlinn')):
        info['heroWallet133']=[s['heroGoldById'].get('133') for s in (before,after)]
        info['sold']=[sum(s['blacksmith']['sold'].values()) for s in (before,after)]
        info['enhanced']=[x for x in notes.splitlines() if x.startswith('enhance ') and x.split()[-2]!=x.split()[-1]]
        info['buildings']={k:[s['buildings'].get(k) for s in (before,after)] for k in ('60017','60018')}
    if tag.startswith('sqlheal'):
        visits=[s['hospital']['visits']['129'] for s in (before,after)]
        info['treatment']=[{k:row.get(k) for k in ('phase','paidGold','recoveredHealth')} for row in visits]
        info['sameVisit']=visits[0].get('visitId')==visits[1].get('visitId')
    if tag.startswith('sqldispatch'):
        moves=[s['explore']['dispatches']['176'] for s in (before,after)]
        info['dispatch']=[{k:row.get(k) for k in ('phase','sequence','stamina')} for row in moves]
        info['sameDispatch']=moves[0]['dispatchId']==moves[1]['dispatchId']
    info.update(reconcile.changes(folder,before,after,notes))
    print(tag,{k:v for k,v in info.items() if k not in ('input','tables','recovery','observed')})
    return info

if __name__=='__main__':
    assert sys.flags.optimize==0
    data={name:check(name) for name in sys.argv[1:]}
    with (base/f'accounts-{sys.argv[1]}-{len(data)}.json').open('x') as file:
        json.dump(data,file,indent=2)
