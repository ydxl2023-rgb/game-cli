"""Build a compact index that contains no serialized user or sandbox state."""
import csv,hashlib,json,pathlib
here=pathlib.Path(__file__).resolve().parent
root=pathlib.Path('client/Library/GameCLI/Side81')
def read(p):return json.loads(p.read_bytes())
def digest(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def write(name,data):(here/name).write_text(json.dumps(data,indent=2,ensure_ascii=False)+'\n',encoding='utf8')
verified=read(root/'code.json')
symbols=read(root/'symbols.json')
assert verified['passed'] and all(not t['issues'] for t in symbols['profiles'])
report=dict(code=verified['status'],stats=verified['statistics'],policy=verified['policySha256'],
            rawIssues=read(root/'architecture.json')['issues'],
            profiles=[dict(symbols=t['symbols'],stats=t['statistics'],issues=t['issues']) for t in symbols['profiles']])
write('checks.json',report)
runs=[]
for p in sorted(root.glob('*-process.json'),key=lambda p:p.stat().st_mtime):
    raw=read(p)
    prefix=p.name.split('-')[0]
    run=next((d.parent for d in sorted(root.glob('*/ledger-home.json')) if d.stat().st_mtime>=p.stat().st_mtime),None)
    runs.append(dict(pid=raw['Id'],start=raw['StartTime'],mode=prefix,session=run.name if run else None,record=p.name,hash=digest(p)))
write('restarts.json',runs)
print([(r['pid'],r['mode'],r['session']) for r in runs])
