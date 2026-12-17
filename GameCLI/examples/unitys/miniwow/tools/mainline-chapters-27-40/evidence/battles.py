"""Read only restored, indexed settlements. Keep simulated prerequisites separate."""
import csv,json,sys
from pathlib import Path
here=Path(__file__).resolve().parent
sys.path.insert(0,str(here.parent/'route'))
from route056 import r, stages, conditions, tasks, order
def rows(file):
    with (here/file).open(encoding='utf-8-sig') as f:
        return list(csv.DictReader(f))
sessions={s['case']:s for s in rows('sessions.csv')}
objective={tasks[str(i)]['Param1']:i for i in order if conditions[i] in ('PassedBattleId','ClearDesignatedDungeonChapter')}
data={}
deliveries=[]
for e in rows('events.csv'):
    case=e['case']
    label=e['label']
    if 'Side' in case or not label.startswith(('settled-','tower-to-','manor-delivery-')):
        continue
    folder=r.ROOT/case/sessions[case]['run']/'checkpoints'
    path=folder/f"{int(e['index']):05}.json"
    assert r.digest(path)==e['sha256']
    t,v=r.roundtrip(r.read(path))
    index=int(label.split('-')[-1])
    if label.startswith('manor-'):
        prior=r.roundtrip(r.read(folder/f"{int(e['index'])-1:05}.json"))[1]
        receipts=set(v['manor']['receipts'].values())-set(prior['manor']['receipts'].values())
        receipt,=[x for x in receipts if x.startswith('Delivery/')]
        deliveries.append([index,v['manor']['activeCounts'][str(index)],receipt,case,path.stem,e['sha256']])
        continue
    assert index not in data
    if index in stages:
        report=v['lastFight']
        attempt=report['attemptId']
        assert report['stageId']==index and report['won'] and v['fightReceipts'].count(attempt)==1
        rewards=' '.join(f"{a['itemId']}x{a['amount']}" for a in report['grantedRewards'])
    else:
        tower=v['tower']
        assert tower['clearedId']==index and tower['won'] and not tower['pending']
        attempt=tower['victories'][str(index)]
        assert sum(x['receipt']==attempt for x in v['totems'].values())==1
        rewards=' '.join(f'{k}x{n}' for k,n in tower['rewards'].items())
    data[index]=[case,path.stem,attempt,rewards,e['sha256']]
assert len({e[2] for e in deliveries})==len(deliveries)
assert len({x[2] for x in data.values()})==len(data)
assisted=set()
for entry in r.read(here/'supplements.json'):
    delta=entry['delta']
    if entry['use']=='加载未生效':continue
    if 'passedStages.added' in delta:
        assisted.update(delta['passedStages.added'])
    if 'tower.currentId' in delta:
        assisted.update(range(*delta['tower.currentId']))
assert not assisted.intersection(data) and not assisted.intersection(objective)
with (here/'battles.csv').open('w',encoding='utf-8-sig',newline='') as stream:
    w=csv.writer(stream,lineterminator='\n')
    w.writerow(['stage','objectiveTask','result','case','checkpoint','attemptId','rewards','sha256'])
    for i in stages+list(range(10071,10176)):
        result='实战胜利' if i in data else '仅辅助前置' if i in assisted else '未核实'
        w.writerow([i,objective.get(i,''),result,*data.get(i,['']*5)])
with (here/'deliveries.csv').open('w',encoding='utf-8-sig',newline='') as stream:
    w=csv.writer(stream,lineterminator='\n')
    w.writerow(['task','progress','delivery','case','checkpoint','sha256'])
    w.writerows(sorted(deliveries))
print('fixed',len(set(stages)&data.keys()),'tower',len(data.keys()-set(stages)),'targets',len(data.keys()&objective.keys()),'assisted',len(assisted),'deliveries',len(deliveries))
