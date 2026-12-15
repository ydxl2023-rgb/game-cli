from pathlib import Path
import csv,hashlib,json
root=Path(__file__).resolve().parents[3]/'client/Library/GameCLI'
work=root/'MW078'
read=lambda p:json.loads(p.read_bytes())
def sha(p):
    with p.open('rb') as f:return hashlib.file_digest(f,'sha256').hexdigest()
def rel(p):return p.relative_to(root).as_posix()
def emit(name,data):
    with Path(__file__).with_name(name+'.csv').open('w',encoding='utf-8-sig',newline='') as f:
        w=csv.DictWriter(f,fieldnames=list(data[0]));w.writeheader();w.writerows(data)
candidates=[(read(p)['frozenUtc'],p.stem,sha(p)) for p in sorted(work.glob('c[0-3].json'))]
runs=[]
movies=[]
for p in sorted([*work.glob('natural/*/duration.json'),*work.glob('history/*/duration.json')],key=lambda p:p.parent.name):
    d=p.parent
    restore=read(d/'restoration.json')
    assert restore['exactTyped'] and restore['exactNamespace'] and not restore['backupActive'] and not restore['recordingPids']
    assert not restore['editor']['isPlaying'] and not restore['editor']['isPaused']
    natural=d.parent.name=='natural'
    source=read(d/('lineage.json' if natural else 'source.json'))
    inp=Path(source['source' if natural else 'path'])
    assert sha(inp)==source['inputHash' if natural else 'sha256']
    utc=d.name[:8]+'T'+d.name[9:15]
    _,candidate,digest=max(c for c in candidates if c[0].replace('-','').replace(':','')[:15]<=utc)
    if natural:assert digest==source['candidate']
    videos=sorted(d.glob('*-manifest.json'))
    for file in videos:
        item=read(file)
        video=Path(item['source'])/item['video']
        h=next(x['sha256'] for x in item['files'] if x['name']==item['video'])
        assert sha(video)==h
        pts=file.with_name(file.name.replace('-manifest','-pts'))
        movies.append(dict(candidate=candidate,manifest=rel(file),mp4=rel(video),sha256=h,pts=rel(pts) if pts.exists() else '无单独指针索引',timestamps=item['timestampIndex']))
    runs.append(dict(candidate=candidate,run=rel(d),seconds=round(read(p)['seconds'],2),source=rel(inp),inputSha256=sha(inp),cli=rel(d/'unity.jsonl'),failure=rel(d/'failure.json') if (d/'failure.json').exists() else '',clips=len(videos),restoration=rel(d/'restoration.json'),exactTyped=restore['exactTyped'],exactNamespace=restore['exactNamespace'],typed=restore['typedHash'],namespace=restore['namespaceHash'],consoleErrors=read(d/'final-console.json')['totalCount']))
emit('runs',runs)
emit('movies',movies)
print(len(runs),len(movies))
