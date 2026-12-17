"""Summarize restored MW-056 sessions. Does not launch Unity."""
import csv, json, hashlib
from pathlib import Path

here = Path(__file__).resolve().parent
base = here.parents[2]/'client/Library/GameCLI/Continuous'
def read(path):
    return json.loads(path.read_bytes())
def lines(path):
    return [json.loads(row) for row in path.read_bytes().splitlines()] if path.exists() else []
def digest(path):
    with Path(path).open('rb') as stream:
        return hashlib.file_digest(stream,'sha256').hexdigest()
def write(name, rows):
    with (here/name).open('w',encoding='utf-8-sig',newline='') as out:
        csv.writer(out,lineterminator='\n').writerows(rows)

sessions=[['case','run','elapsed','dispatchedPointers','checkpoints','lastLabel','lastSHA256','sourceSHA256','clips','exactRestore','consoleErrors','finished']]
events=[['case','index','utc','label','chapter','receiptCount','newIDs','newFixedStages','cleared','towerPending','parent','sha256']]
videos=[['case','clip','videoSHA256','ptsSHA256','origin','size','seal']]
for run in sorted(base.glob('MW056-*/*')):
    if not (run/'duration.json').is_file():
        continue
    name=run.parent.name
    protected=read(run/'protection.json')
    for key,mirror,sha in [('typed','typedMirror','typedSha256'),('archive','mirror','sha256'),
                           ('completeNamespace','completeNamespaceMirror','completeNamespaceSha256')]:
        assert digest(protected[key])==digest(protected[mirror])==protected[sha]
    restored=read(run/'restoration.json')
    assert restored['exactTyped'] and restored['exactNamespace'] and not restored['backupActive']
    assert not restored['recordingPids'] and not restored.get('errors')
    assert not any(restored['editor'][k] for k in ('isPlaying','isPaused','isPlayingOrWillChangePlaymode'))
    src=read(run/'source.json')
    parent=src['sha256']
    assert digest(src['path'])==parent
    tx=lines(run/'transactions.jsonl')
    for index,t in enumerate(tx,1):
        assert t['parent']==parent and digest(t['path'])==t['sha256']
        prev=tx[index-2] if index>1 else t
        delta=lambda k:' '.join(map(str,sorted(set(t[k])-set(prev[k]))))
        events.append([name,index,t['utc'],t['label'],t['chapter'],len(t['receipts']),delta('receipts'),delta('passed'),
                       t['cleared'],t['pending'],parent,t['sha256']])
        parent=t['sha256']
    clips=[*run.glob('recordings-*/clip-*/sealed.json'),*run.glob('recordings-*/clip-*/recovered.json')]
    for p in sorted(clips):
        m=read(p)
        assert digest(m['video'])==m['sha256']
        assert digest(Path(m['video']).with_name('video-timestamps.tsv'))==m['ptsSha256']
        videos.append([name,p.parent.name,m['sha256'],m['ptsSha256'],m['origin'],m['size'],p.stem])
    count=sum(bool(row.get('result',{}).get('dispatched')) for row in lines(run/'actions.jsonl'))
    sessions.append([name,run.name,round(read(run/'duration.json')['seconds'],2),count,len(tx),tx[-1]['label'] if tx else '',
                     parent,src['sha256'],len(clips),True,read(run/'final-console.json')['totalCount'],(run/'completed.json').exists()])
write('sessions.csv',sessions)
write('events.csv',events)
write('clips.csv',videos)
print('Restored sessions',len(sessions)-1,'transactions',len(events)-1,'clips incl manual',len(videos)-1)
