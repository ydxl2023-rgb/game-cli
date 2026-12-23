"""Read-only evidence reduction. Run from Miniwow with the Phase 1 Python environment."""
from pathlib import Path
import hashlib
import json
import re
import sys
import pandas as pd

here = Path(__file__).resolve().parent
sys.path.insert(0, str(here.parent))
sys.path.insert(0, str(here.parents[3] / 'save-db'))
import report
import save_db

def work(tag):
    assert tag.isalnum() and tag.startswith("sql")
    root = Path('C:/MWB23w')/tag
    take = lambda name: pd.read_csv(root/(name+'.csv'))
    notes = (root/'notes.tsv').read_text(encoding='utf-8-sig')
    assert 'SQL COMPLETE' in notes and 'FAIL' not in notes
    assert re.search(r'home\t\d+\tTrue',notes)
    assert re.search(r'check\t\d+\tcheck Home\tTrue',notes)
    assert re.search(r'setup\t2022.3.61f1\t.*\t1080x1920\t5\t1\tFalse\tFalse',notes)
    assert 'allocTest 1 ' in notes
    assert json.loads((root/'verified.json').read_bytes())['isolated']
    for side in ['before','after']:
        assert json.loads((here.parent/'raw'/(tag+side+'.json')).read_bytes())['match']
    frames, system = report.read(root)
    original, runs, sql, foreground = map(take, ('original','rounds','sql','foreground'))
    assert list(runs.worker) == [c=='A' for c in 'SAASSAASSA']
    assert list(runs['round']) == list(range(1,11))
    assert runs.errors.eq(0).all() and runs.ledgerSize.nunique()==1 and runs.ledgerSize.min()>0
    assert (original.restored>=original.pub).all()
    statements=pd.read_csv(root/'statements.tsv',sep='\t')
    by_id=statements.groupby('id')
    assert by_id.sql.first().eq('BEGIN IMMEDIATE').all() and by_id.sql.last().eq('COMMIT').all()
    assert list(by_id.groups)==list(original.id)
    assert statements.ordinal.eq(by_id.cumcount()+1).all()
    assert (statements[['parameters','prepare','bind','setup','step']]>=0).all().all()
    work_sql=statements[~statements.sql.isin(['BEGIN IMMEDIATE','COMMIT'])]
    writes=work_sql[~work_sql.sql.str.startswith('SELECT ')]
    assert list(writes.groupby('id').size().reindex(original.id,fill_value=0))==list(original.writes)
    assert (sql.groupby('id').entries.nunique()==1).all()
    assert (sql.frame<=sql.pubFrame).all()
    assert runs.seed.nunique() == runs.expected.nunique() == 1
    assert runs.actual.equals(runs.expected)
    assert (original.pub >= original.done).all()
    assert original.tid.nunique() == 1
    assert (original.began >= original.sent).all()
    assert (original.written >= original.began).all()
    assert (original.done >= original.written).all()
    assert original.frame.isin(frames.frame).all()
    assert list(original.id)==list(range(1,len(original)+1))
    assert (runs.frequency==runs.frequency.iloc[0]).all()
    ms = 1000 / runs.frequency.iloc[0]
    fig = dict(case=tag,transactions=len(original),writes=int(original.writes.sum()),
               bytes=int(original.bytes.sum()),full_sha=runs.actual.iloc[0])
    for name,v in dict(candidate=original.candidate[original.candidate>0],
             begin=original.began-original.sent, callback=original.written-original.began,
             sql=original.sql,json=original.json, freeze=original.freeze, commit=original['commit'],
             tx=original.done-original.sent, pub=original.pub-original.sent,
             restored=original.restored-original.sent, prepare=work_sql.prepare,
             bind=work_sql.bind, setup=work_sql.setup, step=work_sql.step).items():
        fig[name+'Ms'] = v.sum()*ms
    fig['sourceRestoredMaxMs']=(original.restored-original.sent).max()*ms
    fig['sourceRestoreOnlyMs']=(original.restored-original.pub).sum()*ms
    fig['sourceMaxStepMs']=work_sql.step.max()*ms
    fig['parameters']=int(work_sql.parameters.sum())
    fig['ledgerSize']=int(runs.ledgerSize.iloc[0])
    fig['sourceCandidateCount']=int((original.candidate>0).sum())
    fig['sourceCommitMax'] = original['commit'].max()*ms
    fig['sourceMaxFrame'] = original.loc[original['commit'].idxmax(),'frame']
    peak=original.loc[original['commit'].idxmax()]
    frame=frames[frames.frame==peak.frame].iloc[0]
    fig.update(sourceMaxCaller=peak.source,sourceMaxId=peak.id,sourceMaxThread=peak.tid,
               sourceMaxFrameMs=frame.ms,sourceMaxStep=frame.cmd,sourceMaxGc=frame.deltaGC,
               sourceMaxCommitStepMs=statements.loc[(statements.id==peak.id)&(statements.sql=='COMMIT'),'step'].iloc[0]*ms)
    fig['commitP99Ms']=original['commit'].quantile(.99)*ms
    fig['submittedToRestoredP50Ms']=(original.restored-original.sent).median()*ms
    fig['submittedToRestoredP95Ms']=(original.restored-original.sent).quantile(.95)*ms
    launch = json.loads((root/'launch.json').read_bytes())
    assert Path(launch[0][0])==Path('D:/mwb23w/S3/Audit.exe')
    operator = launch[3]
    manifests = {}
    for line in (root/'state.tsv').read_text(encoding='utf-8-sig').splitlines():
        index,data=line.split('\t',1)
        manifests.setdefault(int(index),[]).append(data)
    rows=[]
    for run in runs.itertuples(index=False):
        db=root/f'round{run.round}.db'
        assert save_db.describe(db)['isolated']
        assert json.loads(db.with_suffix('.json').read_bytes())['isolated']
        subset = sql[sql['round']==run.round]
        assert list(subset.id)==list(original.id) and subset.tid.nunique()==1
        assert (subset.tid.iloc[0] != original.tid.iloc[0]) == run.worker
        assert (subset.depth == 1).all()
        assert subset.frame.isin(frames.frame).all() and set(subset.tid)=={subset.tid.iloc[0]}
        assert (subset.sent >= subset.published.shift(1,fill_value=0)).all()
        for early,late in [('sent','started'),('started','began'),('began','written'),
                           ('written','done'),('done','delivered'),('delivered','published')]:
            assert (subset[early] <= subset[late]).all()
        f = frames[(frames.frame>run.start)&(frames.frame<=run.end)]
        assert len(f)==run.end-run.start
        fg=foreground[(foreground['round']==run.round)&(foreground.frame>=run.start)]
        assert list(fg.frame)==list(range(run.start,run.end+1))
        assert subset.frame.between(run.start,run.end-1).all()
        assert subset.pubFrame.between(run.start,run.end-1).all()
        pids=sorted(set(fg.foreground))
        visible=int(fg.visible.all())
        summary = report.summary(f)
        row = dict(case=tag,round=run.round,mode='async' if run.worker else 'sync',
                   first=run.start,end=run.end,rendered=run.renderEnd-run.renderStart,
                   foreground='|'.join(map(str,pids)),front=int(operator in pids),visible=int(visible),
                   count=len(subset),depthMax=int(subset.depth.max()),
                   processWrites=run.processWrites,exit=run.exit*ms,
                   tps=len(subset)*1000 / ((subset.published.iloc[-1]-subset.sent.iloc[0])*ms),
                   **{k:summary[k] for k in 'n elapsed fps p50 p95 p99 max gt50 gt100 focus gc threadDelta mono monoPeak heap used reserved'.split()})
        assert f.threadDelta.notna().all() and f.threadDelta.min()>=0
        state=manifests[run.round]
        row['stateHash']=hashlib.sha256('\n'.join(state).encode()).hexdigest()
        row['pageList']='|'.join(x.split('\t')[1] for x in state if x.startswith('page\t') and x.endswith('\tTrue'))
        row['mainBytes']=f.threadDelta.sum()
        row['sampledPIDFrames']=fg.frame.nunique()
        for field in ['mono','used','reserved']:
            row[field+'Change']=f[field].iloc[-1]-frames.loc[frames.frame==run.start,field].iloc[0]
        row['drawMedian']=f.draw.median()
        row['drawActive']=(f.draw>0).sum()
        row['unobservedDraw']=f.draw.isna().sum()
        row['command']=str(f.cmd.iloc[0])
        assert set(f.cmd)=={'sqlReplay'}
        assert int(row['rendered'])>=0
        problems=[]
        for k in ('width','height','pages','cache','bundle','assets','refs'):
            row[k]=str(fg[k].iloc[0])
            if fg[k].nunique()!=1:
                problems.append(k)
        row['pendingMax']=int(fg.pending.max())
        row['systemVisible']=int(system[system.sec>12].visible.min())
        flags=dict(home='UIHome' not in row['pageList'].split('|'),pending=bool(row['pendingMax']),focus=f.focus.nunique()!=1 or fg.focus.nunique()!=1
                   or int(fg.focus.iloc[0])!=int(f.focus.iloc[0]),hidden=visible!=1,
                   size=not (fg.width.eq(1080).all() and fg.height.eq(1920).all()),
                   pid=len(pids)!=1 or 0 in pids,draw=not f.draw.gt(0).all(),render=row['rendered']<len(f)-1)
        problems.extend(k for k,v in flags.items() if v)
        row['valid']=int(not problems)
        row['reject']='|'.join(problems)
        for name,v in dict(main=subset.returned-subset.sent, wait=subset.started-subset.sent,
                           begin=subset.began-subset.started, write=subset.written-subset.began,
                           commit=subset['commit'], tx=subset.done-subset.started,
                           durable=subset.done-subset.sent,notify=subset.delivered-subset.done,
                           apply=subset.published-subset.delivered,
                           pub=subset.published-subset.sent).items():
            values=v*ms
            row[name+'P50']=values.median()
            row[name+'P95']=values.quantile(.95)
            row[name+'Max']=values.max()
        rows.append(row)
    for i in range(0,len(rows),2):
        group=rows[i:i+2]
        different=[k for k in ('foreground','focus','pages','cache','bundle','assets','refs','width','height','stateHash')
                   if group[0][k]!=group[1][k]]
        reasons=[x['reject'] for x in group if x['reject']]+different
        match=not reasons
        for r in group:
            r['matched']=int(match)
            r['pair']=i//2+1
            # Exclude all intervals overlapping the independent historical checkpoint scan.
            scan=tag in ('sqlinn','sqlmeal')
            r['included']=int(match and not scan)
            r['excluded']='|'.join(reasons+(['checkpointScan'] if scan else []))
    with save_db.reader(root/'round1.db') as db:
        fig['claims']=db.execute('SELECT count(*) FROM ledger_receipts').fetchone()[0]
        fig['reports']=db.execute('SELECT count(*) FROM reports').fetchone()[0]
        fig['reportIdMissing']=db.execute('SELECT count(*) FROM village WHERE reportId>0 AND reportId NOT IN (SELECT id FROM reports)').fetchone()[0]
        fig['unclaimed']=db.execute('SELECT count(*) FROM ledger_receipts r LEFT JOIN task t ON t.id=r.id WHERE t.status IS NULL OR t.status!=2').fetchone()[0]
        assert not fig['reportIdMissing']
    fig['conditionsStable']=all(x['valid'] for x in rows)
    fig['pairedCount']=sum(x['matched'] for x in rows)//2
    fig['includedPairs']=sum(x['included'] for x in rows)//2
    return rows,fig

if __name__ == '__main__':
    assert not sys.flags.optimize
    items=[]
    profiles=[]
    for name in sys.argv[1:]:
        rows,fig=work(name)
        items.extend(rows)
        profiles.append(fig)
    result=pd.DataFrame(items)
    print(result[['case','round','mode','count','foreground','focus','matched','mainP50','pubP50','p95','max']].round(3))
    for table,name in [(result,'metrics'),(pd.DataFrame(profiles),'sources')]:
        table.to_csv(here/(name+'-'+sys.argv[1]+'-'+str(len(profiles))+'.csv'),index=False,
                     float_format='%.6f',mode='x')
