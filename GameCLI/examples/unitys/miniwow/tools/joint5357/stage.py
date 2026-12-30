from pathlib import Path
import json,sys
sys.path.insert(0,'tools/save-db')
import save_db as db
root=Path('client/Library/GameCLI/Joint5357')
source=root.parent/'Continuous/MW052-R3-113/20261218-100904-685f45d3/checkpoints'
for mode,n,sha in [('main',17,'cda836f3e072232f6cfa77357b4dfa9465a0bf4e9d11331b6e85c5ce462a4037'),('legacy',21,'7ca1b0071c681e95d7a79cfb157aabdeecdb8f8a103ca5706cc3f7e4698cdf55'),('partial',5,'dd68ea0f5daf9291dd49c261f0478f703f1a4f8b8588e7eb21780349fe80ab9d')]:
    path=source/f'{n:05}.json'
    result=db.stage(path,root/('isolated-closeout-'+mode),sha)
    (root/(mode+'.json')).write_text(json.dumps(dict(result,path=str(path),changes=[])))
