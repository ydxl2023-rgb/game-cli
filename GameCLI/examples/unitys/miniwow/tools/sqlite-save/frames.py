"""Summarize continuous Editor frames. Keep raw samples separate from private test inputs."""
from pathlib import Path
import csv, json, math, statistics, sys, hashlib, re
output = Path(__file__).resolve().parents[2]/'outputs/sqlite-save'
labels=['','startup','login-home','idle','movement','heroes','deployment','filters-close','inn','inn-close','shop','shop-close','production','diagnostic-report','diagnostic-level','late-idle','hospital-route','hospital-close','manor','manor-close','arena','tower-open','tower-challenge','tower-close','upgrade-retry','claim-repeat','trade-idle','forge-open','equipment-order','equipment-wait','equipment-check','recovery','dispatch-return','recovery-check','paid-resume','paid-confirm']
def pct(v,p):
    return sorted(v)[math.ceil(len(v)*p/100)-1]
def collect(path):
    data=json.loads((path/'frames.json').read_bytes())
    log=(path/'editor.log').read_text(encoding='utf-8',errors='replace')
    markers=re.findall(r'^MW_.*',log,re.M)
    assert 'MW_COUNTERS True True' in markers
    assert not re.search(r'^\w*Exception:',log,re.M)
    frames=data['frames']
    assert all(a['number']+1==b['number'] for a,b in zip(frames,frames[1:]))
    prefix=path.name.split('-')[0]+('-recovery' if any(f['phase']==31 for f in frames) else '-trade' if any(f['phase']==26 for f in frames) else '-late' if any(f['phase']==15 for f in frames) else '')
    (output/(prefix+'-frames.json')).write_bytes((path/'frames.json').read_bytes())
    (output/(prefix+'-markers.log')).write_text('\n'.join(markers)+'\n',encoding='utf-8')
    digests=[hashlib.sha256((path/k).read_bytes()).hexdigest() for k in
             ('home.homeentity.village.json','task.taskcollectionentity.chapterid.json','home.homeentity.opening.txt')]
    identity=[data[k] for k in ('width','height','targetFrameRate','quality')]+digests
    print(path.name,len(frames),identity[:4])
    return prefix,identity,frames
def summarize(prefix,frames):
    for step in dict.fromkeys(f['phase'] for f in frames):
        rows=[f for f in frames if f['phase']==step]
        ms=[f['ms'] for f in rows]
        stats=[len(rows)*1000/sum(ms)]+[pct(ms,p) for p in [50,95,99,100]]
        yield [prefix,labels[step],len(rows),*[round(x,3) for x in stats],
               *[sum(x>threshold for x in ms) for threshold in (33,50,100)],
               round(statistics.mean(f['main'] for f in rows)/1e6,3),
               sum(f['allocated'] for f in rows),max(f['allocated'] for f in rows),
               rows[-1]['gc']-(frames[frames.index(rows[0])-1]['gc'] if rows[0]!=frames[0] else rows[0]['gc']),
               round(statistics.mean(f['memory'] for f in rows)/1048576,2),
               round(max(f['memory'] for f in rows)/1048576,2)]
if __name__=='__main__':
    cases=[collect(Path(path)) for path in sys.argv[1:]]
    assert len(cases)%2==0
    for old,new in zip(cases[::2],cases[1::2]):
        assert old[1]==new[1]
    with (output/'frames.csv').open('w',newline='') as f:
        writer=csv.writer(f)
        writer.writerow('build,scenario,n,fps,p50_ms,p95_ms,p99_ms,max_ms,over33,over50,over100,mean_main_ms,gc_bytes,peak_frame_alloc,collections,mean_heap_mib,peak_heap_mib'.split(','))
        for prefix,identity,frames in cases:
            writer.writerows(summarize(prefix,frames))
    (output/'frame-inputs.json').write_text(json.dumps({k:v for k,v,_ in cases},indent=2))
