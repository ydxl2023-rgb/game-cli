"""Build non-sensitive summaries from closed local DFIX runs. Run in the product directory."""
from pathlib import Path
import json, csv, hashlib, bisect
from collections import Counter
root=Path('client/Library/GameCLI/Continuous')
out=Path('tools/fixed-battle-expansion/area06-106009-106016')
read=lambda p:json.loads(p.read_bytes())
def sha(p):
    with p.open('rb') as f:
        return hashlib.file_digest(f,'sha256').hexdigest()
def save(name,rows):
    with (out/name).open('w',encoding='utf-8-sig',newline='') as file:
        writer=csv.DictWriter(file,fieldnames=list(rows[0]),lineterminator='\n')
        writer.writeheader()
        writer.writerows(rows)
def loadlines(path):
    return [json.loads(x) for x in path.read_bytes().splitlines()]
def wallet(v):
    return [v['items'].get(str(i),0) for i in (70047,70008,83101)]
def join(seq):
    return '|'.join(map(str,seq))
runs=[];clips=[];fights=[];lanes=[]
for folder in sorted(root.glob('DFIX-*/*')):
    if not (folder/'restoration.json').exists():
        continue
    run=folder.parent.name
    end=read(folder/'restoration.json')
    assert end['exactTyped'] and end['exactNamespace'] and not end['backupActive']
    assert not end['errors'] and not end['recordingPids'] and not end['editor']['isPlaying'] and not end['editor']['isPaused']
    events=[]
    indices=[]
    for t in sorted(folder.glob('recordings-*/timeline.jsonl')):
        events.extend(row['data'] for row in loadlines(t) if row['kind']=='event')
        for d in sorted(t.parent.glob('clip-*')):
            auto=(d/'sealed.json').exists()
            seal=read(d/('sealed.json' if auto else 'recovered.json'))
            video=d/'window-video/capture.mp4'
            ts=video.with_name('video-timestamps.tsv')
            assert sha(video)==seal['sha256'] and sha(ts)==seal['ptsSha256']
            stamps=[float(line.split()[0]) for line in ts.read_text().splitlines()]
            assert len(stamps)==seal['frames'] and all(x<y for x,y in zip(stamps,stamps[1:]))
            indices.append((d.name,seal['origin'],stamps))
            clips.append(dict(run=run,clip=d.name,seal='automatic' if auto else 'manual-exclude-10.7-12.1',
                              frames=len(stamps),lastPTS=stamps[-1],origin=seal['origin'],dimensions=join(seal['size']),
                              sha256=seal['sha256'],ptsSHA256=seal['ptsSha256']))
    def pts(stamp):
        matches=[]
        for name,origin,stamps in indices:
            value=stamp-origin
            if not stamps[0]-.1<=value<=stamps[-1]+.1:
                continue
            n=bisect.bisect_left(stamps,value)
            best=min(range(max(0,n-1),min(n+1,len(stamps))),key=lambda j:abs(stamps[j]-value))
            matches.append(f'{name}/{best}/{stamps[best]:.6f}')
        return join(matches)
    records=loadlines(folder/'transactions.jsonl')
    runs.append(dict(run=run,session=folder.name,seconds=round(read(folder/'duration.json')['seconds'],3),
                     inputSHA=read(folder/'source.json')['sha256'],checkpoints=len(records),last=records[-1]['label'],
                     exactTyped=end['exactTyped'],exactNamespace=end['exactNamespace'],backup=end['backupActive'],
                     playing=end['editor']['isPlaying'],paused=end['editor']['isPaused'],clips=len(indices),
                     consoleErrors=read(folder/'final-console.json')['totalCount'],restoreProof=sha(folder/'restoration.json')))
    previous=None
    for row in records:
        file=folder/'checkpoints'/Path(row['path']).name
        assert sha(file)==row['sha256'] and (not previous or previous==row['parent'])
        previous=row['sha256']
        v=json.loads(read(file)['home.homeentity.village'])
        if row['label']=='before-departure':
            before=wallet(v)
            initial=file.stem
        if not row['label'].startswith('visible-'):
            continue
        f=v['lastFight']
        stage=f['stageId']
        def event(label):
            return next(x for x in events if x['label']==label and x['data'].get('attemptId')==f['attemptId'])
        playing=event('playing')
        state=read(next(folder.glob(f"{playing['data']['sequence']:03}-*-playing.json")))
        assert len(state['rooms'])==3 and state['stageId']==stage
        reward=join(str(t['itemId'])+'x'+str(t['amount']) for t in f['grantedRewards'])
        fights.append(dict(run=run,stage=stage,fromCheckpoint=initial,paid=file.stem,sha256=row['sha256'],
                           scene=join(state['rooms']),speed=state['speed'],wins=f['wins'],won=f['won'],
                           passed=stage in v['passedStages'],receiptCount=v['fightReceipts'].count(f['attemptId']),
                           before=join(before),after=join(wallet(v)),granted=reward,
                           readyPTS=pts(playing['start']),resultPTS=pts(event('fixed-settlement')['start'])))
        for lane in f['formation']:
            battles=lane['encounters']
            foes={x['instanceId']:x['modelId'] for b in battles for x in b['enemies']}
            actions=[a for b in battles for turn in b['rounds'] for a in turn['actions']]
            triggers=[str(foes[a['casterId']])+'/'+str(a['playId']) for a in actions if a['casterId'] in foes]
            lanes.append(dict(run=run,stage=stage,paid=file.stem,lane=lane['number'],won=lane['won'],
                              party=join(x['ownedHeroId'] for x in lane['members']),
                              waves=';'.join(join(x['modelId'] for x in b['enemies']) for b in battles),
                              actions=len(actions),monsterCasts=join(triggers)))
for name,rows in [('sessions.csv',runs),('clips.csv',clips),('results.csv',fights),('lanes.csv',lanes)]:
    if rows:
        save(name,rows)
        print(name,len(rows))
