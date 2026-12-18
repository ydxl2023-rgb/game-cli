import runpy; globals().update(runpy.run_path(str(__file__).replace('ledger.py','play.py')))
from report import checkpoints
from collections import Counter
out=Path(__file__).resolve().parent
runs=[]
before=r.roundtrip(r.read(p))[1]
for folder in sorted(r.ROOT.glob('Closure[0-9][0-9]')):
    run,=folder.iterdir()
    restore=r.read(run/'restoration.json')
    row=dict(run=run.relative_to(Path.cwd()).as_posix(),duration=r.read(run/'duration.json'),restore=restore)
    runs.append(row)
    src=r.read(run/'source.json')
    assert Path(src['path'])==p and src['sha256']==h
    if not (run/'transactions.jsonl').exists():
        assert not (run/'typed-backup.json').exists() and not (run/'actions.jsonl').exists()
        assert restore['exactNamespace'] and restore['exactTyped'] and not restore['errors']
        row['startupFailure']=r.read(run/'failure.json').splitlines()[-1]
        continue
    checked_restore(run)
    issues=set()
    records=checkpoints(run,src,False,issues)
    assert not issues,issues
    row['events']=[]
    for rec in records:
        p,h=Path(rec['path']),rec['sha256']
        t,s=r.roundtrip(r.read(p))
        assert len(set(s['fightReceipts']))==len(s['fightReceipts'])
        assert Counter(s['fightReceipts'])>=Counter(before['fightReceipts'])
        assert Counter(s['receipts'])>=Counter(before['receipts'])
        event=dict(step=p.stem,label=rec['label'],received=rec['newReceipts'],items=rec['balances'],pending=rec['pending'],claw=s['items'].get('76005',0),claimed=len(rec['claimed']))
        if len(s['fightReceipts'])>len(before['fightReceipts']):
            event['battle']={k:s['lastFight'].get(k) for k in ('attemptId','eventId','stageId','won')}
        row['events'].append(event)
        before=s
    row.update(last=str(p),sha256=h)
    if (run/'failure.json').exists():
        row['stop']=r.read(run/'failure.json').splitlines()[-1]
    print(folder.name,row['events'][-1],row.get('stop'))
(out/'runs.json').write_text(json.dumps(runs,ensure_ascii=False,indent=2),encoding='utf8')
