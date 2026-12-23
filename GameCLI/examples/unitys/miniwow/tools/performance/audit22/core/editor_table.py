from details import *
import re
folder=root/'editorPlay'
lines=(folder/'notes.tsv').read_text(encoding='utf-8-sig').splitlines()
a=events(folder)
windows=[s for s in lines if s.startswith('window ')]
assert len(windows)==len(a)
f,s=read(folder)
rows=[]
for i,window in enumerate(windows[1:],1):
    g=f[f.step==i]
    if g.empty:continue
    ticks=lambda value:int(re.search('updates=(\\d+)',value).group(1))
    rows.append(dict(step=i,cmd=g.cmd.iloc[0],windowAtEnd=window.split(' updates=')[0],updates=ticks(window)-ticks(windows[i-1]),profiler='profiler=True' in window,**summary(g)))
df=pd.DataFrame(rows)
df.to_csv(here/'data/editorPlay/conditions.csv',index=False,float_format='%.5f')
print(df.loc[df.step>=13,['step','cmd','windowAtEnd','updates','profiler','n','fps','p95','max','draw','focus','alloc','monoPeak','heapPeak','editor','wait']].round(3).to_string(index=False))
print('whole',f.mono.max(),f.heap.max(),f.used.max(),f.reserved.max(),s.ws.max(),s.private.max())
