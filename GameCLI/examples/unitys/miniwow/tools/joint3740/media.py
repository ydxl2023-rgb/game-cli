"""Replay MW-080 captured video timelines and match actual hit events to business commits."""
from pathlib import Path
import csv,hashlib,json
root=Path('client/Library/GameCLI/Joint3740')
def read(path):
    return json.loads(path.read_bytes())
def ledger(time,i):
    return json.loads(read(next(root.glob(f'{time}*/ledger-{i}.json')))['home.homeentity.village'])
def digest(p):
    with p.open('rb') as stream:
        return hashlib.file_digest(stream,'sha256').hexdigest()
def media():
    ids=set()
    movies=[]
    events=[]
    for d in sorted(root.glob('1*-*')):
        if not (d/'capture').is_dir():continue
        a=read(d/'manifest.json')
        v=a['validation']
        c=a['capture']
        assert c['captureKind']=='window-video' and c['status']=='closed' and c['exit']==0
        assert v['maximumPtsErrorSeconds']==v['decodeExit']==0
        for entry in a['files']:
            assert digest(d/'capture'/entry['name'])==entry['sha256']
        pts=[float(x.split()[0]) for x in (d/'capture/video-timestamps.tsv').read_text().splitlines() if x.strip()]
        assert len(pts)==a['frames']==v['frames'] and all(i<j for i,j in zip(pts,pts[1:]))
        samples=read(d/'guide.json') if (d/'guide.json').exists() else []
        for x in samples:
            assert x['active'] and not x['outside'] and abs(x['x']-x['fx'])+abs(x['y']-x['fy'])<.01
            assert x['blocked']==(x['time']<x['ready'])
        count=0
        for p in sorted(d.glob('click-*'),key=lambda p:read(p)['stamp']):
            x=read(p)
            if not x['accepted']:
                assert not x['dispatched']
                print('Excluded',d.name,x['name'],x['reason'])
                continue
            assert x['dispatched'] and x['hit'] and x['handler']==x['button']
            assert [e['phase'] for e in x['events'] if e['phase']!='scroll']==['down','up','click']
            t=(x['stamp']-621355968000000000)/1e7-c['inputStartUnix']
            assert -.1<=t<=pts[-1]+.1
            rid=x['request']['identity']
            if rid>80000:ids.add(rid)
            if '/' in x['name']:
                seq=[q for q in samples if q['target']==x['button'] and q['stamp']<=x['stamp'] and x['stamp']-q['stamp']<50000000]
                if d.name.startswith('161246'):seq=read(next(root.glob('161221*/guide.json')))
                assert x['masks']==1 and any(q['blocked'] and q['hit']=='TaskGuideMask' for q in seq),p
                assert any(not q['blocked'] and q['hit']==x['hit'] for q in seq),p
            count+=1
            events.append([d.name,round(min(pts,key=lambda f:abs(f-t)),3),rid,x['name'],x['button'],x['hit'],x['masks'],p.name])
        movies.append([d.name,c['window']['pid'],len(pts),len(samples),count,digest(d/'capture/capture.mp4')])
    print(ids)
    for filename,rows,columns in [('movies',movies,'run pid frames samples hits sha256'),('hits',events,'run pts id query button hit masks record')]:
        with (Path(__file__).parent/(filename+'.csv')).open('w',newline='',encoding='utf8') as f:
            w=csv.writer(f)
            w.writerow(columns.split())
            w.writerows(rows)
    print(len(movies),sum(m[2] for m in movies),sum(m[3] for m in movies),len(events))

if __name__=='__main__':

    media()

