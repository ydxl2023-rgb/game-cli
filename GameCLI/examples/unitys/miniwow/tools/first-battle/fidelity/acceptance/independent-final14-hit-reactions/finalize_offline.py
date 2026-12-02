"""Retain source correction inputs and index the completed independent evidence."""
from pathlib import Path
import hashlib
import json
import zipfile

BASE=Path(__file__).resolve().parent
ROOT=BASE.parents[4]
source_root=ROOT/'research/code-study/managed/decompiled/HotUpdate'
paths=['Battle/BattleGroupBossEntity.cs','Battle/BattleMonsterEntity.cs','Battle/BattleCharacterEntity.cs','Battle/BattleEntity.cs','Dungeon/GroupBattleController.cs']
with zipfile.ZipFile(BASE/'boss-source/original-reviewed-methods.zip','w',zipfile.ZIP_DEFLATED) as z:
    for path in paths:
        z.write(source_root/path, path)
records=[]
for path in sorted(BASE.rglob('*')):
    if not path.is_file() or path.name in ['SHA256SUMS.txt','evidence-index.json']:
        continue
    # No cache can substitute for evidence. Actual inputs, tools, raw and derived outputs are included.
    if '__pycache__' in path.parts:
        continue
    records.append({'path':path.relative_to(BASE).as_posix(),'bytes':path.stat().st_size,'sha256':hashlib.sha256(path.read_bytes()).hexdigest()})
(BASE/'evidence-index.json').write_text(json.dumps(records,indent=2)+'\n',encoding='utf8')
(BASE/'SHA256SUMS.txt').write_text(''.join(r['sha256']+'  '+r['path']+'\n' for r in records),encoding='utf8')
print(json.dumps({'files':len(records),'reviewSha256':hashlib.sha256((BASE/'REVIEW.md').read_bytes()).hexdigest(),'rawGPUFrames':2303,'ownActorFrames':6575,'status':'FAILED: Boss death branch'},indent=2))
