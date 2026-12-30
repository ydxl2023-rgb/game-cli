"""Replay MW-080 captured video timelines and match actual hit events to business commits."""
from pathlib import Path
import csv,hashlib,json
root=Path('client/Library/GameCLI/MW080')
def read(path):
    return json.loads(path.read_bytes())
def ledger(time,i):
    return json.loads(read(next(root.glob(f'{time}*/ledger-{i}.json')))['home.homeentity.village'])
def same(a,b):
    for k in ('daily','growthTrial','items','receipts','totems','heroReceipts'):
        assert a[k]==b[k],k
def digest(p):
    with p.open('rb') as stream:
        return hashlib.file_digest(stream,'sha256').hexdigest()
def check():
    a,b,c=[ledger(t,i) for t,i in [(160141,2),(160343,15),(160423,7)]]
    assert a['items']['70062']==1005 and b['items']['70062']==965 and c['items']['70062']==985
    assert max(x['level'] for x in b['manor']['workers'])==5 and '90081' in c['growthTrial']['tasks']
    d=ledger(160447,9)
    assert c['totems']['2']['defId']==10102 and d['totems']['2']['defId']==10103
    assert c['items']['70044']-d['items']['70044']==5 and '90050' not in d['growthTrial']['tasks']
    e,f,g,h=[ledger(t,i) for t,i in [(160511,11),(160545,2),(160545,15),(160626,2)]]
    assert [v['manor']['level'] for v in (d,e,f)]==[2,3,5]
    assert [v['items']['83031'] for v in (d,e,f)]==[690,570,50]
    assert d['items']['70001']-f['items']['70001']==33000
    assert '80007' not in g['daily']['progress'] and h['daily']['progress']['80007']==1
    assert h['items']['83038']-g['items']['83038']==11
    assert h['manor']['gathered']==g['manor']['gathered']+1
    i=ledger(160705,14)
    assert i['daily']['tasks']==[80001,80007] and i['items']['20005']-h['items'].get('20005',0)==20
    assert all(str(k) in i['growthTrial']['tasks'] for k in range(90032,90036))
    for t,n in [(160736,6),(160922,3),(160922,12)]: same(i,ledger(t,n))
    j,k,l,m=[ledger(t,n) for t,n in [(161049,10),(161049,16),(161144,10),(161144,17)]]
    assert [v['growthTrial']['counts'].get('HeroBreakthrougCount',0) for v in (j,k,l,m)]==[0,1,5,5]
    assert j['growth']['125']['star']==1 and l['growth']['125']['star']==6
    assert j['items']['31125']-l['items']['31125']==170 and '90065' in m['growthTrial']['tasks']
    same(m,ledger(161246,2))
    print('Transactions and restart passed')
if __name__=='__main__':
    assert __debug__
    check()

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
    assert {80007,90032,90033,90034,90035,90050,90065,90081}<=ids
    for filename,rows,columns in [('movies',movies,'run pid frames samples hits sha256'),('hits',events,'run pts id query button hit masks record')]:
        with (Path(__file__).parent/(filename+'.csv')).open('w',newline='',encoding='utf8') as f:
            w=csv.writer(f)
            w.writerow(columns.split())
            w.writerows(rows)
    print(len(movies),sum(m[2] for m in movies),sum(m[3] for m in movies),len(events))

if __name__=='__main__':
    same(ledger(161144,17),ledger(161319,17))
    media()
