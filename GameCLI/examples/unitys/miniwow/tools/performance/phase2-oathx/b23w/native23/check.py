"""Reconcile the two isolated traces and check every closed-page cache identity."""
import struct
import analyze as a
from pathlib import Path
from statistics import median

def summarize(run, stages):
    a.live = Path('C:/MWB23w')/run
    trace = a.rows(a.live/'notes.tsv')
    assert Path(a.read(a.live/'launch.json')[0][0]).parent.name == 'NAT23'
    assert a.read(a.live/'verified.json')['isolated'] and a.read(a.live/'verified.json')['integrity']=='ok'
    assert all(a.read(a.b/'raw'/(run+edge+'.json'))['match'] for edge in ('before','after'))
    log=(a.live/'game.log').read_text(errors='replace')
    assert 'Isolated database '+str(a.live/'miniwow.db') in log
    assert not any(k in log for k in ['Exception:', 'NullReferenceException', 'Unable to load UI resource'])
    assert all(r[2]=='0' for r in trace if r[0]=='pending')
    records=[]
    frames={}
    for frame in struct.Struct('<iiddii28qdd').iter_unpack((a.live/'frames.bin').read_bytes()):
        frames.setdefault(frame[1],[]).append(frame)
    closed=a.cache(19)
    for i in stages:
        r=a.inspect(i)
        assert not r['instances'] and not r['templateHeld'] and a.cache(i)==closed
        assert not a.get('owners',i) and a.get('warm',i)==a.get('warm',19)
        assert r['bundles']==r['loading']==0
        checks=[v for v in trace if v[:2]==['unused-end',str(i-1)]]
        sweep=round(float(checks[0][2])*1000,2) if checks else ''
        r.update(run=run,passMs=sweep,maxPassFrameMs=round(max(v[3] for v in frames[i-1]),3) if checks else '',
                 usedMiB=round(median(v[9] for v in frames[i][-15:])/1048576,3))
        records.append(r)
    return records

if __name__=='__main__':
    d=summarize('native23',[33,35])+summarize('nativepass',[27,29,31,33])
    a.save('passes.csv',d)
    trace=a.rows(a.live/'notes.tsv')
    assert [r[3] for r in trace if r[0]=='check' and r[2]=='check Hero']==['True','False']*3
    steps=sorted(int(p.stem[6:]) for p in a.live.glob('native*.tsv'))
    assert steps==[13,16,19,20,23,26,27,29,31,33,36,39]
    assert a.cache(19)==a.cache(39) and not a.get('owners',39)
    a.save('repeat-census.csv',[a.inspect(i) for i in steps])
    a.save('repeat-evidence.csv',[dict(file=p.name,bytes=p.stat().st_size,sha256=a.digest(p))
        for p in sorted(a.live.iterdir()) if p.suffix in {'.log','.tsv','.bin','.csv'} or p.name in {'verified.json','launch.json','provenance.json'}])
