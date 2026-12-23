from pathlib import Path
import sys,report,json
import numpy as np,pandas as pd
base=Path(__file__).parent
tag=sys.argv[1]
root=Path('C:/MWB23w')/tag
dest=base/'long'/tag
f=pd.DataFrame(np.fromfile(root/'frames.bin',dtype=report.dt))
f['delta']=f.threadBytes.diff()
f['collections']=f.gc.diff()
g=f[(f.step>=13)&(f.step<103)].copy()
data=pd.read_csv(root/'os.csv')
# Align the last observation to the last frame. Process teardown affects minute samples slightly.
data['gameSec']=data.sec-data.sec.max()+f.sec.max()
data=data[(data.gameSec>=g.sec.min())&(data.gameSec<=g.sec.max())].copy()
mb=1048576
rows=[]
notes=[s.split('\t') for s in (root/'notes.tsv').read_text(encoding='utf-8-sig').splitlines()]
for minute in range(30):
    step=13+minute*3
    period=g[g.step.between(step,step+2)]
    assert len(period)>0
    os=data[data.gameSec.between(period.sec.min(),period.sec.max())]
    point={r[0]:r[2:] for r in notes if len(r)>2 and r[1]==str(step)}
    obj=[r.split('\t') for r in (root/f'objects{step}.tsv').read_text().splitlines() if r.startswith('COUNT\tUnityEngine.AssetBundle\t')]
    rows.append(dict(minute=minute+1,frames=len(period),p95=period.ms.quantile(.95),p99=period.ms.quantile(.99),
                     peak=period.ms.max(),meanB=period.delta.mean(),collections=period.collections.sum(),
                     monoMiB=period.mono.median()/mb,monoMin=period.mono.min()/mb,heapMiB=period.heap.median()/mb,
                     unityMiB=period.used.median()/mb,reservedMiB=period.reserved.median()/mb,
                     privateMiB=os.private.median()/mb,wsMiB=os.ws.median()/mb,objects=point['objects'][0],
                     components=point['objects'][1],active=point['active'][0],keys=point['cache'][0],refs=point['cache'][1],
                     bundles=obj[0][2] if obj else 0,foreground=(os.foreground==json.loads((root/'launch.json').read_text())[3]).mean(),visible=os.visible.mean(),focus=period.focus.mean(),pending=point['pending'][0],draw=period.draw.median(),gpu=period.gpu[period.gpu>0].median()))
m=pd.DataFrame(rows)
m.to_csv(dest/'minutes.csv',index=False)
commands=pd.DataFrame(np.fromfile(root/'commands.bin',dtype='i4,i4,i4'))
commands.columns=['frame','kind','variableBytes']
commands=commands[commands.frame.between(g.frame.min(),g.frame.max())]
commands.groupby('kind').variableBytes.agg(['size','sum','max']).to_csv(dest/'commands.csv')
tx=pd.read_csv(dest/'transactions-and-slow.csv')
tx=tx[tx.frame.between(g.frame.min(),g.frame.max())]
tx[tx.id<0].groupby('method').ms.agg(['size','sum','median','max',lambda a:a.quantile(.95)]).to_csv(dest/'boundaries.csv')
beg=tx[tx.id==-1]
end=tx[tx.id.isin([-2,-3])]
assert len(beg)==len(end)
freq=int.from_bytes((root/'timing.bin').read_bytes()[:8],'little')
elapsed=(end.start.values+end.ticks.values-beg.start.values)*1000/freq
assert (elapsed>=0).all()
pd.DataFrame(dict(frame=beg.frame.values,transactionMs=elapsed,endMs=end.ms.values)).to_csv(dest/'sql.csv',index=False)
print(m.iloc[[0,-1]].to_string(index=False))
print('slopes MiB/min', {k:round(np.polyfit(m.minute[5:],m[k][5:],1)[0],4) for k in ['privateMiB','wsMiB','monoMin','heapMiB','unityMiB']})
print('transaction ms',np.percentile(elapsed,[50,95,99,100]),'DML',commands[commands.kind>0].variableBytes.agg(['size','sum']))
