from pathlib import Path
import json,sys
sys.path.insert(0,'tools/save-db')
import save_db as db
root=Path('client/Library/GameCLI/Joint83030')
source=root/'180717-9adf2/ledger-3.json'
sha='014f0fcea0b4c126ad18da65c8ad372c02d8b94190e7a4c8ba1aab1ee996c0f4'
result=db.stage(source,root/'isolated-closeout-paid',sha)
(root/'paid-source.json').write_text(json.dumps(dict(result,path=str(source),changes=[])))
