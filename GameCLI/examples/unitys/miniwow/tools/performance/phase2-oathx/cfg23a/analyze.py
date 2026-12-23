"""Read-only analysis of config samples. No game runtime or databases used."""
from pathlib import Path
import json,sys,statistics,struct,csv,hashlib
from collections import Counter
import pandas as pd
import numpy as np
import report
q=Path(__file__).resolve().parent
root=Path('C:/MWCfg23a')
inputs=pd.read_csv(q/'inputs.csv').set_index('table')
def read(tag,p):
    launch=json.loads((p/'launch.json').read_bytes())
    log=(p/'notes.tsv').read_text(encoding='utf-8-sig')
    assert 'FAIL' not in log and 'check Login\tTrue' in log and 'check Home\tTrue' in log
    assert '1080x1920\t5\t1\tFalse\tFalse' in log
    assert json.loads((p/'verified.json').read_bytes())['integrity']=='ok'
    assert json.loads((p/'provenance.json').read_bytes())['source_sha256']=='7ca1b0071c681e95d7a79cfb157aabdeecdb8f8a103ca5706cc3f7e4698cdf55'
    sample=(p/'config.tsv').read_text().splitlines()
    calls,frame,done,n,t,hz,cost,it=map(int,sample[1].split())
    assert calls==done==1 and n==len(sample)-3
    points=np.array([list(map(int,row.split())) for row in sample[3:]],dtype=np.int64)
    assert np.all(points[:,0]==np.arange(n))
    delta=np.diff(points[:,1:],axis=0)
    assert (delta>=0).all()
    f,os=report.read(p)
    assert f.frame.diff().dropna().eq(1).all()
    rec=f[f.frame==frame].iloc[0]
    scenario='restart' if launch[1]=='restart' else 'fresh'
    mode='alloc' if tag.startswith('alloc') else 'timing' if tag.startswith('timing') else 'outer'
    us=1000000/hz
    row=dict(tag=tag,scenario=scenario,mode=mode,frame=frame,frame_ms=rec.ms,ms=delta[:,0].sum()*us/1000,
             B=delta[:,1].sum() if mode=='alloc' else None,gc=delta[:,2].sum(),frame_gc=rec.deltaGC,
             stamp_ns=cost*us*1000/it,focus=rec.focus,OSfront=int((os.foreground==launch[3]).sum()),OSsamples=len(os),
             login_steps=hashlib.sha256((p/'steps.tsv').read_bytes()).hexdigest(),setup_ms=delta[0,0]*us/1000 if t else None)
    if not t:
        assert mode=='outer' and n==2
        return row,[]
    names=pd.read_csv(p/'tables.tsv',sep='\t')
    assert t==len(names)==len(inputs) and names.name.is_unique and set(names.name)==set(inputs.index)
    assert all(names['size'].values==inputs.loc[names.name,'bytes'].values)
    row['order']=hashlib.sha256((p/'tables.tsv').read_bytes()).hexdigest()
    assert n==3+t*8
    labels=['type','asset_bytes','utf8','deserialize','lookup','get_data','validate','assign']
    data=[]
    for i,name in enumerate(names.name):
        section=delta[1+i*8:9+i*8]
        item=dict(tag=tag,mode=mode,scenario=scenario,ordinal=i+1,table=name,ms=section[:,0].sum()*us/1000,
                  B=section[:,1].sum() if mode=='alloc' else None,gc=section[:,2].sum())
        for label,(ticks,size,gcs) in zip(labels,section):
            item[label+'_ms']=ticks*us/1000
            item[label+'_B']=size if mode=='alloc' else None
            item[label+'_gc']=gcs
        data.append(item)
    for key,j in [('setup',0),('return',-1)]:
        row[key+'_ms']=delta[j,0]*us/1000
        row[key+'_B']=delta[j,1] if mode=='alloc' else None
        row[key+'_gc']=delta[j,2]
    for k in labels:
        for suffix in ['_ms','_gc','_B']:
            row[k+suffix]=sum(x[k+suffix] for x in data) if mode=='alloc' or suffix!='_B' else None
    return row,data
def analyze(out):
    headers=[];alltables=[]
    for mode in ('outer','timing','alloc'):
        for i in range(1,4):
            tag=mode+str(i)
            if tag=='outer1':tag='outer1b'
            for p in ([root/tag/'previous',root/tag] if mode=='timing' else [root/tag]):
                row,details=read(tag,p)
                headers.append(row)
                alltables.extend(details)
    df=pd.DataFrame(headers)
    assert df.login_steps.nunique()==1 and df.order.nunique()==1
    details=pd.DataFrame(alltables)
    g=details.groupby(['mode','scenario','table'])
    agg=g.median(numeric_only=True)
    total=df.groupby(['mode','scenario']).median(numeric_only=True)
    out.mkdir()
    for name,tab in [('runs',df),('details',details),('median',total.reset_index())]:
        tab.to_csv(out/(name+'.csv'),index=False)
    rank=inputs.join(agg.loc['timing','fresh'][['ordinal','ms','gc','deserialize_ms','asset_bytes_ms','utf8_ms']])
    rank=rank.join(agg.loc['alloc','fresh'][['B','deserialize_B','asset_bytes_B','utf8_B']]).join(agg.loc['timing','restart'][['ms']].rename(columns={'ms':'restart_ms'}))
    rank.sort_values('ms',ascending=False).to_csv(out/'tables.csv')
    print(df[['tag','scenario','frame','frame_ms','ms','B','gc','focus','OSfront','OSsamples']].round(2).to_string(index=False))
if __name__=='__main__':analyze(q/sys.argv[1])
