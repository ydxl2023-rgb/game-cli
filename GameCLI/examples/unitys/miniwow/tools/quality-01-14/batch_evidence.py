"""Export additional rounds without rewriting the original QA0–2 summaries."""
from pathlib import Path
import csv,sys,json
from collections import Counter
here=Path(__file__).resolve().parent
sys.path.insert(0,str(here.parent/'continuous-01-14'))
from report import BASE,read,digest,checked_restore,summarize,lines
from preflight_chain import roundtrip
def save(name,rows):
    with (here/('batch-'+name+'.csv')).open('w',encoding='utf-8-sig',newline='') as f:
        w=csv.DictWriter(f,fieldnames=dict.fromkeys(k for row in rows for k in row))
        w.writeheader()
        w.writerows(rows)
runs,ledger,timeline,actions=[],[],[],[]
for run in sorted((BASE/'Continuous').glob('quality-qa[34]*-*/*')):
    if not (run/'duration.json').is_file():continue
    if not (run/'actual-input.json').exists():
        # A failed bootstrap cannot provide a gameplay sample or a runtime typed-backup.
        a=read(run/'restoration.json')
        p=read(run/'protection.json')
        assert a['exactTyped'] and a['exactNamespace'] and not a['backupActive'] and not a['recordingPids']
        assert not any(a['editor'][k] for k in ('isPlaying','isPaused','isPlayingOrWillChangePlaymode'))
        for l,m,h in [('archive','mirror','sha256'),('typed','typedMirror','typedSha256'),
                      ('completeNamespace','completeNamespaceMirror','completeNamespaceSha256')]:
            assert digest(Path(p[l]))==digest(Path(p[m]))==p[h]
        assert not (run/'completed.json').exists() and (run/'failure.json').exists()
        runs.append(dict(mode=run.parent.name,run=run.name,seconds=round(read(run/'duration.json')['seconds'],3),
             restored=True,console=read(run/'final-console.json')['totalCount'],rawResult='failed-before-input',
             issues='login timeout / '+','.join(a['errors'])))
        continue
    checked_restore(run)
    actual=read(run/'actual-input.json')
    src=read(run/'source.json')
    assert actual['path']==src['path'] and actual['sha256']==src['sha256']==digest(Path(src['path']))
    sample=summarize(run)
    runs.append(sample)
    mode=run.parent.name
    print(mode,sample['seconds'],sample['rawResult'],sample['issues'],sample['restored'])
    for rec in lines(run/'transactions.jsonl'):
        p=Path(rec['path'])
        assert digest(p)==rec['sha256']
        _,h=roundtrip(read(p))
        forge=h['blacksmith']
        hospital=h['hospital']
        recruit=h['recruit']
        patients=Counter((v['phase'],v['waitReason']) for v in hospital['visits'].values())
        ledger.append(dict(mode=mode,step=p.stem,event=rec['label'],gold=h['items'].get('70001',0),
            gems=h['items'].get('70008',0),whistles=h['items'].get('81001',0),
            calls=recruit.get('regularCount',0),callReceipts=len(recruit.get('callReceipts',[])),
            wallet143=h['heroGoldById'].get('143'),ring143=forge['rings'].get('143',{}).get('id'),
            balance60003=forge['income'].get('60003',0),daily=h['daily']['tasks'],boxes=h['daily']['stages'],
            incomeProgress=h['daily']['progress'].get('80006',0),medicines=h['items'].get('77101',0),
            crafts=hospital['crafts'].get('77101',0),treatments=hospital['treatments'],noMedicine=patients[1,3],
            innMeals=h['innMeals'],innRevenue=h['innRevenue'],innMaterials=h['items'].get('77011',0),
            food=h['items'].get('77111',0),innCrafts=h['inn']['crafts'].get('77111',0),
            noFood=sum(v['phase']==1 and v['waitReason']==3 for v in h['inn']['visits'].values()),
            wallet127=h['heroGoldById'].get('127'),ring127=forge['rings'].get('127',{}).get('id'),
            changes=json.dumps(rec['balances'],sort_keys=True)))
    for index in run.glob('recordings-*/video-index.json'):
        for e in read(index)['events']:
            for seg in e['intervals'] or [{}]:
                timeline.append(dict(mode=mode,id=e['id'],label=e['label'],member=(e.get('data') or {}).get('member'),
                    clip=seg.get('clip'),startPts=seg.get('startPts'),endPts=seg.get('endPts'),gaps=len(e['gaps'])))
    if (run/'actions.jsonl').exists():
        for a in lines(run/'actions.jsonl'):
            if 'result' not in a:continue
            got=a['result']
            req=got['request']
            actions.append(dict(mode=mode,group=a.get('group'),owner=req.get('owner'),name=req.get('name'),
                click=req.get('click'),accepted=got.get('accepted'),dispatched=got.get('dispatched'),frame=got.get('frame')))
for name,rows in [('runs',runs),('ledger',ledger),('timeline',timeline),('pointers',actions)]:
    if rows:save(name,rows)
print('seconds',sum(float(row['seconds']) for row in runs))


