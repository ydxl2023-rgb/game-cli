"""Audit closed fourth-round presentation runs without touching live preferences or Unity."""
from pathlib import Path
import csv
import json

from ledger import BASE, HERE, checksum, exported, read, snapshot, tasks

assert __debug__
cases = {
    63307:('R1Max',4),63406:('R1Max',40),63506:('R1Sample',2),
    63606:('R1Continue',46),63706:('R1Continue',64),63806:('R1Continue',82),
    63303:('Preflight',1),63304:('Preflight',5),63305:('Preflight',7)
}
rows=[]
for i,(origin,number) in cases.items():
    run,=(BASE/f'MW056-SideR4-{i}').iterdir()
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
        assert v['receipts']==baseline['receipts'] and i not in v['receipts']
        assert v['fightReceipts']==baseline['fightReceipts'] and v['tower']['victories']==baseline['tower']['victories']
        states.append((t,v))
    actions=[json.loads(line).get('result',{}) for line in (run/'actions.jsonl').read_bytes().splitlines()]
    clicks=[x for x in actions if x.get('dispatched')]
    assert all(x['accepted'] and x['request']['recorderPid'] and x['name']!='ReceiveClick' for x in clicks)
    jump,=[x for x in clicks if x['name']=='JumpClick']
    assert jump['request']['task']==i
    initial_task,before=states[0]
    assert initial_task[i]['status']==0 and t[i]['status']==1
    assert t[i]['progress']==tasks[i]['FinishValue']==initial_task[i]['progress']+1
    level=t[i]['progress']
    if tasks[i]['FinishConditionType']['name']=='GuildLevelTo':
        definition=exported('HomeSettlement')[str(level)]
        assert definition['RequiredBossID'] in before['passedStages']
        assert before['settlementLevel']+1==v['settlementLevel']==level
        receipt='settlementUpgradeReceipts'
        receipt_id=level
        item,price=definition['CostItemID'],definition['Cost']
        name='Main/GuildMainPage/UpgradeBtn'
    else:
        key=tasks[i]['FinishConditionValues']['Param1']
        assert before['buildings'][str(key)]+1==v['buildings'][str(key)]==level
        receipt='buildingUpgradeReceipts'
        receipt_id=key*1000+level
        cost,=[x for x in exported('HomeBuildingCost').values() if x['LevelID']==receipt_id]
        item,price=cost['ItemID'],cost['Amount']
        name='Forge/EquipmentShopPage/panel/upgradeBtn'
    assert v[receipt]==before[receipt]+[receipt_id]
    assert before['items'][str(item)]-v['items'][str(item)]==price
    upgrade,=[x for x in clicks if x['name']==name]
    assert upgrade['hit'] and upgrade['handler'] and any(e['phase']=='click' and e['accepted'] for e in upgrade['events'])
    clips=read(next(run.glob('recordings-*/video-index.json')))['clips']
    assert clips and all(checksum(Path(x['video']))==x['sha256'] for x in clips)
    rows.append([i,run.name,origin,path.stem,source['sha256'],len(tx),len(clicks),receipt_id,item,price,
                 len(v['receipts']),prev,checksum(run/'restoration.json'),' '.join(x['sha256'] for x in clips)])
    print(i,receipt_id,item,price,len(v['receipts']),len(tx),len(clicks))
with (HERE/'R4-side.csv').open('w',encoding='utf-8',newline='') as f:
    writer=csv.writer(f,lineterminator='\n')
    writer.writerow(['task','run','parent_case','parent_index','parent_sha256','checkpoints','clicks','upgrade_receipt',
                     'item','cost','unchanged_task_receipts','terminal_sha256','restoration_sha256','clip_sha256'])
    writer.writerows(rows)
