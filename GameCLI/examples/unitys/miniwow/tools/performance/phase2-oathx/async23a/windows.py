from pathlib import Path
import csv,hashlib,json,sys,report
import pandas as pd
root=Path('C:/MWCfg23a')
a=Path(__file__).resolve().parent
def read(tag):
    p=root/tag
    lines=(p/'startup.tsv').read_text().splitlines()
    stats=dict(zip(lines[0].split(),lines[1].split()))
    ev={k:(int(f),int(t)) for k,f,t in [l.split() for l in lines[3:]]}
    delta=lambda i,j:(ev[j][1]-ev[i][1])*1000/int(stats['hz'])
    f,os=report.read(p)
    assert f.frame.diff().dropna().eq(1).all()
    ix=lambda name:ev[name][0]
    assert ev['ready'][1]<=ev['entities'][1]<=ev['systems'][1]<=ev['login'][1] and ix('ready')>0
    assert not int(stats['earlyLogin']) and not int(stats['early'])
    launch=json.loads((p/'launch.json').read_bytes())
    setup=f[f.frame.between(ix('begin'),ix('login'))]
    win=f[f.frame.between(ix('begin'),ix('ready'))]
    span=win.iloc[1:-1]
    assert 'FAIL' not in (p/'notes.tsv').read_text('utf-8-sig')
    return dict(tag=tag,readyFrame=ix('ready'),login=ix('login'),ms=delta('begin','ready'),toLogin=delta('begin','login'),workerMs=delta('workerStart','workerEnd') if ix('copyDone') else 0,
        copy=delta('begin','copyDone') if ix('copyDone') else 0,publish=delta('publishStart','ready') if ix('copyDone') else 0,
        maxFrame=win.ms.max(),maxToLogin=setup.ms.max(),firstMs=win.ms.iloc[0],last=win.ms.iloc[-1],midP95=span.ms.quantile(.95),midMax=span.ms.max(),
        gt50=(win.ms>50).sum(),gt100=(win.ms>100).sum(),gc=win.deltaGC.sum(),focus=win.focus.mean(),osMatches=(os.foreground==launch[3]).sum(),osTotal=len(os),heapPeak=win.heap.max(),usedPeak=win.used.max(),monoPeak=win.mono.max(),draw=span.draw.median(),**stats)
if __name__=='__main__':
    df=pd.DataFrame([read(tag) for tag in sys.argv[1:]])
    print(df[['tag','ms','toLogin','maxFrame','maxToLogin','midP95','midMax','firstMs','last','gt50','gc','heapPeak','focus','osMatches','draw']].round(2).to_string(index=False))
    if 'slowsafe' in sys.argv:df.to_csv(a/'windows.csv',index=False)
