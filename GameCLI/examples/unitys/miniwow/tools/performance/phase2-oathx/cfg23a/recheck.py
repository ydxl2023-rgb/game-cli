"""Recompute method totals from raw clock, GC and allocation records without Unity or third-party modules."""
import zipfile,statistics,hashlib,json,csv,io,struct
from pathlib import Path
q=Path(__file__).resolve().parent
def decode(blob):
    return list(csv.reader(io.StringIO(blob.decode('utf-8-sig')),delimiter='\t'))
with (q/'results/runs.csv').open() as fp:
    runs=list(csv.DictReader(fp))
with (q/'results/details.csv').open() as fp:
    details={(r['tag'],r['scenario'],r['table']):r for r in csv.DictReader(fp)}
assert len(runs)==12 and len(details)==9*143
for r in runs:
    tag=r['tag']
    first=r['mode']=='timing' and r['scenario']=='fresh'
    prefix='previous/' if first else ''
    with zipfile.ZipFile(q/'raw'/(tag+'.zip')) as archive:
        def get(name):return archive.read(prefix+name)
        assert json.loads(get('verified.json'))['isolated']
        sample=decode(get('config.tsv'))
        calls,frame,ok,n,t,hz,_,_=map(int,sample[1])
        rows=[list(map(int,x)) for x in sample[3:]]
        assert len(rows)==n and calls==ok==1
        dur=(rows[-1][1]-rows[0][1])*1000/hz
        assert abs(dur-float(r['ms']))<1e-6
        assert int(r['gc'])==rows[-1][3]-rows[0][3]
        frames=list(struct.iter_unpack('<iiddii28qdd',get('frames.bin')))
        target=[f for f in frames if f[0]==frame]
        assert len(target)==1 and abs(target[0][3]-float(r['frame_ms']))<1e-5
        assert all(a[0]+1==b[0] for a,b in zip(frames,frames[1:]))
        names=decode(get('tables.tsv'))[1:]
        assert len(names)==len({x[1] for x in names})==t
        if not names:continue
        assert t==143
        for i,(_,name,sz) in enumerate(names):
            start=1+i*8
            d=details[tag,r['scenario'],name]
            assert abs((rows[start+8][1]-rows[start][1])*1000/hz-float(d['ms']))<1e-6
            assert abs((rows[start+4][1]-rows[start+3][1])*1000/hz-float(d['deserialize_ms']))<1e-6
            if r['mode']=='alloc':
                assert rows[start+8][2]-rows[start][2]==int(float(d['B']))
                assert rows[start+4][2]-rows[start+3][2]==int(float(d['deserialize_B']))
print('Verified',len(runs),'runs,',len(details),'table records')
