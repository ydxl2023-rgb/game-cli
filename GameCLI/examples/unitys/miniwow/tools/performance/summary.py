"""Read raw pre-render samples. Report nearest-rank tails and aggregate cost per operation."""
import sys, json, math, csv
from pathlib import Path
root = Path(__file__).resolve().parents[2]/'client/Library/MWPerf'

def summarize(path):
    data = json.loads(path.read_text())
    frames = data['frames']
    times = sorted(f['ms'] for f in frames)
    n = len(times)
    if not n:
        raise ValueError(path)
    total = lambda k: sum(f.get(k,0) for f in frames)
    avg = lambda k: total(k)/n
    per = lambda k,c: total(k)*1000/data['Frequency']/total(c) if total(c) else None
    pct = lambda p: times[math.ceil(p*n)-1]
    mem = [f['memory']/2**20 for f in frames]
    rows = dict(label=path.stem, n=n, seconds=sum(times)/1000, fps=n*1000/sum(times),
                mean=sum(times)/n,p50=pct(.50),p95=pct(.95),p99=pct(.99),maximum=max(times),
                over33=sum(t>33 for t in times),over50=sum(t>50 for t in times),over100=sum(t>100 for t in times),
                main=avg('main')/1e6,loop=avg('loop')/1e6,camera=avg('camera')/1e6,canvas=avg('canvas')/1e6,
                allocKiB=avg('alloc')/1024,gc=frames[-1]['gc']-frames[0]['gc'],
                startMiB=mem[0],endMiB=mem[-1],peakMiB=max(mem),
                sqlQueries=total('queries'),sqlWrites=total('statements'),
                commitMs=total('commit')*1000/data['Frequency'],sectionSerializations=total('sections'),
                requests=total('saves'),writes=total('writes'),maxWrites=max(f['writes'] for f in frames),
                serialize=per('serial','writes'),write=per('write','writes'),copies=total('copies'),
                copy=per('copy','copies'),deserialize=per('read','copies'),dispatch=total('dispatch'),
                activities=total('activities'),activityMs=per('activity','activities'),
                dispatchMs=per('capture','dispatch'),positions=len(set((f['x'],f['z']) for f in frames)),
                minChars=min((f['bytes'] for f in frames if f['bytes']),default=0),maxChars=max(f['bytes'] for f in frames))
    return {k:round(v,4) if isinstance(v,float) else v for k,v in rows.items()}

if __name__ == '__main__':
    out = None
    for label in sys.argv[1:]:
        for path in sorted(root.glob(label+'-*.json')):
            row = summarize(path)
            if out is None:
                out = csv.DictWriter(sys.stdout,fieldnames=list(row),lineterminator='\n')
                out.writeheader()
            out.writerow(row)

