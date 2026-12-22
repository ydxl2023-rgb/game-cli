"""Aggregate the isolated timing evidence. Times in milliseconds, sizes in bytes unless marked."""
from pathlib import Path
import csv, json, math, statistics, re
from frames import output, labels, pct

def save(name, cols, rows):
    with (output/name).open('w',newline='') as stream:
        writer = csv.writer(stream)
        writer.writerow(cols.split(','))
        writer.writerows(rows)

def summary(series):
    return [round(pct(series,p),5) for p in (50,95,99,100)]

def all_frames():
    for path in sorted(output.glob('*-frames.json')):
        frames=json.loads(path.read_bytes())['frames']
        ms=[f['ms'] for f in frames]
        yield [path.name[:-12],len(frames),round(1000*len(ms)/sum(ms),2),*summary(ms),
               *[sum(x>limit for x in ms) for limit in (33,50,100)],
               round(statistics.mean(f['main'] for f in frames)/1e6,2),
               round(sum(f['allocated'] for f in frames)/1048576,2),
               frames[-1]['gc']-frames[0]['gc'],round(max(f['memory'] for f in frames)/1048576,2)]
save('overall.csv','build,n,fps,p50_ms,p95_ms,p99_ms,max_ms,over33,over50,over100,mean_main_ms,alloc_mib,collections,peak_heap_mib',all_frames())

def methods():
    rows=[list(map(int,x)) for x in csv.reader((output/'transactions.csv').read_text(encoding='utf-8-sig').splitlines())]
    assert len(rows)==60 and all(x[-2:]==[0,1] for x in rows)
    for name,series in [('total',[x[1] for x in rows]),('commit',[x[2] for x in rows]),
                        ('excluding-commit',[x[1]-x[2] for x in rows])]:
        yield [name,len(series),*summary([1000*y/x[3] for x,y in zip(rows,series)])]
save('timings.csv','scope,n,p50_ms,p95_ms,p99_ms,max_ms',methods())

def growth():
    for path in sorted(output.glob('*-scaling.log')):
        lines=path.read_text(encoding='utf-8-sig').splitlines()
        history=next(x for x in lines if x.startswith('history,')).split(',')[1:]
        rows=[list(map(int,x.split(',')[1:])) for x in lines if x.startswith('probe,')]
        assert len(rows)==30 and all(x[4:6]==[1,0] for x in rows)
        yield [path.name[:-12],*history,('' if path.name.startswith('retained-') else lines[0].split('=')[1]),pct([x[2] for x in rows],50),
               *summary([1000*x[3]/x[1] for x in rows]), *summary([1000*x[-1]/x[1] for x in rows])]
save('history-cost.csv','case,reports,history_bytes,open_load_ms,candidate_bytes,prep_p50,prep_p95,prep_p99,prep_max,report_p50,report_p95,report_p99,report_max',growth())

def ops():
    for path in sorted(output.glob('counter-*.log')):
        last=[0]*6
        for line in path.read_text(encoding='utf-8-sig').splitlines():
            if not line.startswith('MW_OPS '):
                continue
            step,freq,*values=map(int,line[7:].split(','))
            elapsed,copies,serial,q,w,commit=[x-y for x,y in zip(values,last)]
            yield [path.stem,labels[step],elapsed*1000/freq,copies,serial,q,w,commit*1000/freq]
            last=values
save('operations.csv','run,scope,open_ms,snapshots,serialize_calls,queries,writes,commit_ms',ops())




def focused(kind):
    for path in sorted((output/'task-order').glob('*-'+kind+'.log')):
        data=[list(map(int,row.split(','))) for row in path.read_text(encoding='utf-8-sig').splitlines()
              if re.match(r'^-?\d+,',row)]
        first,*rows=data
        if kind=='load':
            assert len(rows)==20
            yield [path.stem,first[3]*1000/first[1],pct([r[4] for r in rows],50),
                   *summary([1000*r[3]/r[1] for r in rows]), *summary([1000*r[2]/r[1] for r in rows])]
        else:
            assert len(rows)==60
            yield [path.stem,first[1],first[2],pct([r[3] for r in rows],50),
                   *summary([1000*r[4]/r[5] for r in rows])]
save('load-timing.csv','group,first_ms,warm_bytes,p50,p95,p99,max,open_p50,open_p95,open_p99,open_max',focused('load'))
save('task-timing.csv','group,tasks,first_writes,warm_bytes,p50,p95,p99,max',focused('order'))
