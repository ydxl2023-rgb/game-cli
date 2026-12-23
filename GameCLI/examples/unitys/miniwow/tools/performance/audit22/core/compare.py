"""Chapter comparison. Only uses completed, hash-staged private test copies."""
from details import *
def scale():
    result=[]
    for tag in ['early','mid','test41','advanced/previous','advanced']:
        d=root/tag
        if not (d/'verified.json').exists():continue
        f,s=read(d)
        a=events(d)
        v=json.loads((d.parent if tag.endswith('previous') else d).joinpath('home.homeentity.village.json').read_bytes())
        assert a.loc[a.step==12,'found'].item()=='True'
        assert a.loc[a.step==11,'found'].item()=='False' and a.loc[a.step==9,'found'].item()=='False'
        draw=f[f.step==13].draw.median()
        assert draw>0
        for step in [13,14,15]:
            g=f[f.step==step]
            assert len(g)>0
            row=dict(tag=d.name,cmd=g.cmd.iloc[0],heroes=len(v['recruit']['heroes']),buildings=len(v['buildings']),dispatch=len(v['explore'].get('dispatches',{})),accepted=a[a.step==15].accepted.item(),rejected=a[a.step==15].rejected.item(),loginMax=f[f.step==3].ms.max(),medianB=g.threadDelta.median(),p95B=g.threadDelta.quantile(.95),**summary(g))
            row.update({k:a.loc[a.step==17,k].item() for k in ('objects','GameObject','components','active','cache','refs')})
            result.append(row)
    df=pd.DataFrame(result)
    df.to_csv(here/'scale.csv',index=False,float_format='%.6f')
    print(df[['tag','cmd','heroes','accepted','rejected','loginMax','medianB','threadDelta','p95','max','fps','wait','gc']].round(2).to_string(index=False))
def verify():
    for tag in ['pages113','trial14','battles41','deal','history41','soak113','early','mid','test41','advanced/previous','advanced','income113','dispatch15','event41','opening','editorPlay']:
        d=root/tag
        if not (d/'verified.json').exists():continue
        check=json.loads((d/'verified.json').read_bytes())
        assert check['isolated'] and check['integrity']=='ok'
        f,s=read(d)
        assert not (f.frame.diff().dropna()!=1).any()
        assert events(d).cmd.iloc[-1]=='exit'
        assert abs(f.ms.sum()/1000-f.sec.iloc[-1])<.001
        info=(d/'notes.tsv').read_text(encoding='utf-8-sig')
        print(tag,len(f),'exceptions',info.count('FAIL '),'long',int(sum(f.iloc[1:].ms>1000)))
if __name__=='__main__': scale();verify()
