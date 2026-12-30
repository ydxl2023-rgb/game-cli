from pathlib import Path
import sys,json,datetime
sys.path.insert(0,'tools/save-db')
import save_db as db
root=Path('client/Library/GameCLI/Joint3740')
def source(path,sha):
    proof=json.loads((path.parents[1]/'restoration.json').read_bytes())
    assert proof['exactNamespace'] and proof['exactTyped'] and not proof['backupActive']
    assert db.digest(path)==sha
    return json.loads(json.loads(path.read_bytes())[db.VILLAGE])
p=Path('client/Library/GameCLI/Continuous/MW052-R3-113/20261218-100904-685f45d3/checkpoints/00021.json')
arena=source(p,'7ca1b0071c681e95d7a79cfb157aabdeecdb8f8a103ca5706cc3f7e4698cdf55')['arena']
today=datetime.date.today()
assert arena['day']//7<(today.toordinal()-1)//7 and arena['pending']==0
print(dict(path=str(p),sha=db.digest(p),date=str(datetime.date.fromordinal(arena['day']+1)),**{k:arena[k] for k in ('rank','participation','day','pending','periods')}))
if sys.argv[1]=='arena':sys.exit()
r=json.loads(Path('tools/mainline-final-prerequisites/runs.json').read_bytes())[-1]
p=Path(r['run'])/'checkpoints/00007.json'
sha=r['checkpoints'][6]['sha256']
v=source(p,sha)
e=db.stage(p,root/'isolated-closeout-daily',sha)
q=root/'isolated-closeout-daily/home.homeentity.village.json'
raw=q.read_bytes()
assert v==json.loads(raw)
a=v['daily']['day']
b=(today-datetime.date(1970,1,1)).days
v['daily']['day']=b
edited=raw.replace(f'"daily":{{"day":{a},'.encode(),f'"daily":{{"day":{b},'.encode())
assert json.loads(edited)==v
(root/'daily-original.json').write_bytes(raw)
q.write_bytes(edited)
e.update(changes={'daily.day':[a,b]},after=db.digest(q))
(root/'daily-source.json').write_text(json.dumps(e))
print(v['daily'],v['items']['20005'])
