"""Read-only check from the delivery folder, Python 3.11+, standard library."""
from pathlib import Path
from zipfile import ZipFile
import struct,csv,hashlib,json,statistics,sys
base=Path(__file__).resolve().parent
assert __debug__
def rows(file):
    with (base/file).open(encoding='utf-8-sig',newline='') as fp:return list(csv.DictReader(fp))
def sha(blob):return hashlib.sha256(blob).hexdigest()
with ZipFile(base/'candidate.zip') as z:
    changes=rows('changes.csv')
    assert len(changes)==len(z.namelist())==99
    for r in changes:assert sha(z.read(r['path']))==r['after']
for r in rows('evidence.csv'):
    f=base/'raw'/r['path']
    assert f.stat().st_size==int(r['size']) and sha(f.read_bytes())==r['sha256']
    with ZipFile(f) as z:
        assert z.testzip() is None
        assert not any(n.endswith(('.reg','.db','.owner','.initialized')) for n in z.namelist())
        v=json.loads(z.read('verified.json'))
        assert v['isolated'] and v['integrity']=='ok'
def sample(tag,a,b):
    with ZipFile(base/'raw'/(tag+'.zip')) as z:
        frames=list(struct.iter_unpack('<iiddii28qdd',z.read('frames.bin')))
    assert all(y[0]==x[0]+1 for x,y in zip(frames,frames[1:]))
    ids=[i for i,r in enumerate(frames) if a<=r[1]<=b]
    assert ids==list(range(ids[0],ids[-1]+1)) and ids[0]>0
    times=[frames[i][3] for i in ids]
    p=statistics.quantiles(times,n=100,method='inclusive')
    delta=lambda col:frames[ids[-1]][col]-frames[ids[0]-1][col]
    return [1000/statistics.mean(times),p[49],p[94],p[98],max(times),sum(x>50 for x in times),sum(x>100 for x in times),delta(5),delta(6)/len(times)]
for k in [0,1]:
    pairs=json.loads((base/f'matched{k}.json').read_bytes())['pairs']
    assert len(pairs)>=3
    for name,a,b in [('town',14,16),('pages',17,23),('cold',1,3)]:
        for tags in zip(*pairs):
            values=[sample(tag,a,b) for tag in tags]
            result=[(max if n==4 else sum if n in [5,6,7] else statistics.mean)(c) for n,c in enumerate(zip(*values))]
            if not k:result.pop()
            print(name,','.join(tags),*[round(v,3) for v in result])
r=sample('town1',13,102)
print('town1',*[round(v,3) for v in r])
assert [round(v,3) for v in r[:8]]==[59.892,16.69,17.427,17.853,165.946,1,1,267]
assert round(r[-1],1)==30551.6
