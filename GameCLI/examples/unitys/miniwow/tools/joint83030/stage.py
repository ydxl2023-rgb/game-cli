from pathlib import Path
import json,sys
sys.path.insert(0,'tools/save-db')
import save_db as db
root=Path('client/Library/GameCLI/Joint83030')
source=root/'175248-4d4c0/ledger-9.json'
sha='f49e268c2edbacdc68b889452edbacc6303d4a18307a060c97609618d929ac82'
data=json.loads(source.read_bytes())
assert json.loads(data[db.TASK])['tasks'][1]==dict(id=60002,progress=1,status=1)
result=db.stage(source,root/'isolated-closeout-claim',sha)
(root/'source.json').write_text(json.dumps(dict(result,path=str(source),changes=[])))
