'''Index actual window captures and reconcile input against captured PTS.'''
import bisect,csv,hashlib,json
from pathlib import Path
root=Path('client/Library/GameCLI/Side81')
here=Path(__file__).resolve().parent
def read(path):return json.loads(path.read_bytes())
def sha(path):
    with path.open('rb') as f:return hashlib.file_digest(f,'sha256').hexdigest()
def write(name,rows):
    with (here/(name+'.csv')).open('w',newline='',encoding='utf-8-sig') as file:
        writer=csv.DictWriter(file,fieldnames=list(rows[0]))
        writer.writeheader()
        writer.writerows(rows)
side=read(Path('research/config-study/tables/tbtaskunlock.json'))
films=[]
hits=[]
ledgers=[]
for file in sorted(root.glob('*/manifest.json')):
    m=read(file)
    if m.get('captureKind')!='window-video':continue
    run=file.parent
    folder=run/'capture'
    assert folder.resolve()==Path(m['source']).resolve()
    hashes={}
    for part in m['files']:
        path=folder/part['name']
        assert path.stat().st_size==part['size'] and sha(path)==part['sha256'],path
        hashes[path.name]=part['sha256']
    v=m['validation']
    pts=[float(x.split()[0]) for x in (folder/m['timestampIndex']).read_text().splitlines() if x.strip()]
    assert v['decodeExit']==0 and v['frames']==v['sourceSamples']==len(pts) and all(a<b for a,b in zip(pts,pts[1:])),run
    start=read(folder/'clock.json')['inputStartUnix']
    count=errors=0
    for click in sorted(run.glob('click-*.json')):
        x=read(click)
        instant=(x.get('stamp',0)-621355968000000000)/10000000-start
        valid=bool(x['accepted'] and x['dispatched'])
        if valid:
            assert 0<=instant<=pts[-1],(click,instant)
            count+=1
        else:errors+=1
        hits.append(dict(run=run.name,request=click.name,ok=valid,elapsed=round(instant,4) if valid else '',frame=bisect.bisect_right(pts,instant)-1 if valid else '',owner=x['request']['owner'],name=x['name'],identity=x['request'].get('identity'),top=x.get('top'),hit=x.get('hit'),handler=x.get('handler'),reason=x.get('reason')))
    for path in sorted(run.glob('ledger-*.json'),key=lambda f:f.stat().st_mtime_ns):
        raw=read(path)
        if not raw.get('task.taskcollectionentity.chapterid'):continue
        t=json.loads(raw['task.taskcollectionentity.chapterid'])
        village=json.loads(raw['home.homeentity.village'])
        tasks={str(x['id']):str(x['progress'])+'/'+str(x['status']) for x in t['tasks']}
        ledgers.append(dict(run=run.name,file=path.name,chapter=t['chapterId'],gold=village['items'].get('70001',0),diamonds=village['items'].get('70008',0),tickets=village['items'].get('190004',0),ore=village['items'].get('76101',0),material=village['items'].get('76110',0),receipts=len(village['receipts']),**{str(i):tasks.get(str(i),'') for i in (rule['TaskId'] for rule in side)},sha256=sha(path)))
    films.append(dict(run=run.name,frames=len(pts),seconds=pts[-1],maxPtsError=v['maximumPtsErrorSeconds'],accepted=count,rejected=errors,video=hashes[m['video']],pts=hashes[m['timestampIndex']]))
write('movies',films)
write('hits',sorted(hits,key=lambda h:(h['run'],h['elapsed'] or 0)))
write('ledger',ledgers)
print(len(films),'captures',len(hits),'requests',len(ledgers),'ledgers')
