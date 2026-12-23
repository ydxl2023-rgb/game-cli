from report import *
from collections import defaultdict
import hashlib
def events(folder):
    notes=(folder/'notes.tsv').read_text(encoding='utf-8-sig',errors='replace').splitlines()
    a=[];observed=defaultdict(dict);phase=None
    for line in notes:
        r=line.split('\t')
        if r[0]=='action':
            phase=int(r[1]);a.append(dict(step=phase,time=float(r[2]),frame=int(r[3]),cmd=r[4],focus=r[7],accepted=int(r[8]),rejected=int(r[9])))
        if r[0]=='check':observed[phase]['found']=r[-1]
        if r[0]=='active':observed[phase]['active']=int(r[2])
        if r[0]=='objects':
            observed[phase].update(dict(objects=int(r[2]),components=int(r[3]),ids=int(r[4]),driver=int(r[5])))
            counts={}
            for item in (folder/f'objects{phase}.tsv').read_text(errors='replace').splitlines():
                if item.startswith('COUNT\t'):
                    _,key,n=item.split('\t')
                    counts[key]=int(n)
            for key in 'GameObject Texture2D RenderTexture Mesh Material Shader AudioClip AnimationClip Animator AssetBundle Sprite'.split():
                observed[phase][key]=counts.get('UnityEngine.'+key,0)
        if r[0]=='cache':observed[phase].update(dict(cache=int(r[2]),refs=int(r[3])))
        if line.startswith(('FAIL','tax ','production ','random selected ','no eligible ','popup ','check ','upgrade ','tower ','wallet ','equipped ','dispatch ','hospital ','trial receipt','enhance ','replay ','before ','after ','skip ','filter ','window ','snapshot ')):
            observed[phase]['result']=observed[phase].get('result','')+line.split(' at ')[0]+' / '
    return pd.DataFrame([{**row,**observed[row['step']]} for row in a])
def threads(folder,start,end,n):
    if not (folder/'names.json').exists():return
    names=json.load(open(folder/'names.json'))
    data=pd.read_csv(folder/'threads.csv',names=['sec','tid','user','system'])
    main=data.iloc[0].tid
    data=data[(data.sec>=start)&(data.sec<end)].copy()
    data['cpu']=data.user+data.system
    diff=data.groupby('tid').cpu.agg(lambda s:s.max()-s.min()).sort_values(ascending=False)
    table=diff.to_frame()
    table['name']=[names.get(str(i),'') or ('first OS thread' if i==main else 'unnamed') for i in table.index]
    table['msFrame']=table.cpu*1000/n
    table['cores']=table.cpu/(data.sec.max()-data.sec.min())
    table.to_csv(here/'data'/folder.name/'threads.csv',float_format='%.6f')
