from pathlib import Path
import sys,json
sys.path.insert(0,'tools/save-db')
import save_db as db
r=Path("client/Library/GameCLI/Joint83030")
s=r/"180620-86ddf/ledger-3.json"
m=db.stage(s,r/"isolated-closeout-transition","ae44726d5f8dfb8c39c5c5d7c130ebef0e7d23ecdea7847be71a3e4ff6c471a7")
(r/"transition-source.json").write_text(json.dumps(dict(m,path=str(s),changes=[])))
