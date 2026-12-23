"""Cross-check the published replay summaries against immutable operation logs and host windows."""
from pathlib import Path
import csv,json,math,sys
from hashlib import sha256

def require(ok,msg):
    if not ok: raise ValueError(msg)

def verify(path):
    def table(name):
        with (path/name).open(encoding='utf-8-sig') as f:
            return list(csv.DictReader(f))
    host=table('host.csv')
    sums={r['name']:r for r in table('summary.csv')}
    timings=table('samples.csv')
    output=[]
    for file in sorted(path.glob('*-replay.log')):
        case=file.name.split('-')[0]
        info=json.loads((path/f'{case}.json').read_text())
        require(info['parent']['sha256']==info['child']['parent'],'Digest chain')
        recs=list(csv.reader(file.read_text(encoding='utf-8').lstrip('\ufeff').splitlines()))
        copies=list(range(info['repeats']))
        require([int(r[2]) for r in recs if r[0]=='verified']==copies,'Missing postcondition checks')
        require([r['index'] for r in info['verified'] if r['isolated'] and r['integrity']=='ok']==copies,'Missing DB checks')
        for method in sorted({r[1] for r in recs if r[0]=='sample'}):
            operation=method.split('.')[1]
            is_tx=operation in ['Grant','Duplicate','SaveDelta','SaveTasks']
            group=[list(map(int,r[2:])) for r in recs if r[0]=='sample' and r[1]==method and int(r[2])>=(2 if is_tx else 0)]
            raw=[[int(r[k]) for k in ['i','ticks','freq','bytes','gc','queries','writes','commit_ticks','unix_ms']]
                  for r in timings if r['name']==method]
            require(raw==group and len(group)==int(sums[method]['n']),method)
            for col,data in [('us',[r[1]/r[2]*1e6 for r in group]),('B',[r[3] for r in group]),
                             ('commit_us',[r[7]/r[2]*1e6 for r in group])]:
                for p in [50,95,99,100]:
                    measured=sorted(data)[(p*len(data)+99)//100-1]
                    require(abs(measured-float(sums[method][col+str(p)]))<0.0001,method+' '+col)
            require(sum(r[5] for r in group)==int(sums[method]['queries_sum']),method+' query count')
            require(sum(r[6] for r in group)==int(sums[method]['writes_sum']),method+' DML count')
            if operation=='Duplicate':
                require(all(not (r[3] or r[5] or r[6]) for r in group),'Duplicate had side effects')
            if not is_tx: continue
            peak=max(group,key=lambda r:r[1]/r[2])
            ms=[r[1]*1e3/r[2] for r in group]
            relevant=[h for h in host if peak[8]<=int(h['unix_ms'])<=peak[8]+max(ms)]
            output.append(dict(method=method,peak_i=peak[0],max_ms=max(ms),paired_commit_ms=peak[7]*1e3/peak[2],
                               **{f'over_{t}ms':sum(x>t for x in ms) for t in [50,100,500,1000]},host_n=len(relevant),
                               cpu_max=max((float(r['cpu_pct']) for r in relevant if r['cpu_pct']),default=None),
                               queue_max=max((float(r['queue']) for r in relevant if r['queue']),default=None),
                               write_ms_min=min((1000*float(r['avg_write_s']) for r in relevant if r['avg_write_s']),default=None),
                               write_ms_max=max((1000*float(r['avg_write_s']) for r in relevant if r['avg_write_s']),default=None)))
    with (path/'tails.csv').open('x',newline='') as f:
        writer=csv.DictWriter(f,fieldnames=output[0],lineterminator='\n')
        writer.writeheader()
        writer.writerows(output)
    print(path,len(sums),len(timings),'OK')
    return json.loads((path/'build.json').read_text())['sources']

if __name__=='__main__':
    baseline=verify(Path(sys.argv[1]))
    for extra in sys.argv[2:]:
        additional=verify(Path(extra))
        require({k:v for k,v in baseline.items() if k.startswith('client/')}==
                {k:v for k,v in additional.items() if k.startswith('client/')},'Client changed')