def details(folder):
    f,s=analyze(folder)
    out=here/'data'/folder.name
    a=events(folder)
    a.to_csv(out/'actions.csv',index=False)
    names=['objects','components','active','ids','cache','refs','GameObject','Texture2D','Material','AssetBundle','Mesh','AudioClip','Animator','Shader','RenderTexture','Sprite']
    if 'objects' in a:a.dropna(subset=['objects']).to_csv(out/'objects.csv',index=False)
    args,case,scene,pid,launch=json.loads((folder/'launch.json').read_text())
    s['isFG']=s.foreground==pid
    s['cpuCores']=s.cpu.diff()/s.sec.diff()
    if scene=='long' and (a.cmd=='ReturnToLogin').any():
        begin=a[a.cmd=='count'].iloc[0];end=a[a.cmd=='count'].iloc[-2]
        w=f[(f.frame>begin.frame)&(f.frame<=end.frame)]
        t0=begin.time
        # LateUpdate wall time and OS process clock aligned at frame completion, to within exit latency.
        offset=s.sec.max()-f.sec.max()
        periods=a[(a.cmd=='count')&(a.time>=t0)&(a.time<=end.time)]
        minutes=[]
        for i,(p,q) in enumerate(zip(periods.itertuples(),list(periods.itertuples())[1:])):
            g=w[(w.frame>p.frame)&(w.frame<=q.frame)]
            osw=s[(s.sec>=offset+p.time)&(s.sec<offset+q.time)]
            minute=dict(minute=i+1,start=p.time,**summary(g),ws=osw.ws.median(),private=osw.private.median(),db=osw.db.max(),foreground=osw.isFG.mean(),cores=osw.cpuCores.mean(),accepted=q.accepted-p.accepted,rejected=q.rejected-p.rejected)
            minute.update({key:getattr(q,key,np.nan) for key in names})
            minutes.append(minute)
        m=pd.DataFrame(minutes)
        m.rename(columns={'Mesh':'meshObjects'}).to_csv(out/'minutes.csv',index=False,float_format='%.6f')
        slopes=[]
        for item in ['ws','private','mono','monoPeak','heap','used','reserved','db','fps']+names:
            row={'metric':item}
            for label,window in [('all',m),('warm',m.iloc[5:])]:
                x=window.start.to_numpy()/60
                y=window[item].to_numpy(dtype=float)
                row.update({label+'SlopeMin':np.polyfit(x,y,1)[0],label+'First':y[0],label+'Last':y[-1],label+'Min':y.min(),label+'Max':y.max()})
            slopes.append(row)
        pd.DataFrame(slopes).to_csv(out/'slopes.csv',index=False,float_format='%.6f')
        threads(folder,offset+begin.time,offset+end.time,len(w))
        for label,g in [('all',w),('idle',w[w.cmd=='stop']),('move',w[w.cmd.isin(['left','right'])])]:
            (out/(label+'.json')).write_text(pd.DataFrame([summary(g)]).to_json(orient='records'))
    elif scene in ('trial','cycles','pilot'):
        paired=[];previous={}
        for row in a.itertuples():
            if not row.cmd.startswith('check ') or row.cmd in ['check Login','check Home','check FirstRecharge','check SevenDaySign'] and row.step<=12:continue
            if row.cmd not in previous:previous[row.cmd]=row;continue
            other=previous.pop(row.cmd)
            g=f[(f.step>=other.step-1)&(f.step<row.step)]
            opened=g[g.step==other.step-1];closed=g[g.step==row.step-1]
            paired.append(dict(page=row.cmd[6:],opened=other.found=='True',closed=row.found=='False',step=other.step-1,openMax=opened.ms.max(),closeMax=closed.ms.max(),bytes=g.threadDelta.sum(min_count=1),**summary(g)))
        if paired:
            data=pd.DataFrame(paired); data['valid']=data.opened & data.closed
            data.to_csv(out/'cycles.csv',index=False,float_format='%.4f')
            rows=[]
            for page,g in data.groupby('page',sort=False):
                ok=g[g.valid];counts=a[(a.step>g.step.min())&(a.step<=g.step.max()+4)&(a.cmd=='count')]
                entry=dict(page=page,attempts=len(g),opened=int(g.opened.sum()),closed=int(g.closed.sum()),passed=int(g.valid.sum()),openP50=ok.openMax.median(),openP95=ok.openMax.quantile(.95),closeP95=ok.closeMax.quantile(.95),max=ok['max'].max(),avgBytes=ok.bytes.mean(),avgRecorder=ok.alloc.mean(),gc=ok.gc.sum())
                if len(counts)>=2:
                    for k in names:
                        if k in counts:
                            entry[k+'1']=counts[k].iloc[1];entry[k+'N']=counts[k].iloc[-1]
                rows.append(entry)
            pd.DataFrame(rows).to_csv(out/'pages.csv',index=False,float_format='%.3f')
    elif scene in ('base','quick','routes','focus'):
        threads(folder,s.sec.max()-f.sec.max()+a[a.cmd=='check Home'].time.iloc[0],s.sec.max(),len(f[f.step>=a[a.cmd=='check Home'].step.iloc[0]]))
    print(folder.name,len(f),f.frame.diff().max(),s.isFG.mean(),round(s.ws.max(),2),round(s.private.max(),2))
if __name__=='__main__':
    for tag in sys.argv[1:]:details(root/tag)
