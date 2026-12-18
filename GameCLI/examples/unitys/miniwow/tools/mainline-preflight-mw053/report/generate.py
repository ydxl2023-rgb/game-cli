"""Generate the offline delivery from the frozen matrices and sealed evidence."""
import csv,hashlib,json
from pathlib import Path
from datetime import datetime
out=Path(__file__).resolve().parent.parent
base=out.parents[1]
def read(path):return json.loads(path.read_bytes())
def digest(path):
    with path.open("rb") as stream:return hashlib.file_digest(stream,'sha256').hexdigest()
def rows(name):
    with (out/(name+'.csv')).open(encoding='utf-8-sig',newline='') as f:return list(csv.DictReader(f))
def write(name,data):
    with (out/(name+'.csv')).open('w',encoding='utf-8-sig',newline='') as f:
        w=csv.DictWriter(f,fieldnames=list(data[0]))
        w.writeheader()
        w.writerows(data)
summary=read(out/'mechanisms.json')
summary.pop('inputs')
summary['historical']=read(out/'history-check.json')['classification']
summary['rounds']=[]
evidence=[]
for f in sorted(out.glob('R[1-3].json')):
    summary['rounds'].append(dict(round=f.stem,hash=digest(f),files=len(read(f)['files']),start=read(f)['timestamp']))
def add(name,folder,code):
    restore=read(folder/'restoration.json')
    protection=read(folder/'protection.json')
    clips=read(folder/'recordings-000001/video-index.json')
    for first,second,h in [('archive','mirror','sha256'),('typed','typedMirror','typedSha256'),('completeNamespace','completeNamespaceMirror','completeNamespaceSha256')]:
        assert protection[first]!=protection[second] and digest(Path(protection[first]))==digest(Path(protection[second]))==protection[h],(name,h)
    source=read(folder/'source.json')
    assert digest(Path(source['path']))==source['sha256']
    links=[]
    for clip in clips['clips']:
        path=Path(clip['video'])
        links.append(dict(path=path.relative_to(base).as_posix(),hash=clip['sha256'],pts=clip['ptsSha256'],frames=clip.get('frames'),verified=digest(path)==clip['sha256'] and digest(path.with_name('video-timestamps.tsv'))==clip['ptsSha256']))
    evidence.append(dict(case=name,exit=code,seconds=read(folder/'duration.json')['seconds'],
        path=folder.relative_to(base).as_posix(),console=read(folder/'final-console.json')['totalCount'],
        typed=restore['typedHash'],namespace=restore['namespaceHash'],exact=restore['exactTyped'] and restore['exactNamespace'],
        stopped=not restore['editor']['isPlaying'] and not restore['editor']['isPaused'],
        backup=restore['backupActive'],recording=restore['recordingPids'],errors=restore['errors'],mediaErrors=clips['errors'],
        mirrors=protection,protection=restore['protection'],input=read(folder/'source.json'),clips=links))
add('preflight',Path((out/'raw/preflight.log').read_text(encoding='utf-8-sig').splitlines()[0]),0)
for f in sorted((out/'raw').glob('R?-runs.jsonl')):
    for line in f.read_text(encoding='utf8').splitlines():
        row=json.loads(line)
        add(f.name[:2]+'-'+row['case'],base/row['path'],row['exit'])
summary['sessions']=evidence
latest='R2'
summary['productVerification']=latest
assert all(read(out/'R2.json')['files'][p]==h for p,h in read(out/(summary['rounds'][-1]['round']+'.json'))['files'].items() if p.startswith(('client/','config/')))
summary['review']=rows('acceptance')
summary['cli']=sorted(p.name for p in (out/'raw').iterdir() if p.is_file())
summary['ledger']='ROUNDS.md'
summary['final']=read(out/'raw/final.json')
summary['code']=read(out/f'raw/{latest}-code.json')['status']
summary['architecture']=read(out/f'raw/{latest}-architecture.json')['status']
summary['profiles']=[dict(symbols=p['symbols'],issues=p['issues'],statistics=p['statistics']) for p in read(out/f'raw/{latest}-symbols.json')['profiles']]
summary['database']=read(out/'raw/check-final.json')
summary['readback']={k:read(out/f'raw/MW-{k}-after.json')['status'] for k in ['042','050','053','054','078','055','056','059','076','052','057']}
summary['media']=sum(len(e['clips']) for e in evidence)
summary['duration']=sum(e['seconds'] for e in evidence)
summary['auditTime']=datetime.now().astimezone().isoformat()
(out/'validation.json').write_text(json.dumps(summary,ensure_ascii=False,indent=2),encoding='utf8')
write('evidence-reuse',[dict(issue=x['issue'],ticket=x['owner'],category=x['classification'],source=x['evidence'],limit=('最新批准，维持原挂点，允许越界或遮挡' if x['issue']=='Q06-HUD' else x['decision'])) for x in rows('historical-issues')])
write('sessions',[dict(case=e['case'],exit=e['exit'],seconds=round(e['seconds'],2),path=e['path'],clips=len(e['clips']),console=e['console'],exact=e['exact'],stopped=e['stopped'],namespace=e['namespace']) for e in evidence])
names=['chapter-041-114','chapter-001-040','capability-matrix','counters','consumers','historical-issues','frozen-diff','acceptance','sessions','evidence-reuse']
tables={name:rows(name) for name in names}
html=(out/'overview.tpl').read_text(encoding='utf8').replace('@@DATA@@',json.dumps(tables,ensure_ascii=False,separators=(',',':')).replace('<','\\u003c')).replace('@@N@@',str(len(summary['rounds'])))
(out/'index.html').write_text(html,encoding='utf8')
print(summary['media'],summary['duration'],[e['case'] for e in evidence if not e['exact'] or not e['stopped'] or e['backup'] or e['recording'] or e['console'] or e['errors'] or e['mediaErrors'] or not all(c['verified'] for c in e['clips'])])

