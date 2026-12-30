import sys,json,datetime,shutil
from pathlib import Path
sys.path.insert(0,'tools/save-db')
import save_db as db
root=Path('client/Library/GameCLI/Joint4282')
run=root.parent/'Continuous/MW052-R3-113/20261218-100904-685f45d3'
p=run/'checkpoints/00021.json'
sha='7ca1b0071c681e95d7a79cfb157aabdeecdb8f8a103ca5706cc3f7e4698cdf55'
m,r=[json.loads((run/(k+'.json')).read_bytes()) for k in ('protection','restoration')]
assert __debug__ and db.digest(p)==sha and m['nativeValuesStable']
for a,b,c in [('archive','mirror','sha256'),('completeNamespace','completeNamespaceMirror','completeNamespaceSha256'),('typed','typedMirror','typedSha256')]:
    assert db.digest(Path(m[a]))==db.digest(Path(m[b]))==m[c]
assert r['exactNamespace'] and r['exactTyped'] and not r['backupActive'] and r['namespaceHash']==m['completeNamespaceCanonicalSha256']
v=json.loads(json.loads(p.read_bytes())[db.VILLAGE])
a=v['arena']
assert [a[k] for k in ('day','rank','participation','pending')]==[739967,1,7,0] and len(a['periods'])==1
assert datetime.date.today().toordinal()-1>=739977
q=root/'isolated-closeout-arena'
assert not q.exists()
e=db.stage(p,q,sha)
assert (q/(db.VILLAGE+'.json')).read_bytes()==json.loads(p.read_bytes())[db.VILLAGE].encode()
shutil.copyfile(p,root/'original.json')
(root/'source.json').write_text(json.dumps(dict(e,date=str(datetime.date.today()),protected=True,restored=True,changes=[])))
print(a['periods'])
