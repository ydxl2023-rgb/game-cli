"""Decode an exited isolation run. Report aligned evidence without equating waiting with CPU work."""
from pathlib import Path
import json,struct,sys
import numpy as np
import pandas as pd
import report
base=Path(__file__).resolve().parent
def stats(g):
    return dict(n=len(g),fps=1000/g.ms.mean(),p50=g.ms.median(),p95=g.ms.quantile(.95),p99=g.ms.quantile(.99),worst=g.ms.max(),
                cpuPerFrame=g.cpuMs.mean(),BperFrame=g.B.mean(),medianB=g.B.median(),draw=g.draw.median(),focused=g.focus.mean(),
                gt50=int((g.ms>50).sum()),gt100=int((g.ms>100).sum()),collections=int(g.deltaGC.sum()))
def analyze(tag):
    assert tag.isalnum()
    root=Path('C:/MWPerf22')/tag
    out=base/tag
    out.mkdir(exist_ok=True)
    mode=json.loads((root/'launch.json').read_text())[2]
    notes=(root/'notes.tsv').read_text(encoding='utf-8-sig')
    check=json.loads((root/'verified.json').read_text())
    actions=[s.split('\t') for s in notes.splitlines() if s.startswith('action\t')]
    assert check['isolated'] and check['integrity']=='ok'
    assert 'allocTest 1 4152' in notes and 'FAIL ' not in notes and actions[-1][4]=='exit'
    for n,name,value in [(2,'Login',True),(9,'SevenDaySign',False),(11,'FirstRecharge',False),(12,'Home',True)]:
        assert f'check\t{n}\tcheck {name}\t{value}' in notes
    f=pd.DataFrame(np.fromfile(root/'frames.bin',dtype=report.dt))
    freq,start,tid=struct.unpack('<qqI',(root/'timing.bin').read_bytes()[:20])
    clocks=pd.DataFrame(np.fromfile(root/'timing.bin',offset=20,dtype='i4,i4,i8,i8,u8,i4,i4'))
    clocks.columns='frame active tick cpu cycles total level'.split()
    assert (clocks.frame==f.frame).all() and (f.frame.diff().dropna()==1).all() and (clocks.level==0).all()
    assert freq>0 and clocks.cpu.max()>clocks.cpu.min() and clocks.cycles.max()>clocks.cycles.min()
    f=f.merge(clocks,on='frame')
    f['cmd']=f.step.map({int(r[1]):r[4] for r in actions}).fillna('start')
    f['B']=f.threadBytes.diff()
    f['deltaGC']=f.gc.diff()
    f['cpuMs']=f.cpu.diff()/10000
    f['cycleDelta']=f.cycles.diff()
    f['calls']=f.total.diff()
    f['collectNextMs']=f.collect.shift(-1)/1e6
    f['mainNextMs']=f.main.shift(-1)/1e6
    f['waitNextMs']=f.wait.shift(-1)/1e6
    f['clockMs']=f.tick.diff()*1000/freq
    assert f.B.min()>=0 and len(f)>500
    t=pd.read_csv(root/'thread.csv')
    assert len(t)>0 and (t.tid==tid).all()
    osdata=pd.read_csv(root/'os.csv')
    osdata['tick']=osdata.qpcNs.to_numpy(dtype=float)*freq/1e9
    # Windows Unity Mono Stopwatch starts at a process-local origin. Fit only the constant
    # offset using monotone main-thread CPU counters observed on both timelines.
    anchor=int(osdata.tick.iloc[0])
    ticks=f.tick.to_numpy()
    cpu=f.cpu.to_numpy()
    estimates=[]
    for part in np.array_split(t.to_numpy()[:,0].astype(np.int64),5):
        window=t[t.tick.isin(part)].iloc[::2]
        x=window.tick.to_numpy()-anchor
        c=window.cpu100ns.to_numpy()[:,None]
        def best(ms):
            i=np.searchsorted(ticks,x[:,None]+ms[None,:]*(freq//1000)).clip(1,len(ticks)-1)
            error=np.maximum(cpu[i-1]-c,c-cpu[i]).clip(0).mean(0)
            return int(ms[error.argmin()])
        coarse=best(np.arange(-2000,2001,10))
        estimates.append(best(np.arange(coarse-15,coarse+16)))
    correction=int(np.median(estimates))
    assert max(estimates)-min(estimates)<20,estimates
    for data in (osdata,t):data['tick']=data.tick-anchor+correction*(freq//1000)
    assert abs(osdata.tick.iloc[-1]-f.tick.iloc[-1])<30*freq
    (out/'alignment.json').write_text(json.dumps(dict(qpcOrigin=anchor,offsetMs=correction,segmentsMs=estimates)))
    labels={-1:'BEGIN IMMEDIATE',-2:'COMMIT',-3:'ROLLBACK',-4:'Calibration.Sleep'}
    for line in (root/'map.tsv').read_text(encoding='utf-8-sig').splitlines():
        key,path,line,cls,method=line.split('\t')
        labels[int(key)]=cls+'.'+method
    for line in (root/'events.tsv').read_text().splitlines():
        key,name=line.split('\t')
        labels[int(key)]='Fire '+name
        labels[int(key)+1]='Post '+name
    def read(path):
        assert path.stat().st_size%44==0
        g=pd.DataFrame(np.fromfile(path,dtype='i4,i4,i4,i4,i4,i8,i8,i8'))
        g.columns='frame seq parent depth id start ticks bytes'.split()
        g['method']=g.id.map(labels)
        g['ms']=g.ticks*1000/freq
        assert g.method.notna().all() and g.ms.min()>=0
        return g
    spans=read(root/'spans.bin')
    important=read(root/'important.bin')
    important.to_csv(out/'transactions-and-slow.csv',index=False)
    assert (important.id==-1).any() and (important.id==-2).any()
    data=pd.concat([spans,important]).drop_duplicates('seq').sort_values('seq')
    assert (data.bytes>=0).all()
    groups={k:g for k,g in data.groupby('frame')}
    names=dict(zip(data.seq,data.method))
    def chain(row):
        path=[row.method];parent=row.parent
        while parent in names and len(path)<256:
            path.append(names[parent])
            parent=parents[parent]
        return ' > '.join(reversed(path))
    parents=dict(zip(data.seq,data.parent))
    rows=[]
    context=set()
    for row in f[(f.frame>1)&(f.ms>50)].itertuples():
        first=f.tick.iloc[row.Index-1]
        context.update(range(row.frame-60,row.frame+61))
        sub=groups.get(row.frame,data.iloc[:0])
        thread=t[(t.tick>=first)&(t.tick<row.tick)]
        io=osdata[(osdata.tick>=first-freq*.15)&(osdata.tick<=row.tick+freq*.15)]
        record={k:getattr(row,k) for k in 'frame cmd sec ms clockMs cpuMs cycleDelta B deltaGC collectNextMs mainNextMs waitNextMs draw focus active calls'.split()}
        record.update(captured=len(sub),commitMs=sub[sub.id==-2].ms.sum(),observations=len(thread),
                      threadStates=' '.join((thread.state+'/'+thread.reason).tolist()),
                      diskWindowMs=(io.tick.max()-io.tick.min())*1000/freq,
                      processWrites=io.written.max()-io.written.min(),systemWriteTime=io.writeTime.max()-io.writeTime.min())
        if len(sub):
            # Exclusive only among captured instrumented child methods. Unknown libraries remain inclusive.
            costs=sub.ms-sub.seq.map(sub.groupby('parent').ms.sum()).fillna(0.)
            top=sub.loc[costs.idxmax()]
            record.update(path=chain(top),largestSelfMs=costs.max(),rootMs=sub[sub.depth==0].ms.sum(),
                          events=' '.join(sub[sub.id>=10000].method.unique())[:500])
        rows.append(record)
    spikes=pd.DataFrame(rows)
    spikes.to_csv(out/'long.csv',index=False,float_format='%.5f',encoding='utf-8-sig')
    f[f.frame.isin(context)].to_csv(out/'context.csv',index=False,float_format='%.6f')
    stage=f[(f.step>=14)&(f.step<len(actions)-1)] if mode in ('verify','cross') else f[(f.step>=13)&(f.step<103)]
    assert stage.draw.median()>0 and (stage.active==(stage.cmd!='disable')).all()
    results=dict(tag=tag,mode=mode,tid=tid,frames=len(f),seconds=stage.ms.sum()/1000,
                 main=stats(stage),sampleCostMedianMs=t.costTicks.median()*1000/freq,threadSamples=len(t),
                 transactions=int((important.id==-1).sum()),commits=int((important.id==-2).sum()),rollbacks=int((important.id==-3).sum()),
                 actionsReceived=int(actions[-1][8]),actionsRejected=int(actions[-1][9]))
    pd.DataFrame([dict(step=k,cmd=g.cmd.iloc[0],**stats(g)) for k,g in f.groupby('step')]).to_csv(out/'steps.csv',index=False)
    if mode in ('verify','cross'):
        verify=important[important.id==-4]
        assert len(verify)==1 and verify.ms.iloc[0]>=80
        hit=spikes[spikes.frame==verify.frame.iloc[0]].iloc[0]
        assert 'Calibration.Sleep' in hit.path and hit.ms>=80 and hit.calls==hit.captured
        on=stats(stage[stage.active==1]);off=stats(stage[stage.active==0])
        results.update(on=on,off=off,syntheticMs=verify.ms.iloc[0],detectedFrame=int(hit.frame),syntheticFrameMs=hit.ms)
        assert results['seconds']>=(300 if mode=='verify' else 120) and on['fps']>50 and on['p95']<off['p95']+3 and on['cpuPerFrame']<off['cpuPerFrame']+.5
        assert abs(on['medianB']-off['medianB'])<1024
        assert (stage[stage.active==0].calls==0).all() and stage[stage.active==1].calls.median()>10
    else:
        assert results['seconds']>=1800 and results['actionsReceived']>0 and results['actionsRejected']==0
        assert not (important.id==-4).any()
    results['passed']=True
    results['hashes']=json.loads((root/'hashes.json').read_bytes())
    body=json.dumps(results,indent=2,default=lambda v:v.item())
    (out/'result.json').write_text(body)
    if mode in ('verify','cross'):(base/'approved.json').write_text(body)
    print(body.split('"hashes"')[0])
if __name__=='__main__':analyze(sys.argv[1])
