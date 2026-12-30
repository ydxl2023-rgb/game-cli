'''Additional isolated copy for original equipment recommendation.'''
import json,sys
from pathlib import Path
sys.path.insert(0,'tools/save-db')
import save_db as db
root=Path('client/Library/GameCLI/Joint5357')
info=json.loads((root/'legacy.json').read_bytes())
src=Path(info['path'])
assert db.digest(src)==info['source_sha256']=='7ca1b0071c681e95d7a79cfb157aabdeecdb8f8a103ca5706cc3f7e4698cdf55'
raw=json.loads(src.read_bytes())
v=json.loads(raw[db.VILLAGE])
supplies={'76059':24,'76066':10}
for k,n in supplies.items():v['items'][k]=v['items'].get(k,0)+n
raw[db.VILLAGE]=json.dumps(v,ensure_ascii=False,separators=(',',':'))
target=root/'materials.json'
with target.open('x',encoding='utf8') as f:json.dump(raw,f,ensure_ascii=False)
result=db.stage(target,root/'isolated-closeout-forge',db.digest(target))
(root/'forge.json').write_text(json.dumps(dict(result,source=info,supplies=supplies),indent=2))
