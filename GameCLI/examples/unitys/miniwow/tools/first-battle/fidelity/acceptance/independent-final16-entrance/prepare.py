from pathlib import Path
import hashlib,json,shutil,subprocess,zipfile
BASE=Path(__file__).resolve().parent;ROOT=BASE.parents[4]
manifest=ROOT/'tools/first-battle/fidelity/exact/CANDIDATE-native-final16.json'
expected='3c6efa34199ca890f60615f7321dbed5544f2ceba579cd7fe3bc058f41505b71'
assert hashlib.sha256(manifest.read_bytes()).hexdigest()==expected
candidate=json.loads(manifest.read_text(encoding='utf8'));assert len(candidate['files'])==2396
changed=[r['path'] for r in candidate['files'] if not (ROOT/r['path']).is_file() or hashlib.sha256((ROOT/r['path']).read_bytes()).hexdigest()!=r['sha256']]
(BASE/'candidate-before.json').write_text(json.dumps({'files':2396,'sha256':expected,'changed':changed},indent=2)+'\n',encoding='utf8');assert not changed,changed
old=json.loads((manifest.parent/'CANDIDATE-native-final15.json').read_text(encoding='utf8'));old={r['path']:r['sha256'] for r in old['files']}
delta=[r['path'] for r in candidate['files'] if old.get(r['path'])!=r['sha256']]
(BASE/'candidate-delta.json').write_text(json.dumps(delta,indent=2)+'\n',encoding='utf8')
with zipfile.ZipFile(BASE/'frozen-reviewed-sources.zip','w',zipfile.ZIP_DEFLATED) as z:
    z.write(manifest,manifest.relative_to(ROOT).as_posix())
    for path in delta:z.write(ROOT/path,path)
for name in ['IndependentHitAudit.cs','IndependentHitAudit.dll']:
    if not (BASE/name).exists():shutil.copyfile(BASE.parent/'independent-final14-hit-reactions'/name,BASE/name)
record=json.loads((BASE.parent/'independent-final15-skill-labels/compile-observer.json').read_text(encoding='utf8'))
command=[a for a in record['command'] if not a.startswith('/out:') and not a.lower().endswith('.cs')]
command+=['/out:'+str(BASE/'IndependentEntranceAudit16.dll'),str(BASE/'IndependentEntranceAudit16.cs')]
run=subprocess.run(command,cwd=ROOT,capture_output=True,encoding='utf8',errors='replace')
(BASE/'compile-observer.json').write_text(json.dumps({'command':command,'exit':run.returncode,'stdout':run.stdout,'stderr':run.stderr},indent=2)+'\n',encoding='utf8');assert run.returncode==0,run.stdout+run.stderr
print(json.dumps({'frozen':2396,'changed':changed,'delta':len(delta),'compile':'passed'}))
