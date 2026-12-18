"""Build the public evidence index. Keep detailed field deltas beside protected local evidence only."""
from freeze import root,here,sha,read
from pathlib import Path
import json
def compare(a,b,key=''):
    if a==b and type(a)==type(b): return
    if isinstance(a,dict) and isinstance(b,dict):
        for k in sorted(set(a)|set(b)):
            yield from compare(a.get(k),b.get(k),key+'/'+k)
    elif isinstance(a,list) and isinstance(b,list):
        for i in range(max(len(a),len(b))):
            yield from compare(a[i] if i<len(a) else None,b[i] if i<len(b) else None,key+'/'+str(i))
    else:
        yield dict(field=key,before=a,after=b)
def decode(f):
    data=read(f)
    for k,v in data.items():
        if isinstance(v,str) and v.startswith(('{','[')): data[k]=json.loads(v)
    return data
data=[]
for case in sorted((root/'client/Library/GameCLI/Continuous').glob('MW052-*')):
    run,=case.iterdir()
    end=read(run/'restoration.json')
    assert end['exactTyped'] and end['exactNamespace'] and not any((end['errors'],end['backupActive'],end['recordingPids'],end['editor']['isPlaying'],end['editor']['isPaused']))
    protection=read(run/'protection.json')
    for name,mirror,h in [('archive','mirror','sha256'),('completeNamespace','completeNamespaceMirror','completeNamespaceSha256'),('typed','typedMirror','typedSha256')]:
        a,b=Path(protection[name]),Path(protection[mirror])
        assert a!=b and sha(a)==sha(b)==protection[h]
    assert protection['completeNamespaceCanonicalSha256']==end['namespaceHash']
    idx=run/'recordings-000001/video-index.json'
    assert not read(idx)['errors']
    clips=[]
    for c in read(idx)['clips']:
        f=Path(c['video'])
        assert sha(f)==c['sha256'] and sha(f.with_name('video-timestamps.tsv'))==c['ptsSha256']
        clips.append({k:c[k] for k in ('clip','sha256','ptsSha256','frames','lastPts','size','logical','maxFrameInterval')})
    src=read(run/'source.json')
    prev=Path(src['path'])
    assert sha(prev)==src['sha256']
    rows=[]
    diffs={}
    for line in (run/'transactions.jsonl').read_text(encoding='utf8').splitlines():
        row=json.loads(line)
        f=Path(row['path'])
        assert sha(prev)==row['parent'] and sha(f)==row['sha256']
        diffs[f.name]=list(compare(decode(prev),decode(f)))
        rows.append({k:row[k] for k in ('label','parent','sha256','chapter','newReceipts','goldDelta','chapterTasks','deliveries','count') if k in row})
        prev=f
    target=root/'client/Library/GameCLI/MW052'/(case.name+'-diff.json')
    content=json.dumps(diffs,ensure_ascii=False,indent=2)
    if not target.exists(): target.write_text(content,encoding='utf8')
    assert read(target)==diffs
    actions=[json.loads(x)['result'] for x in (run/'actions.jsonl').read_text(encoding='utf8').splitlines() if 'result' in json.loads(x)]
    data.append(dict(case=case.name,run=run.relative_to(root).as_posix(),seconds=read(run/'duration.json')['seconds'],
        source=Path(src['path']).relative_to(root).as_posix(),sourceSha=src['sha256'],added=([dict(synthetic=True,delta=str(Path(src['path']).with_name('delta.json').relative_to(root)),
        deltaSha=sha(Path(src['path']).with_name('delta.json')))] if case.name.startswith('MW052-R3-') else []),observer=src['observer'],
        checkpoints=rows,localDiff=target.relative_to(root).as_posix(),diffSha=sha(target),
        files={x:sha(run/x) for x in ('actions.jsonl','unity.jsonl','progress.jsonl','transactions.jsonl','restoration.json',
        'protection.json','final-console.json','recordings-000001/video-index.json')},
        mirrors={k:v for k,v in protection.items() if 'sha256' in k.lower()},
        restored={k:v for k,v in end.items() if k!='protection'},errors=read(run/'final-console.json')['totalCount'],
        inputs=sum(x['dispatched'] for x in actions),misses=[x['name'] for x in actions if not x['accepted']],clips=clips))
    print(case.name,len(clips),rows[-1]['label'],data[-1]['errors'],data[-1]['misses'])
(here/'runs.json').write_text(json.dumps(data,ensure_ascii=False,indent=2)+'\n',encoding='utf8')
