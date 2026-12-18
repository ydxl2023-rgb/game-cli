"""Recover event indices from original MP4 PTS without changing the automatic recorder manifests."""
import bisect,csv,json,hashlib
from pathlib import Path
d=Path(__file__).resolve().parents[1]
base=d.parents[2]/'client/Library/GameCLI/Continuous'
def read(name):
    with (d/name).open(encoding='utf-8-sig',newline='') as f:return list(csv.DictReader(f))
def save(name,rows):
    with (d/name).open('w',encoding='utf-8-sig',newline='') as f:
        writer=csv.DictWriter(f,fieldnames=list(rows[0]),lineterminator='\n')
        writer.writeheader()
        writer.writerows(rows)
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
trips=read('quick-fights.csv')
clips=read('quick-clips.csv')
for c in clips:
    if c['sealed']=='True':continue
    directory=base/c['run']/c['session']/'recordings-000001'
    path=directory/c['clip']
    info=json.loads((path/'recovered.json').read_bytes())
    ts=path/'window-video/video-timestamps.tsv'
    assert sha(ts)==info['ptsSha256'] and sha(ts.with_name('capture.mp4'))==info['sha256']
    pts=[float(x.split()[0]) for x in ts.read_text().splitlines()]
    assert len(pts)==info['frames'] and all(a<b for a,b in zip(pts,pts[1:]))
    c.update(frames=len(pts),origin=info['origin'],lastPTS=pts[-1],reason='manual-recovery',
             sha256=info['sha256'],ptsSHA256=info['ptsSha256'])
    seen=[]
    events=[json.loads(line) for line in (directory/'timeline.jsonl').read_bytes().splitlines()]
    attempts={e['data']['data']['attemptId']:e['data']['data']['stage'] for e in events
              if e['kind']=='event' and e['data']['label']=='departure'}
    for raw in (directory/'timeline.jsonl').read_bytes().splitlines():
        event=json.loads(raw)
        if event['kind']!='event':continue
        v=event['data']
        key=v['label']+'PTS'
        if key not in trips[0]:continue
        stamp=v['start']-info['origin']
        if not pts[0]<=stamp<=pts[-1]:continue
        stage=attempts.get(v['data'].get('attemptId'))
        for trip in trips:
            if trip['run']!=c['run'] or trip['stage']!=str(stage):continue
            j=bisect.bisect_left(pts,stamp)
            idx=min(range(max(0,j-1),min(len(pts),j+1)),key=lambda k:abs(pts[k]-stamp))
            trip[key]=trip[key] or f"{c['clip']}/{idx}/{pts[idx]:.6f}"
            if trip['stage'] not in seen:seen.append(trip['stage'])
    c['stages']='|'.join(seen)
save('clips.csv',clips)
save('fights.csv',trips)
