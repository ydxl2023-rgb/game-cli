"""Audit closed fifth-round presentation runs without touching live preferences or Unity."""
from pathlib import Path
import csv
import json

from ledger import BASE, HERE, checksum, exported, read, snapshot, tasks

assert __debug__
cases = {63506:("R1Sample",2),63806:("R1Continue",82),63825:("R3B",61)}
rows=[]
for i,(origin,number) in cases.items():
    run,=(BASE/f'MW056-SideR5-{i}').iterdir()
    status=read(run/'restoration.json')
    assert status['exactNamespace'] and status['exactTyped'] and not status['errors']
    assert not status['recordingPids'] and not status['backupActive']
    assert not any(status['editor'][k] for k in ('isPaused','isPlaying','isPlayingOrWillChangePlaymode'))
    assert read(run/'protection.json')['completeNamespaceCanonicalSha256']==status['namespaceHash']
    assert read(run/'final-console.json')['totalCount']==0
    source=read(run/'source.json')
    path=Path(source['path'])
    assert path.parents[2].name==f'MW056-{origin}' and path.stem==f'{number:05}'
    prev=checksum(path)
    assert source['sha256']==prev
    tx=[json.loads(line) for line in (run/'transactions.jsonl').read_bytes().splitlines()]
    assert tx[0]['label']=='loaded' and tx[-1]['label']==f'displayed-{i}'
    states=[]
    initial=read(path)
    baseline=json.loads(initial['home.homeentity.village'])
    for record in tx:
        assert record['parent']==prev and Path(record['path']).parent==run/'checkpoints'
        prev=record['sha256']
        t,v=snapshot(record)
        assert v['receipts']==baseline['receipts']
        assert v['fightReceipts']==baseline['fightReceipts'] and v['tower']['victories']==baseline['tower']['victories']
        states.append((t,v))
    actions=[json.loads(line).get('result',{}) for line in (run/'actions.jsonl').read_bytes().splitlines()]
    clicks=[x for x in actions if x.get('dispatched')]
    assert all(x['accepted'] and x['request']['recorderPid'] and x['name']!='ReceiveClick' for x in clicks)

    assert len(tx)==2 and (run/'completed.json').exists()
    assert all(x['hit'] and x['handler'] and any(e['phase']=='click' and e['accepted'] for e in x['events']) for x in clicks)
    for rec in tx:
        key='task.taskcollectionentity.chapterid'
        assert json.loads(read(Path(rec['path']))[key])==json.loads(initial[key])
        _,v=snapshot(rec)
        assert {k for k in set(v)|set(baseline) if baseline.get(k)!=v.get(k)}<={'idle','explore','manor','hospital'}
    progress=[json.loads(line)['snapshot'] for line in (run/'progress.jsonl').read_bytes().splitlines()]
    names=[x['name'] for x in clicks]
    if i!=63825:
        assert names==['TaskChapterPlate','JumpClick','Main/MainPage/LeaderCom']
        assert clicks[1]['request']['task']==i and all(x['tracked']==i for x in progress)
        obj,=read(next(run.glob('*-village.json')))
        assert obj['active'] and obj['type']=='UIHomeSettlement'
        assert v['settlementLevel']=={63506:12,63806:15}[i]
        assert any('村庄晋升'==x['text'] and x['active'] for x in obj['texts'])
    else:
        assert source['sha256']=='1f4320af9be0c08f9f23d77af349f2c377453a764f0c8aec3e59964208ec85c4'
        assert names==['TaskChapterPlate','BackClick']*2 and len(v['receipts'])==326
        assert all(not x['tracked'] and x['chapter']==40 for x in progress)
        assert {'已完成','第40章'}<={x['text'] for x in progress[-1]['texts']}
        for n in ['first','again']:
            page=read(next(run.glob(f'*-{n}.json')))
            assert page['chapter'] and sorted(row['id'] for row in page['rows'])==list(range(63822,63826))
            assert all(row['claimed'] and not row['claim'] and not row['jump'] and t[row['id']]['status']==2 for row in page['rows'])
    clips=read(next(run.glob('recordings-*/video-index.json')))['clips']
    assert len(clips)==1 and checksum(Path(clips[0]['video']))==clips[0]['sha256']
    rows.append([i,run.name,origin,path.stem,source['sha256'],len(tx),len(clicks),len(v['receipts']),prev,checksum(run/'restoration.json'),clips[0]['sha256']])
    print(i,len(v['receipts']),len(tx),len(clicks))
with (HERE/'R5-side.csv').open('w',encoding='utf-8',newline='') as f:
    writer=csv.writer(f,lineterminator='\n')
    writer.writerow(['task','run','parent_case','parent_index','parent_sha256','checkpoints','clicks','unchanged_task_receipts','terminal_sha256','restoration_sha256','clip_sha256'])
    writer.writerows(rows)
