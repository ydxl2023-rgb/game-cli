from pathlib import Path
import report,json,sys,pandas as pd,numpy as np
b=Path(__file__).parent
root=Path('C:/MWP123a')
def read(tag):
    p=root/tag
    notes=(p/'notes.tsv').read_text(encoding='utf-8-sig')
    lines=[s.split('\t') for s in notes.splitlines() if s.startswith('action\t')]
    assert 'FAIL ' not in notes and lines[-1][4]=='exit',tag
    for i,name,val in [(2,'Login',True),(9,'SevenDaySign',False),(11,'FirstRecharge',False),(12,'Home',True)]:
        assert f'check\t{i}\tcheck {name}\t{val}' in notes,(tag,name)
    check=json.loads((p/'verified.json').read_bytes())
    assert check['isolated'] and check['integrity']=='ok'
    f,s=report.read(p)
    assert f.frame.diff().dropna().eq(1).all()
    stage=json.loads((p/'launch.json').read_text())
    for step,g in f.groupby('step'):
        yield dict(tag=tag,scenario=stage[2],step=step,cmd=g.cmd.iloc[0],**report.summary(g))
    if stage[2]=='paired':
        assert int(lines[-1][8])>0 and int(lines[-1][9])==0
        for name,subset in [('town',[14,15,16]),('cold',[1,2,3]),('pages',range(17,24))]:
            g=f[f.step.isin(subset)]
            assert g.draw.median()>0,(tag,name)
            start,end=g.sec.min(),g.sec.max()
            offset=s.sec.max()-f.sec.max()
            start+=offset
            end+=offset
            os=s[(s.sec>=start)&(s.sec<=end)]
            yield dict(tag=tag,scenario=stage[2],step=-1,cmd=name,**report.summary(g),
                       processCpuMs=(os.cpu.iloc[-1]-os.cpu.iloc[0])*1000/(os.sec.iloc[-1]-os.sec.iloc[0])*g.ms.mean()/1000,
                       osForeground=(os.foreground==stage[3]).mean(),peakWS=os.ws.max(),peakPrivate=os.private.max(),collections=g.deltaGC.sum(),accepted=lines[-1][8])
if __name__=='__main__':
    out=b/(sys.argv[1]+'.csv')
    df=pd.DataFrame([r for tag in sys.argv[2:] for r in read(tag)])
    df.to_csv(out,index=False)
    print(df[df.step==-1][['tag','cmd','fps','p95','p99','max','alloc','draw','collections']].round(2).to_string(index=False))
