"""Reconstruct clean scene windows from closed input files."""
from details import *
def matched():
    result=[]
    for name in ['early','mid','test41','advanced/previous','advanced','editorPlay','income113','dispatch15','event41','opening','battles41','deal','history41']:
        folder=root/name
        if not (folder/'frames.bin').exists() or not (folder/'verified.json').exists():continue
        f,s=read(folder)
        a=events(folder)
        for row in a.itertuples():
            g=f[f.step==row.step]
            if g.empty: continue
            result.append(dict(tag=folder.name,step=row.step,cmd=row.cmd,**summary(g),totalMB=g.threadDelta.sum(min_count=1)/1048576,recMB=g.alloc.sum(min_count=1)/1048576))
    pd.DataFrame(result).to_csv(here/'matched.csv',index=False,float_format='%.5f')
def page():
    folder=root/'pages113'
    import sqlite3
    v=json.loads((folder/'home.homeentity.village.json').read_bytes())
    db=sqlite3.connect((folder/'miniwow.db').as_uri()+'?mode=ro',uri=True)
    db.execute('pragma query_only=1')
    r=json.loads(db.execute("select payload from section where name='recruit'").fetchone()[0])
    item=db.execute('select amount from ledger_items where id=81001').fetchone()[0]
    db.close()
    (here/'data/pages113/check.json').write_text(json.dumps({'regularCount':[v['recruit']['regularCount'],r['regularCount']],'81001':[v['items']['81001'],item]},indent=2))
    rows=[]
    for tag in ['pages113','trial14']:
        f,s=read(root/tag)
        data=pd.read_csv(here/'data'/tag/'cycles.csv')
        for page,g in data.groupby('page',sort=False):
            h=g[g.valid].iloc[1:]
            op=f[f.step.isin(h.step)]
            closed=f[f.step.isin(h.step+2)]
            r=op.groupby('step').threadDelta.sum()
            rows.append(dict(tag=tag,page=page,passed=g.valid.sum(),n=len(r),open_ms=h.openMax.median(),p95=h.openMax.quantile(.95),first=g.openMax.iloc[0],openB=r.median(),openFrames=op.groupby('step').size().median(),opBperF=op.threadDelta.mean(),closeBperF=closed.threadDelta.mean(),draw=op.draw.median(),closedDraw=closed.draw.median(),passes=op.passes.median(),canvas=op.canvas.mean(),max=h['max'].max()))
    pd.DataFrame(rows).to_csv(here/'panels.csv',index=False,float_format='%.3f')
if __name__=='__main__':page();matched()
