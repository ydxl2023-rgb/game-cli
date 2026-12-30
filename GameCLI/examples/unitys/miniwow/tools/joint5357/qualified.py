'''Approved day and fixed-stage qualifications only, plus test consumables.'''
from pathlib import Path
import json,sys,hashlib
sys.path.insert(0,'tools/save-db')
import save_db as db
root=Path('client/Library/GameCLI/Joint5357')
info=json.loads((root/'main.json').read_bytes())
path=Path(info['path'])
assert hashlib.sha256(path.read_bytes()).hexdigest()==info['source_sha256']=='cda836f3e072232f6cfa77357b4dfa9465a0bf4e9d11331b6e85c5ce462a4037'
raw=json.loads(path.read_bytes())
v=json.loads(raw[db.VILLAGE])
areas=json.loads(Path('client/Assets/Data/Jsons/Excels/ExploreAreaConfig.bytes').read_bytes())['data']
required=[i for a in areas.values() for i in a['RequiredBossIDs'] if i not in v['passedStages']]
prior=v['explore']['createdDayTicks']
v['explore']['createdDayTicks']=prior-43*864000000000
v['passedStages'].extend(required)
supplies={'76002':20,'83008':100,'83028':50}
for k,n in supplies.items():
    v['items'][k]=v['items'].get(k,0)+n
raw[db.VILLAGE]=json.dumps(v,ensure_ascii=False,separators=(',',':'))
target=root/'qualified.json'
with target.open('x',encoding='utf8') as f:json.dump(raw,f,ensure_ascii=False)
result=db.stage(target,root/'isolated-closeout-final',db.digest(target))
(root/'final.json').write_text(json.dumps(dict(result,source=info,daysEarlier=43,required=required,supplies=supplies),indent=2))
print(required)
