import sys,json
from pathlib import Path
sys.path.insert(0,'tools/save-db')
import save_db as db
root=Path('client/Library/GameCLI/Side81')
p=root.parent/'Continuous/assisted/20261215-064517-5b5643a2/checkpoints/00058.json'
sha='c2e8f18f4b5f1e1001bb6694d962a70f31c62f648d518b9673e1cc0d70ffc021'
data=json.loads(p.read_bytes())
t=json.loads(data[db.TASK])
print(t['chapterId'],[x for x in t['tasks'] if x['id']==61431])
res=db.stage(p,root/'isolated-closeout-shop',sha)
(root/'shop.json').write_text(json.dumps(dict(res,path=str(p),changes=[])))
