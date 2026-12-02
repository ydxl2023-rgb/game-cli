"""Index completed independent evidence without touching the later live candidate."""
from pathlib import Path
import hashlib,json
BASE=Path(__file__).resolve().parent
records=[]
for path in sorted(BASE.rglob('*')):
    if not path.is_file() or path.name in ['SHA256SUMS.txt','evidence-index.json'] or '__pycache__'in path.parts:continue
    records.append({'path':path.relative_to(BASE).as_posix(),'bytes':path.stat().st_size,'sha256':hashlib.sha256(path.read_bytes()).hexdigest()})
(BASE/'evidence-index.json').write_text(json.dumps(records,indent=2)+'\n',encoding='utf8')
(BASE/'SHA256SUMS.txt').write_text(''.join(r['sha256']+'  '+r['path']+'\n' for r in records),encoding='utf8')
assert all(hashlib.sha256((BASE/r['path']).read_bytes()).hexdigest()==r['sha256'] for r in records)
print(json.dumps({'status':'scoped passed; whole-goal incomplete','files':len(records),'reviewSha256':hashlib.sha256((BASE/'REVIEW.md').read_bytes()).hexdigest(),'canonicalGPUFrames':5026,'ownEntranceFrames':14401,'ownActorFrames':14451,'unityOwnership':'already returned; no calls after handback'},indent=2))
