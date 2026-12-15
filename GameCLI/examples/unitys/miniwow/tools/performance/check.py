"""Independent accounting checks over original CLI observations and production snapshots."""
from pathlib import Path
import json,sys,hashlib,math
from summary import root

def digest(data):
    return hashlib.sha256(json.dumps(data,sort_keys=True).encode()).hexdigest()

def replay(directory):
    load=lambda pattern:json.loads(next(directory.glob(pattern)).read_bytes())
    initial=json.loads(load('three*json')['home.homeentity.village'])
    final=load('*-forge-restarted.json')
    protection=load('restoration.json')
    assert protection['exactNamespace'] and protection['exactTyped'] and not protection['errors']
    assert not protection['backupActive']
    assert not any(protection['editor'][k] for k in ['isPlaying','isPaused','isPlayingOrWillChangePlaymode'])
    snapshots=[row['save'] for row in map(json.loads,(directory/'observations.jsonl').read_bytes().splitlines()) if row.get('save')]
    old=initial['lastFight']
    new=final['lastFight']
    assert old['attemptId']!=new['attemptId']
    historical={k:v['assembly'] for k,v in initial['explore']['randomEvents'].items() if v['assembly']}
    for state in snapshots+[final]:
        assert state['lastFight'] in (old,new)
        for k,v in historical.items():
            assert v==state['explore']['randomEvents'][k]['assembly']
    assert set(final['fightReceipts'])-set(initial['fightReceipts'])=={new['attemptId']}
    bags=[v for v in final['tax']['entries'].values() if v['attemptId']==new['attemptId'] and (v['tax'] or v['materials'])]
    assert bags and all(v['submitted'] for v in bags)
    assert len(set(v['receiptId'] for v in bags))==len(bags)
    assert not new['won'] or final['explore']['randomEvents'][new['eventId']]['status']==3
    animations=[]
    for path in sorted(directory.glob('*-production-frames.json')):
        frames=[r for r in json.loads(path.read_bytes()) if r['progress'] and r['image']]
        intervals=[(r['time']-p['time'])*1000 for p,r in zip(frames,frames[1:])]
        assert intervals and max(r['fill'] for r in frames)>min(r['fill'] for r in frames)
        animations.append([len(frames),round(max(intervals),2)])
    assert len(animations)==3
    passive = None
    if list(directory.glob('*-delivery-passive.json')):
        records = load('*-delivery-passive.json')
        delta = [b['balance']-a['balance'] for a,b in zip(records,records[1:])]
        assert min(delta)>=0 and sum(delta)==sum(v['tax'] for v in bags)
        intervals = sorted((b['time']-a['time'])*1000 for a,b in zip(records,records[1:]))
        assert records[-1]['frame']-records[0]['frame']==len(intervals)
        passive = dict(changes=sum(d>0 for d in delta),frames=len(records),seconds=sum(intervals)/1000,
                       fps=len(intervals)*1000/sum(intervals),maxMs=intervals[-1],
                       p99=intervals[math.ceil(len(intervals)*.99)-1],over50=sum(d>50 for d in intervals))
    return dict(passive=passive,run=directory.name,source=digest(initial),original=digest(old),historical=len(historical),
                observations=len(snapshots),final=digest(new),typed=protection['typedHash'],won=new['won'],
                heroes=[v['heroId'] for v in bags],tax=sum(v['tax'] for v in bags),animations=animations)

def production(label):
    states={}
    for phase in ['start','enabled','work','done','reload']:
        path=root/f'ledger_{label}-{phase}.json'
        data=json.loads(path.read_bytes())
        if phase!='start':
            assert data==json.loads(path.with_name(path.name.replace('ledger_', 'disk_')).read_bytes()),phase
        states[phase]=data
    for k in ['hospital','inn']:
        assert all(states[q][k]['automatic'] for q in ['enabled','work','done','reload'])
        assert states['work'][k]['workId'] and states['work'][k]['workEndTicks']>0
    for k in ['crafts','innCrafts']:
        assert states['reload'][k]>=states['done'][k]>states['start'][k]
    assert all(s['lastFight']==states['start']['lastFight'] for s in states.values())
    return {phase:[s['crafts'],s['innCrafts'],*[s['items'].get(i,0) for i in ['77001','77101','77011','77111']]]
            for phase,s in states.items()}

if __name__=='__main__':
    if not __debug__: raise SystemExit('Assertions required')
    for arg in sys.argv[1:]:
        print(json.dumps(replay(root/'runs'/arg) if arg.endswith('preflight') else production(arg)))
