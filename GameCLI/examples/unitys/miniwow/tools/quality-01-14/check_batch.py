"""Audit sealed data only. Summaries do not establish visual approval."""
from pathlib import Path
from collections import Counter
import json,csv,sys
import batch_cases as b
r=b.r
root=Path(__file__).resolve().parent
label=sys.argv[1]
rows=[]
for run in sorted(r.ROOT.glob('quality-'+label+'-*/*')):
    if not (run/'duration.json').exists():continue
    r.checked_restore(run)
    print(run.parent.name,run.name)
    source=r.read(run/'source.json')
    assert r.read(run/'actual-input.json')['sha256']==source['sha256']==r.digest(Path(source['path']))
    calls=r.lines(run/'actions.jsonl') if (run/'actions.jsonl').exists() else []
    outputs=[x['result'] for x in calls if 'result' in x and x['result']['request'].get('click')]
    print('clicks',Counter(x['name'] for x in outputs if x.get('accepted') and x.get('dispatched')))
    if (run/'positions.jsonl').exists():
        for f in r.lines(run/'positions.jsonl'):
            for point in ('hospitalWaitPoint','innWaitPoint'):
                group=[x for x in f['rows'] if x['point']==point and x['waiting']]
                if not group:continue
                visible=[x for x in group if x['visible']]
                rows.append([run.parent.name,point,f['frame'],len(group),len(visible),
                    max((x['error'] for x in visible),default=None)])
    previous=None
    for rec in r.lines(run/'transactions.jsonl'):
        p=Path(rec['path'])
        assert r.digest(p)==rec['sha256']
        _,state=r.roundtrip(r.read(p))
        c=Counter((x['phase'],x['waitReason']) for x in state['hospital']['visits'].values())
        print(rec['label'],rec['balances'],dict(c))
        if rec['label'].endswith('-inspected'):
            assert all(state[k]==previous[k] for k in ('recruit','items','receipts','heroGoldById'))
        previous=state
with (root/('projection-'+label+'.csv')).open('w',encoding='utf-8-sig',newline='') as f:
    w=csv.writer(f)
    w.writerow(('run','point','frame','waiting','active','maxErrorPx'))
    w.writerows(rows)
for key in sorted({x[0] for x in rows}):
    group=[x for x in rows if x[0]==key]
    print(key,sum(x[3] for x in group),sum(x[4] for x in group),max((x[5] for x in group if x[5]!=None),default=None))
