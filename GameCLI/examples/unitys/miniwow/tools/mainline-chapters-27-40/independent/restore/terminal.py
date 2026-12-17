"""Verify the independent lists against the final save, restart, and every sealed run's restoration report."""
import csv
import json
from ledger import BASE, HERE, chapters, checksum, exported, order, read, snapshot

assert __debug__
ids=[]
for name in ('history','R1-claims','R2-claims','R3-claims'):
    with (HERE/(name+'.csv')).open(encoding='utf-8') as f:
        rows=list(csv.DictReader(f))
    print(name,len(rows))
    ids.extend(int(r['task']) for r in rows)
assert ids==order and len(set(ids))==145

run=BASE/'MW056-R3B/20261217-120105-602e7a8b'
records=[json.loads(x) for x in (run/'transactions.jsonl').read_bytes().splitlines()]
assert [r['label'] for r in records[-4:]]==['claimed-63825','before-restart','restarted','40-restored']
after_fight,before=snapshot(records[54])
assert records[54]['label']=='settled-106008' and after_fight[63825]['progress']==2
assert before['items']['83101']==1 and before['fightReceipts'].count(before['lastFight']['attemptId'])==1
first_t,first=snapshot(records[-4])
for record in records[-4:]:
    t,v=snapshot(record)
    assert record['chapter']==40 and t==first_t and not set(t).intersection(chapters[41])
    assert all(t[i]['status']==2 and v['receipts'].count(i)==1 for i in order)
    for k in ('receipts','fightReceipts','items','passedStages','totems','buildingUpgradeReceipts','settlementUpgradeReceipts'):
        assert v[k]==first[k],k
    assert v['items'].get('83101',0)==0 and exported('ExploreLevel')[str(v['explore']['areaLevels']['6'])]['Level']==3
    assert v['tower']['victories']==first['tower']['victories'] and len(v['tower']['victories'])==73
    assert v['tower']['clearedId']==10175 and v['tower']['currentId']==10176 and not v['tower']['pending']
    assert v['manor']['activeCounts']['63811']==v['manor']['activeCounts']['63821']==5
    print(record['label'],record['sha256'],len(v['receipts']))
for n in (198,199):
    ui=read(next(run.glob(str(n)+'-*.json')))
    assert ui['input'] and ui['chapter']==40 and ui['tracked'] is None
    assert [x['id'] for x in ui['tasks'] if x['status']=='Claimed' and x['id'] in chapters[40]]==chapters[40]
    assert not set(chapters[41]).intersection(x['id'] for x in ui['tasks'])
    assert not any(x.get('name')=='TaskChapterPlate' for x in ui['buttons'])
assert not read(next(run.glob('200-*.json')))['chapter']
toggles=[]
with (run/'unity.jsonl').open(encoding='utf-8') as stream:
    for line in stream:
        row=json.loads(line)
        args=row['args']
        if args[0]=='run' and args[1] in ('play','stop'):
            assert json.loads(row['stdout'])['ok']
            toggles.append(args[1])
assert toggles==['play','stop','play','stop']
print('restart',toggles)

runs=sorted(BASE.glob('MW056-*/*/restoration.json'))
for path in runs:
    run=path.parent
    status=read(path)
    assert status['exactTyped'] and status['exactNamespace'] and not status['errors']
    assert not status['backupActive'] and not status['recordingPids']
    assert not any(status['editor'][k] for k in ('isPlaying','isPaused','isPlayingOrWillChangePlaymode'))
    assert read(run/'protection.json')['completeNamespaceCanonicalSha256']==status['namespaceHash']
    assert read(run/'final-console.json')['totalCount']==0
    print(run.parent.name, run.name, checksum(path))
print('verified restorations',len(runs))
