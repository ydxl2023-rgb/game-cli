"""Pool only preassigned within-scenario pairs which passed focus and rendering checks."""
from pathlib import Path
import sys
import pandas as pd
import analyze

base=Path(__file__).resolve().parent

def reduce(path):
    metrics=pd.read_csv(path)
    pairs=metrics[metrics.included==1]
    result=[]
    scenarios=[]
    for mode in ['sync','async']:
        items=[]
        blocks=[]
        io=[]
        for tag, group in pairs[pairs['mode']==mode].groupby('case'):
            folder=Path('C:/MWB23w')/tag
            frames,_=analyze.report.read(folder)
            samples=pd.read_csv(folder/'sql.csv')
            rounds=pd.read_csv(folder/'rounds.csv')
            first=len(items)
            for r in group.itertuples(index=False):
                sample=samples[samples['round']==r.round]
                factor=1000/rounds.loc[rounds['round']==r.round,'frequency'].iloc[0]
                measures=pd.DataFrame(dict(main=sample.returned-sample.sent,wait=sample.started-sample.sent,
                       begin=sample.began-sample.started,writes=sample.written-sample.began,
                       commit=sample['commit'],tx=sample.done-sample.started,
                       durable=sample.done-sample.sent,notify=sample.delivered-sample.done,
                       apply=sample.published-sample.delivered,publish=sample.published-sample.sent))*factor
                items.append(measures)
                blocks.append(frames[(frames.frame>r.first)&(frames.frame<=r.end)])
                io.append(r.processWrites)
            case_data=pd.concat(items[first:],ignore_index=True)
            case_frames=pd.concat(blocks[first:],ignore_index=True)
            stats=analyze.report.summary(case_frames)
            case_row=dict(case=tag,mode=mode,pairs=len(group),transactions=len(case_data),
                          focus='|'.join(map(str,sorted(set(group.focus)))),front='|'.join(map(str,sorted(set(group.front)))),
                          writesPerSecond=len(case_data)/stats['elapsed'],transfers=group.processWrites.sum(),
                          exitMax=group.exit.max(),monoChange=group.monoChange.median(),
                          **{k:stats[k] for k in 'n elapsed fps p50 p95 p99 max gt50 gt100 gc threadDelta monoPeak'.split()})
            for k in case_data.columns:
                for label,q in [('P50',.5),('P95',.95),('P99',.99),('Max',1)]:
                    case_row[k+label]=case_data[k].quantile(q)
            scenarios.append(case_row)
        if not items:
            raise ValueError("No matched comparisons")
        data=pd.concat(items,ignore_index=True)
        frames=pd.concat(blocks,ignore_index=True)
        summary=analyze.report.summary(frames)
        row=dict(mode=mode,pairs=len(items),transactions=len(data),writesPerSecond=len(data)/summary['elapsed'],
                 processTransfers=sum(io),exitP50=pairs[pairs['mode']==mode].exit.median(),
                 exitMax=pairs[pairs['mode']==mode].exit.max(),
                 **{k:summary[k] for k in 'n elapsed fps p50 p95 p99 max gt50 gt100 gc threadDelta monoPeak'.split()})
        selected=pairs[pairs['mode']==mode]
        row['depthMax']=selected.depthMax.max()
        row['applyFrames']=len(frames)
        row['monoChangeP50']=selected.monoChange.median()
        row['usedChangeP50']=selected.usedChange.median()
        row['reservedChangeP50']=selected.reservedChange.median()
        for k in data.columns:
            for label,q in [('P50',.5),('P95',.95),('P99',.99),('Max',1)]:
                row[k+label]=data[k].quantile(q)
        result.append(row)
    output=pd.DataFrame(result)
    assert output.transactions.nunique()==1
    print(output.T.to_string())
    pd.DataFrame(scenarios).to_csv(base/('cases-'+path.name),index=False,mode='x',float_format='%.6f')
    output.to_csv(base/('pooled-'+path.name),index=False,mode='x',float_format='%.6f')

if __name__=='__main__':
    file=Path(sys.argv[1])
    assert file.name==str(file) and file.name.startswith('metrics-')
    reduce(base/file)
