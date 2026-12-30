'''Compare entire PostgreSQL rows across acceptance and reconcile with the post-signature audit.'''
import json,hashlib,csv,sys
from pathlib import Path
from collections import Counter
root=Path('client/Library/GameCLI/Joint5357')
here=Path('tools/joint5357')
def load(name):return {r['id']:r for r in json.loads((root/(name+'.json')).read_bytes())}
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
before=load('baseline')
name=sys.argv[1]
after=load(name)
assert set(before)==set(after)
changes={}
for k,row in after.items():
    delta={key for key in row.keys()|before[k].keys() if row.get(key)!=before[k].get(key)}
    if not delta:continue
    assert k in ('MW-053','MW-057') and delta=={'progress_updated_at','status','completion_evidence','progress_notes'},(k,delta)
    old=before[k]
    assert row['status']=='done' and row['progress_notes'].startswith(old['progress_notes'] or '')
    n=len(old['completion_evidence'])
    assert row['completion_evidence'][:n]==old['completion_evidence']
    added=row['completion_evidence'][n:]
    assert added and all(Path(p).is_file() for p in added)
    assert all(after[x]['status']=='done' for x in row['depends_on'])
    changes[k]=dict(status=row['status'],updated=row['progress_updated_at'],definition=row['definition_sha256'],dependencies=row['depends_on'],added={p:sha(Path(p)) for p in added})
if name=='after':
    assert set(changes)=={'MW-053','MW-057'}
    assert after['MW-053']['progress_updated_at']<=after['MW-057']['progress_updated_at']
    validation=json.loads((here/'audit/final/validation.json').read_bytes())
    assert not validation['open057']
    assert validation['definitions']=={k:v['definition_sha256'] for k,v in after.items()}
    matrix=list(csv.DictReader((here/'audit/final/mainline.csv').open(encoding='utf-8-sig')))
    assert len(matrix)==754 and not any(x['pending'] for x in matrix)
result=dict(tickets=len(after),status=Counter(x['status'] for x in after.values()),changes=changes,
            pending={k:x['title'] for k,x in after.items() if x['status']!='done'},
            baseline=sha(root/'baseline.json'),readback=sha(root/(name+'.json')))
print(result['status'],result['pending'])
with (here/('STATUS-'+name+'.json')).open('x',encoding='utf8') as f:json.dump(result,f,indent=2,ensure_ascii=False)
