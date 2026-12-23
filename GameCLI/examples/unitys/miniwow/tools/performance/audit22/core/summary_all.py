from details import *
from datetime import datetime
def digest(path):
    with path.open('rb') as f: return hashlib.file_digest(f,'sha256').hexdigest()
def metadata(folder):
    args,case,scenario,pid,launch=json.loads((folder/'launch.json').read_text())
    mode=Path(args[0]).parent.name
    a=events(folder)
    f,s=read(folder)
    source=json.loads((folder/'provenance.json').read_text(encoding='utf-8-sig')).get('source_sha256','') if (folder/'provenance.json').exists() else ''
    info=(folder/'notes.tsv').read_text(encoding='utf-8-sig',errors='replace')
    valid=[x for x in info.splitlines() if x.startswith('setup')][0].split('\t')
    chapter='blank'
    if source:
        task=folder/'task.taskcollectionentity.chapterid.json'
        chapter=json.loads(task.read_text(encoding='utf-8-sig')).get('chapterId') if task.exists() else ''
    return dict(tag=folder.name,mode=mode,case=case,chapter=chapter,scene=scenario,started=datetime.fromtimestamp(launch).isoformat(),size=valid[4],quality=valid[5],dev=valid[7],profiler=valid[8],frames=len(f),duration=f.sec.max(),accepted=a.accepted.max(),rejected=a.rejected.max(),fails=info.count('FAIL '),exit=a.cmd.iloc[-1]=='exit',frameGaps=int((f.frame.diff().dropna()!=1).sum()),osFG=(s.foreground==pid).mean(),wsPeak=s.ws.max(),privatePeak=s.private.max(),heapPeak=f.heap.max(),monoPeak=f.mono.max(),worst=f.ms.iloc[1:].max(),source=source,folder=folder.as_posix())
def build():
    base=here/'data'
    meta=[];rows=[];spikes=[];files=[]
    for target in sorted(base.iterdir()):
        tag=target.name
        folder=root/('advanced/previous' if tag=='previous' else tag)
        if not folder.exists():folder=Path('D:/mwperf22')/tag
        if not (folder/'frames.bin').exists():continue
        rec=metadata(folder)
        meta.append(rec)
        for file in folder.iterdir():
            if file.suffix not in ('.csv','.bin','.tsv','.log','.snap','.test') and file.name not in ('verified.json','provenance.json','launch.json','names.json'):continue
            files.append([tag,file.name,file.stat().st_size,digest(file)])
        f,s=read(folder)
        for i,g in f.groupby('step'):
            if i==0:continue
            rows.append(dict(tag=tag,case=rec['case'],chapter=rec['chapter'],step=i,cmd=g.cmd.iloc[0],**summary(g)))
        for row in f[(f.frame>1)&(f.ms>50)].itertuples():
            spikes.append(dict(tag=tag,frame=row.frame,sec=row.sec,step=row.step,cmd=row.cmd,ms=row.ms,level='>1000' if row.ms>1000 else '>500' if row.ms>500 else '>100' if row.ms>100 else '>50',gc=row.deltaGC,main=row.main,gpu=row.gpu,threadB=row.threadDelta))
    for isolated in ['editor113','cycles113']:
        for file in (root/isolated).glob('*'):
            if file.suffix in ('.csv','.bin','.tsv','.log','.snap') or file.name in ('launch.json','provenance.json'):
                files.append([isolated,file.name,file.stat().st_size,digest(file)])
    pd.DataFrame(files,columns=['tag','name','size','sha256']).to_csv(here/'manifest.csv',index=False)
    pd.DataFrame(rows).to_csv(here/'scenes.csv',index=False,float_format='%.5f')
    pd.DataFrame(meta).to_csv(here/'runs.csv',index=False,float_format='%.4f')
    pd.DataFrame(spikes).sort_values('ms',ascending=False).to_csv(here/'spikes.csv',index=False,float_format='%.5f')
if __name__=='__main__':build()
