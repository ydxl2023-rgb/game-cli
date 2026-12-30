import sys,json,shutil
from pathlib import Path
sys.path.insert(0,'tools/save-db')
import save_db as db
r=Path('client/Library/GameCLI/Joint3740')
p=r.parent/'TrialBusiness/7a8c8a17118a40a79c860385224af4fd/branch'
q=r/'isolated-closeout-growth'
file,meta=db.duplicate(p/'miniwow.db',q)
for k in ('miniwow.db.initialized','home.homeentity.opening.txt','home.homeentity.village.json','task.taskcollectionentity.chapterid.json'):
    shutil.copyfile(p/k,q/k)
db.export(file,r/'trial-copy.json')
db.export(p/'miniwow.db',r/'trial-original.json')
assert db.digest(r/'trial-copy.json')==db.digest(r/'trial-original.json')
print(meta)
