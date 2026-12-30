'''Reconcile immutable ledger pairs, rejecting extra receipts and unearned claims.'''
from pathlib import Path
import json,hashlib,sys
from orders.proof import read, table, get, rules
root=Path('client/Library/GameCLI/Joint5357').resolve()
chapters=table('TaskChapter')
ids=chapters['114']['TaskIDs']
def verify(pair):
    t,v=pair
    assert t['chapterId']==114 and chapters['114']['NextChapterID']==0
    tasks={x['id']:x for x in t['tasks']}
    assert len(tasks)==len(t['tasks']) and len(set(v['receipts']))==len(v['receipts'])
    for k in ids:
        row=tasks[k]
        target=table('Task')[str(k)]['FinishValue']
        assert 0<=row['progress']<=target
        assert row['status']==int(row['progress']==target)+int(k in v['receipts'])
        if k in v['receipts']: assert row['progress']==target
    for k in ids[1:4]:
        assert v['manor']['activeCounts'].get(str(k),0)==tasks[k]['progress']
    for name in rules: get(pair,name)
    return [tasks[k] for k in ids]

def compare(mode,src,dst):
    t,a=read(src)
    u,b=read(dst)
    rows=verify((u,b))
    old={x['id']:x for x in t['tasks']}
    new={x['id']:x for x in u['tasks']}
    added=set(b['receipts'])-set(a['receipts'])
    assert set(a['receipts'])<=set(b['receipts'])
    gold=b['items']['70001']-a['items']['70001']
    if mode in ('issue','legacy'):
        assert t['chapterId']==113 and not set(old).intersection(ids)
        assert set(new)-set(old)==set(ids) and not set(old)-set(new)
        assert all(x['progress']==x['status']==0 for x in rows)
        assert added==({chapters['113']['TaskIDs'][-1]} if mode=='issue' else set())
    elif mode=='resume':
        assert not added and verify((t,a))==rows
        assert a['taskCalls']==b['taskCalls'] and a['arena']['activeCounts']==b['arena']['activeCounts']
        assert a['manor']['activeCounts']==b['manor']['activeCounts']
    elif mode=='claim':
        assert len(added)==1 and added<=set(ids)
    else: raise ValueError(mode)
    for k in added:
        assert old[k]['status']==1 and new[k]['status']==2
    rewards=[x for k in added for x in table('Task')[str(k)]['Rewards']]
    assert all(x['Id']==70001 for x in rewards) and gold==sum(x['Num'] for x in rewards)
    return dict(mode=mode,added=sorted(added),gold=gold,tasks=rows,files={str(f.relative_to(root)):hashlib.sha256(f.read_bytes()).hexdigest() for f in (src,dst)})

if __name__=='__main__':
    mode,src,dst=sys.argv[1:]
    print(json.dumps(compare(mode,root/src,root/dst),indent=2))

