"""Recheck the isolated process evidence against the two historical commits."""
from pathlib import Path
import datetime, hashlib, json, re, sys
out=Path(__file__).resolve().parent
root=out.parents[2]
ref=root/'client/Library/GameCLI/Continuous/JointArena-R2-guide/20261218-083405-db1d0946'
run=Path(sys.argv[1])
def digest(data):
    return hashlib.sha256(data).hexdigest()
def load(path):
    values=json.loads(path.read_bytes())
    return json.loads(values['home.homeentity.village']),json.loads(values['task.taskcollectionentity.chapterid'])
original=ref/'snapshot-submitted.json'
assert original.read_bytes()==(run/'submitted.json').read_bytes()==(run/'interrupt-before.json').read_bytes()
assert (run/'interrupt-battle.json').read_bytes()==(run/'resume-before.json').read_bytes()
base,task=load(original)
end,_=load(ref/'snapshot-acknowledged.json')
events=(run/'events.txt').read_text().splitlines()
proof={}
for phase,keys in [('interrupt',['before','battle']),('resume',['before','reopened','home']),('verify',['before','home'])]:
    for key in keys:
        path=run/f'{phase}-{key}.json'
        v,t=load(path)
        a=v['arena']
        expected=end if key=='home' or phase=='verify' else base
        assert a==expected['arena'], (phase,key,[k for k in a if a[k]!=expected['arena'][k]])
        items={str(i):v['items'][str(i)] for i in [70008,70041,70042,190003]}
        assert all(base['items'][i]==n for i,n in items.items())
        assert t['tasks']==task['tasks'] and v['receipts']==base['receipts']
        assert len(a['records'])==1 and a['participation']==1
        proof[path.stem]=dict(sha256=digest(path.read_bytes()),pending=a['pending'],items=items,rank=a['rank'],
            points=a['points'],revision=a['revision'],archiveHash=digest(a['records'][0]['archive'].encode()),
            participation=a['participation'],task=next(x for x in t['tasks'] if x['id']==61502),
            receipts=len(v['receipts']))
process=(run/'process.txt').read_text().splitlines()
pids={m[1]:m[2] for line in process if (m:=re.search(r'(\w+) start (\d+)$',line))}
assert len(set(pids.values()))==3
assert any('interrupt killed '+pids['interrupt'] in line for line in process)
for mode in ['resume','verify']:
    assert any(f'{mode} exited {pids[mode]} code 0' in line for line in process)
assert all(any(f" {pids['resume']} resume " in line and line.endswith(' '+key) for line in events) for key in ['Skip','ResultExit','HistoryExit','RankExit'])
raw={name:digest((run/name).read_bytes()) for name in ['interrupt.log','resume.log','verify.log','process.txt','events.txt','submitted.json']}
data=dict(run=str(run),historical=str(ref),process=process,events=events,raw=raw,snapshots=proof)
(out/'evidence.json').write_text(json.dumps(data,indent=2,ensure_ascii=False),encoding='utf8')
print('verified',pids)

