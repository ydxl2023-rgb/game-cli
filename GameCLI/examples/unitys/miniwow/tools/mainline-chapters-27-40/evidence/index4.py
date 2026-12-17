"""Index only the isolated fourth-round evidence. Keep historical mainline indexes intact."""
import csv,json,hashlib
from pathlib import Path
out=Path(__file__).resolve().parent
base=out.parents[2]/'client/Library/GameCLI'
folder=base/'MW056'
def read(f):
    return json.loads(f.read_bytes())
def sha(f):
    with f.open('rb') as s:
        return hashlib.file_digest(s,'sha256').hexdigest()
def lines(f):
    return [json.loads(l) for l in f.read_bytes().splitlines()]
report={}
for mode in ('all','architecture'):
    f=folder/('check-1797510537838-'+mode+'.json')
    raw=read(f)
    assert not any(i['severity']=='error' and i['rule']!='OXA_CONDITIONAL' for i in raw['issues'])
    report[mode]=dict(raw=f.name,sha256=sha(f),status=raw['status'],statistics=raw['statistics'],issues=raw['issues'])
symbols=read(folder/'R4/symbols.json')
for profile in symbols['profiles']:
    assert profile['issues']==[] and profile['statistics']==report['architecture']['statistics']
    profile['changes']=[x for x in profile['changes'] if x['file'].startswith('Assets/Scripts/Systems/')]
    assert len(profile['changes'])==9
report['symbols']=symbols
report['evidence']={k:sha(folder/'R4'/k) for k in ['symbols.json','compile-final.json','console-final.json','build-final.log','presentation.log','drift.txt','checks-final.log','final-editor.json','final-console.json']}
(out/'R4-checks.json').write_text(json.dumps(report,indent=2,ensure_ascii=False)+'\n',encoding='utf8')
entries=[]
for run in sorted((base/'Continuous').glob('MW056-SideR4-*/*')):
    case=run.parent.name
    task=case.split('-')[-1]
    assert (run/'completed.json').exists()
    protect=read(run/'protection.json')
    for key,mirror,checksum in [('typed','typedMirror','typedSha256'),('archive','mirror','sha256'),
                                 ('completeNamespace','completeNamespaceMirror','completeNamespaceSha256')]:
        assert sha(Path(protect[key]))==sha(Path(protect[mirror]))==protect[checksum]
    restored=read(run/'restoration.json')
    assert restored['exactTyped'] and restored['exactNamespace'] and not restored['backupActive']
    assert not restored['recordingPids'] and not restored.get('errors')
    assert not any(restored['editor'][k] for k in ['isPlaying','isPaused','isPlayingOrWillChangePlaymode'])
    assert not read(run/'final-console.json')['totalCount']
    src=read(run/'source.json')
    parent=src['sha256']
    assert sha(Path(src['path']))==parent
    tx=lines(run/'transactions.jsonl')
    assert tx[-1]['label']=='displayed-'+task
    for e in tx:
        assert e['parent']==parent and e['sha256']==sha(Path(e['path']))
        assert e['receipts']==tx[0]['receipts'] and int(task) not in e['receipts']
        parent=e['sha256']
    clip,=run.glob('recordings-*/clip-*/sealed.json')
    m=read(clip)
    assert sha(Path(m['video']))==m['sha256']
    assert sha(Path(m['video']).with_name('video-timestamps.tsv'))==m['ptsSha256']
    clicks=[a['result']['name'] for a in lines(run/'actions.jsonl') if a.get('result',{}).get('dispatched')]
    assert 'ReceiveClick' not in clicks
    entries.append(dict(task=task,case=case,run=run.name,source=src['sha256'],last=parent,receiptsUnchanged=len(e['receipts']),
                        seconds=round(read(run/'duration.json')['seconds'],3),dispatched=len(clicks),checkpoints=len(tx),
                        frames=m['frames'],mp4=m['sha256'],pts=m['ptsSha256'],restore=sha(run/'restoration.json'),exact=True))
assert len(entries)==9
with (out/'R4.csv').open('w',encoding='utf-8-sig',newline='') as f:
    w=csv.DictWriter(f,fieldnames=entries[0],lineterminator='\n')
    w.writeheader()
    w.writerows(entries)
print(len(entries),{k:sum(e[k] for e in entries) for k in ('seconds','dispatched','checkpoints','frames')})
