"""Offline only. Reconcile individual mounted captions against the actual loaded visit ledger."""
import sys
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parents[1]/'followup'))
from focus import *
from collections import Counter

def verify_run(run):
    checked_restore(run)
    staged=read(run/'actual-input.json')
    assert guard(read(run/'source.json'),staged['path'])==staged['path']
    assert staged['sha256']==digest(Path(staged['path']))
    restores=[json.loads(r['args'][-1])[0] for r in lines(run/'unity.jsonl') if 'RestoreUser' in r['args']]
    assert restores==[staged['path']]
    records=lines(run/'transactions.jsonl')
    parent=staged['sha256']
    for r in records:
        assert r['parent']==parent
        parent=digest(Path(r['path']))
        assert parent==r['sha256']
    print(run.name,len(records),'checkpoints',parent)
    if not (run/'positions.jsonl').exists():
        return
    data=lines(run/'positions.jsonl')
    homes=[roundtrip(read(Path(r['path'])))[1] for r in records]
    ids=Counter()
    visible=Counter()
    errors=[]
    ranges=[]
    for frame in data:
        found=set()
        for entry in frame['rows']:
            if not entry['visible']:
                continue
            kind={'hospitalWaitPoint':'hospital','innWaitPoint':'inn'}[entry['point']]
            hero=entry['hero']
            assert entry['waiting'] and hero not in found
            found.add(hero)
            assert any(h[kind]['visits'].get(str(hero),{}).get('visitId')==entry['visit'] for h in homes)
            ids[(kind,hero)]+=1
            errors.append(entry['error'])
            ranges.append(entry['range'])
        visible[len(found)]+=1
    print('frames',len(data),'counts',visible,'ids',ids,'max error',max(errors,default=None),'max range',max(ranges,default=None))

if __name__=='__main__':
    for name in sys.argv[1:]:
        verify_run(ROOT/name)

