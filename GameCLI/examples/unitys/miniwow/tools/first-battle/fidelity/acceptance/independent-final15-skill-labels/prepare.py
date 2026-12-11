"""Freeze independent inputs and compile an evidence-only observer; no Assets edits."""
from pathlib import Path
import hashlib,json,shutil,subprocess,zipfile
BASE=Path(__file__).resolve().parent
ROOT=BASE.parents[4]
manifest=ROOT/'tools/first-battle/fidelity/exact/CANDIDATE-native-final15.json'
expected='80c69299076b68685ac6613938b1697ae7998aa7041aa2b648d5b347ee5d71b1'
assert hashlib.sha256(manifest.read_bytes()).hexdigest()==expected
candidate=json.loads(manifest.read_text(encoding='utf8'))
assert len(candidate['files'])==2234
changed=[r['path'] for r in candidate['files'] if not (ROOT/r['path']).is_file() or hashlib.sha256((ROOT/r['path']).read_bytes()).hexdigest()!=r['sha256']]
(BASE/'candidate-before.json').write_text(json.dumps({'files':2234,'sha256':expected,'changed':changed},indent=2)+'\n',encoding='utf8')
assert not changed,changed
old=json.loads((manifest.parent/'CANDIDATE-native-final14.json').read_text(encoding='utf8'));old={r['path']:r['sha256'] for r in old['files']}
delta=[r['path'] for r in candidate['files'] if old.get(r['path'])!=r['sha256']]
(BASE/'candidate-delta.json').write_text(json.dumps(delta,indent=2)+'\n',encoding='utf8')
with zipfile.ZipFile(BASE/'frozen-reviewed-sources.zip','w',zipfile.ZIP_DEFLATED) as z:
    z.write(manifest,manifest.relative_to(ROOT).as_posix())
    for path in delta:z.write(ROOT/path,path)
for name in ['IndependentHitAudit.cs','IndependentHitAudit.dll']:
    if not (BASE/name).exists():shutil.copyfile(BASE.parent/'independent-final14-hit-reactions'/name,BASE/name)
for name in ['IndependentNumberAudit.cs','IndependentNumberAudit.dll']:
    if not (BASE/name).exists():shutil.copyfile(BASE.parent/'independent-final13-native-numbers'/name,BASE/name)
record=json.loads((BASE.parent/'independent-final14-hit-reactions/compile-observer.json').read_text(encoding='utf8'))
command=[a for a in record['command'] if not a.startswith('/out:') and not a.lower().endswith('.cs')]
command+=['/reference:D:/Program Files/Unity 2022.3.61f1/Editor/Data/Managed/UnityEngine/UnityEngine.ScreenCaptureModule.dll','/out:'+str(BASE/'IndependentSkillAudit15b.dll'),str(BASE/'IndependentSkillAudit.cs')]
run=subprocess.run(command,cwd=ROOT,capture_output=True,encoding='utf8',errors='replace')
(BASE/'compile-observer.json').write_text(json.dumps({'command':command,'exit':run.returncode,'stdout':run.stdout,'stderr':run.stderr},indent=2)+'\n',encoding='utf8')
assert run.returncode==0,run.stdout+run.stderr
drift=subprocess.run(['C:/Users/Admin/.cache/codex-runtimes/codex-primary-runtime/dependencies/python/python.exe','skills/oathx/references/development/index_sources.py'],cwd=ROOT.parents[2],capture_output=True,encoding='utf8',errors='replace')
(BASE/'source-drift.json').write_text(json.dumps({'exit':drift.returncode,'stdout':drift.stdout,'stderr':drift.stderr},indent=2)+'\n',encoding='utf8')
print(json.dumps({'frozenFiles':2234,'changed':changed,'delta':len(delta),'observerCompile':run.returncode}))
