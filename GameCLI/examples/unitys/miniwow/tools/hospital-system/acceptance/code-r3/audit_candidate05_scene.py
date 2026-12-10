"""Read-only record/ownership audit against actual Git HEAD Scene bytes."""
import difflib
import hashlib
import json
from pathlib import Path
import re
import subprocess

ROOT=Path(__file__).resolve().parents[4]
OUT=Path(__file__).resolve().parent
path=ROOT/'client/Assets/Scenes/Home.unity'
old=subprocess.check_output(['git','show','HEAD:GameCLI/examples/unitys/miniwow/client/Assets/Scenes/Home.unity'],cwd=ROOT)
new=path.read_bytes()
def records(raw):
    text=raw.decode('utf8').replace('\r\n','\n')
    return {m.group(2):dict(kind=int(m.group(1)),text=m.group(0))
            for m in re.finditer(r'^--- !u!(\d+) &(-?\d+)[^\n]*\n.*?(?=^--- !u!|\Z)',text,re.M|re.S)}
before=records(old)
after=records(new)
changed=[key for key in before.keys() & after.keys() if before[key] != after[key]]
assert set(changed)=={'1998943123','587668655'}
assert not before.keys()-after.keys()
diffs=[]
for key in sorted(changed):
    diff=list(difflib.unified_diff(before[key]['text'].splitlines(True),after[key]['text'].splitlines(True)))
    added=[line[1:].rstrip('\n') for line in diff if line.startswith('+') and not line.startswith('+++')]
    removed=[line for line in diff if line.startswith('-') and not line.startswith('---')]
    assert not removed
    if key=='1998943123':
        assert added==['  hospitalWaitPoint: {fileID: 818802503}',
                       '  hospitalHealingPoint: {fileID: 1111807680}',
                       '  hospitalInHealingPoint: {fileID: 1290337783}',
                       '  hospitalView: {fileID: 1024284038}']
    else:
        assert added==['  - {fileID: 1024284037}']
    diffs.append(dict(fileId=int(key),diff=''.join(diff)))
new_ids=after.keys()-before.keys()
go_ids={key for key in new_ids if after[key]['kind']==1}
transform_by_go={}
for key in new_ids:
    rec=after[key]
    if rec['kind']==1:
        continue
    owner=re.search(r'^  m_GameObject: \{fileID: (\d+)\}',rec['text'],re.M)
    assert owner and owner.group(1) in go_ids, key
    if rec['kind'] in (4,224):
        transform_by_go[owner.group(1)]=key
for go in go_ids:
    transform=transform_by_go[go]
    visited=set()
    while transform!='1024284037':
        assert transform not in visited
        visited.add(transform)
        transform=re.search(r'^  m_Father: \{fileID: (\d+)\}',after[transform]['text'],re.M).group(1)
        assert transform in new_ids, (go,transform)
result=dict(status='passed',headSceneSha256=hashlib.sha256(old).hexdigest(),
            currentSceneSha256=hashlib.sha256(new).hexdigest(),oldRecords=len(before),currentRecords=len(after),
            existingRecordsUnchanged=len(before)-len(changed),changedExistingRecords=diffs,
            removedRecords=0,newRecords=len(new_ids),newGameObjects=len(go_ids),
            allNewRecordsOwnedByHospitalPresentation=True,
            limits='No candidate04 full Scene byte copy exists. This compares actual current Scene to actual HEAD records, not a reconstructed candidate04. Internal native reserialization differences from04 are not fully byte-diffed.')
(OUT/'candidate05-scene-scope.json').write_text(json.dumps(result,ensure_ascii=False,indent=2),encoding='utf8')
print(json.dumps({k:v for k,v in result.items() if k!='changedExistingRecords'}))
