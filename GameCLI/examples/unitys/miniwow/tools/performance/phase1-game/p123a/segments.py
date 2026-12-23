import pandas as pd, numpy as np, report,json
from pathlib import Path
base=Path(__file__).parent
root=Path('C:/MWP123a/town1')
dest=base/'long/town1'
f=pd.DataFrame(np.fromfile(root/'frames.bin',dtype=report.dt))
f['allocB']=f.threadBytes.diff()
f['gcCount']=f.gc.diff()
f['waitMs']=f.wait.shift(-1)/1e6
f['mainMs']=f.main.shift(-1)/1e6
g=f[(f.step>=13)&(f.step<103)].copy()
os=pd.read_csv(root/'os.csv')
pid=json.loads((root/'launch.json').read_text())[3]
print('OS foreground samples',sum(os.foreground==pid),len(os))
def row(label,s):
    return dict(segment=label,n=len(s),first=s.frame.iloc[0],last=s.frame.iloc[-1],fps=1000/s.ms.mean(),
                p50=s.ms.median(),p95=s.ms.quantile(.95),p99=s.ms.quantile(.99),max=s.ms.max(),
                over50=(s.ms>50).sum(),over100=(s.ms>100).sum(),B=s.allocB.mean(),gc=s.gcCount.sum(),
                draw=s.draw.median(),wait=s.waitMs.mean(),main=s.mainMs.mean())
runs=[row('all',g)]
for label,s in g.groupby(g.focus.diff().ne(0).cumsum()):runs.append(row('focus'+str(s.focus.iloc[0]),s))
for index,label in enumerate(['count/rest','movement','stop/rest']):
    runs.append(row(label,g[(g.step-13)%3==index]))
pd.DataFrame(runs).to_csv(dest/'segments.csv',index=False,float_format='%.5f')
print(pd.DataFrame(runs).round(3).to_string(index=False)[:1400])
