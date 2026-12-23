from pathlib import Path
import numpy as np,pandas as pd,sys,json,csv,math
root=Path('C:/MWPerf22')
here=Path(__file__).parent
names='frame step sec ms focus gc threadBytes mono heap used reserved main render alloc draw batches passes tris verts gfx texture mesh audio anim bundles canvas collect present loop editor behaviours wait canvases script gpu renderMs'.split()
dt=np.dtype(list(zip(names,['i4','i4','f8','f8','i4','i4']+['i8']*28+['f8','f8'])))
def read(folder):
    f=pd.DataFrame(np.fromfile(folder/'frames.bin',dtype=dt))
    steps=['begin']+[line.split('\t')[1] for line in (folder/'steps.tsv').read_text().splitlines()]
    f['cmd']=f.step.map(dict(enumerate(steps)))
    f['threadDelta']=f.threadBytes.diff() if f.threadBytes.max()>0 else np.nan
    for name in 'gpu renderMs alloc draw batches passes tris verts'.split():
        f[name]=f[name].where(f[name]>=0)
        if name in ('gpu','renderMs') and f[name].max()==0:f[name]=np.nan
    f['deltaGC']=f.gc.diff()
    for name in 'main render canvas collect present loop editor behaviours wait canvases script'.split():
        f[name]=f[name].where(f[name]>=0)/1e6
    for name in 'mono heap used reserved gfx texture mesh audio anim bundles'.split():
        f[name]=f[name].where(f[name]>=0)/1048576
    s=pd.read_csv(folder/'system.csv')
    s['ws']/=1048576
    s['private']/=1048576
    return f,s
def summary(g):
    res={'n':len(g),'elapsed':g.ms.sum()/1000,'fps':1000/g.ms.mean(),'p50':g.ms.median(),'p95':g.ms.quantile(.95),'p99':g.ms.quantile(.99),'max':g.ms.max()}
    for lim in [50,100,500,1000]:res['gt'+str(lim)]=(g.ms>lim).sum()
    for k in 'focus main render alloc threadDelta draw batches passes tris verts gfx texture mesh audio canvas collect present loop editor behaviours wait gpu renderMs'.split():res[k]=g[k].mean()
    for k in 'mono heap used reserved'.split():
        res[k]=g[k].iloc[-1];res[k+'Peak']=g[k].max()
    res['gc']=g.deltaGC.sum()
    return res
def analyze(folder):
    f,s=read(folder)
    out=here/'data'/folder.name
    out.mkdir(exist_ok=True,parents=True)
    pd.DataFrame([dict(step=i,cmd=g.cmd.iloc[0],**summary(g)) for i,g in f.groupby('step')]).to_csv(out/'steps.csv',index=False,float_format='%.5f')
    f.loc[(f.ms>50)&(f.frame>1)].to_csv(out/'slow.csv',index=False,float_format='%.5f')
    s.to_csv(out/'system.csv',index=False,float_format='%.4f')
    for src in folder.glob('objects*.tsv'):
        rows=[];counts=[]
        for line in src.read_text(encoding='utf-8-sig',errors='replace').splitlines():
            a=line.split('\t')
            if a[0]=='COUNT':counts.append(a[1:])
            elif len(a)>=4:rows.append([a[0],int(a[1]),int(a[2]),a[3]])
        pd.DataFrame(counts,columns=['type','count']).to_csv(out/(src.stem+'Counts.csv'),index=False)
        if rows:
            tab=pd.DataFrame(rows,columns=['type','id','bytes','name'])
            tab.sort_values('bytes',ascending=False).head(50).to_csv(out/(src.stem+'Top50.csv'),index=False)
            tab.groupby('type').bytes.agg(['count','sum','max']).sort_values('sum',ascending=False).to_csv(out/(src.stem+'Types.csv'))
    return f,s
if __name__=='__main__':
    for arg in sys.argv[1:]:
        f,s=analyze(root/arg)
        print(arg,len(f),s.ws.max(),s.private.max())
        print(f.groupby('step').agg({'cmd':'first','ms':'mean','mono':'last','used':'last','threadDelta':'median','draw':'median','gpu':'mean'}).round(2).tail(15))
