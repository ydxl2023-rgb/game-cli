import sys,json
from pathlib import Path
sys.path.insert(0,'tools/save-db')
import save_db as db
root=Path('client/Library/GameCLI/Joint4282')
d=root.parent/'MW078/natural/20261215-041259'
p=d/'60644-claimed-natural-preferences.json'
m=json.loads((d/'60644-claimed-origin.json').read_bytes())
r=json.loads((d/'restoration.json').read_bytes())
assert __debug__ and r['exactTyped'] and r['exactNamespace'] and not r['backupActive']
assert m['syntheticFields']==[] and db.digest(p)==m['sha256']=='024ec105ab3aa67ecd77667d3d4c2e766b3f7ab69dc868d2e0f5157cb956dd56'
e=db.stage(p,root/'isolated-closeout-items',m['sha256'])
(root/'items-source.json').write_text(json.dumps(dict(e,origin=m)))
