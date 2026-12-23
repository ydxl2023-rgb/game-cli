"""Finalize resident and movement windows from the same LateUpdate frames as long/analyze.py."""
from pathlib import Path
import report,json,sys,pandas as pd,numpy as np
tag=sys.argv[1]
root=Path('C:/MWB23w')/tag
out=Path(__file__).parent/'long'/tag
f=pd.DataFrame(np.fromfile(root/'frames.bin',dtype=report.dt))
clock=pd.DataFrame(np.fromfile(root/'timing.bin',offset=20,dtype='i4,i4,i8,i8,u8,i4,i4'))
clock.columns='frame active tick cpu cycles total level'.split()
assert (clock.frame==f.frame).all()
f['cpu']=clock.cpu.diff()/10000
f['allocDelta']=f.threadBytes.diff()
f['gcDelta']=f.gc.diff()
for k in ('wait','main','render','loop','present','collect','script'):f[k]=f[k].shift(-1).where(f[k].shift(-1)>=0)/1e6
g=f[f.step.between(13,102)]
assert len(g)==json.loads((out/'result.json').read_bytes())['main']['n']
rows=[]
for label,data in [('all',g),('idle',g[g.step%3==1]),('move',g[g.step%3==2]),('stop',g[g.step%3==0])]:
 rows.append(dict(window=label,n=len(data),seconds=data.ms.sum()/1000,fps=1000/data.ms.mean(),p50=data.ms.median(),p95=data.ms.quantile(.95),p99=data.ms.quantile(.99),max=data.ms.max(),gt50=(data.ms>50).sum(),gt100=(data.ms>100).sum(),gc=data.gcDelta.sum(),draw=data.draw.median(),**{k:data[k].mean() for k in ('cpu','allocDelta','wait','main','render','loop','present','collect','script')}))
result=pd.DataFrame(rows)
result.to_csv(out/'segments.csv',index=False,float_format='%.6f')
print(result.round(3).to_string(index=False))
print(pd.read_csv(out/'minutes.csv')[['visible','foreground','active','keys','refs','pending','components']].nunique())
