"""Check final14 freeze and build only an external observation assembly."""
from pathlib import Path
import hashlib
import json
import shutil
import subprocess
import zipfile

HERE=Path(__file__).resolve().parent
ROOT=HERE.parents[4]
manifest=ROOT/'tools/first-battle/fidelity/exact/CANDIDATE-native-final14.json'
expected='f3a3979ac9424ed940eaf046c731e4e3e67cec97b522b5fb39a0be574a47fedf'
assert hashlib.sha256(manifest.read_bytes()).hexdigest()==expected
candidate=json.loads(manifest.read_text(encoding='utf8'))
assert len(candidate['files'])==2124
changed=[r['path'] for r in candidate['files'] if not (ROOT/r['path']).is_file() or hashlib.sha256((ROOT/r['path']).read_bytes()).hexdigest()!=r['sha256']]
(HERE/'candidate-before.json').write_text(json.dumps({'files':2124,'sha256':expected,'changed':changed},indent=2)+'\n',encoding='utf8')
assert not changed,changed
old=json.loads((manifest.parent/'CANDIDATE-native-final13.json').read_text(encoding='utf8'));old={r['path']:r['sha256'] for r in old['files']}
delta=[r['path'] for r in candidate['files'] if old.get(r['path'])!=r['sha256']]
(HERE/'candidate-delta.json').write_text(json.dumps(delta,indent=2)+'\n',encoding='utf8')
with zipfile.ZipFile(HERE/'frozen-reviewed-sources.zip','w',zipfile.ZIP_DEFLATED) as z:
 z.write(manifest,manifest.relative_to(ROOT).as_posix())
 for path in delta:
  if path.startswith('client/') or path.startswith('tools/first-battle/fidelity/hit-source-audit/') or path.startswith('research/code-study/'):
   z.write(ROOT/path,path)
identities=json.loads((ROOT/'tools/first-battle/fidelity/hit-source-audit/binary-identity8.json').read_text(encoding='utf8'))
for row in identities:
 model=row['model'];source=ROOT/f'extracted-resources/assets/data/spines/{model}/{model}.skel.bytes'
 assert hashlib.sha256(source.read_bytes()).hexdigest()==row['sourceSha256']==row['targetSha256']==hashlib.sha256((ROOT/row['target']).read_bytes()).hexdigest()
 dest=HERE/'original-inputs'/model;dest.mkdir(parents=True,exist_ok=True)
 shutil.copyfile(source,dest/(model+'.skel.bytes'))
 shutil.copyfile(source.with_name(model+'.atlas.txt'),dest/(model+'.atlas.txt'))
(HERE/'binary-identity8-independent.json').write_text(json.dumps(identities,indent=2)+'\n',encoding='utf8')
record=json.loads((HERE.parent/'independent-final13-native-numbers/compile-observer.json').read_text(encoding='utf8'))
command=[a for a in record['command'] if not a.startswith('/out:') and not a.lower().endswith('.cs')]
command+=['/reference:D:/Program Files/Unity 2022.3.61f1/Editor/Data/Managed/UnityEngine/UnityEngine.ParticleSystemModule.dll','/out:'+str(HERE/'IndependentHitAudit.dll'),str(HERE/'IndependentHitAudit.cs')]
run=subprocess.run(command,cwd=ROOT,capture_output=True,encoding='utf8',errors='replace')
(HERE/'compile-observer.json').write_text(json.dumps({'command':command,'exit':run.returncode,'stdout':run.stdout,'stderr':run.stderr},indent=2)+'\n',encoding='utf8')
assert run.returncode==0,run.stdout+run.stderr
print(json.dumps({'frozenFiles':2124,'changed':changed,'deltaFiles':len(delta),'binaryIdentities':len(identities),'compile':'passed'}))
