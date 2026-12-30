"""Duplicate a completed test database, never write to an input."""
import json, re, shutil, sys
from pathlib import Path
tools = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(tools / "save-db"))
import save_db as store
work = Path(sys.argv[1]).resolve()
root = tools.parent / "client/Library/GameCLI"
parent = sys.argv[2]
assert __debug__ and work.parent == root/"TrialBusiness" and re.fullmatch("[a-f0-9]{32}", work.name)
if parent == "original":
    src = root/"RelicSystem/trial-d76a9beea7b84eb194ac7a72a18f48bf/milestones/miniwow.db"
    assert store.digest(src).lower() == "da5dc0808296527694eca1275a405701b522a393321a520a3214a6dc11143441"
else:
    assert re.fullmatch("[a-f0-9]{32}", parent)
    src = work.parent/parent/"branch/miniwow.db"
db,_ = store.duplicate(src,work/"branch")
for name in ("miniwow.db.initialized","home.homeentity.opening.txt","home.homeentity.village.json","task.taskcollectionentity.chapterid.json"):
    shutil.copyfile(src.parent/name,db.parent/name)
store.export(src,work/"source.json")
store.export(db,work/"copy.json")
assert json.loads((work/"source.json").read_bytes()) == json.loads((work/"copy.json").read_bytes())
(work/"input.json").write_text(json.dumps(dict(source=str(src),sha256=store.digest(src),duplicate=store.digest(db)),indent=2))
if sys.argv[3] in ("last","expired"):
    import sqlite3
    sys.path.insert(0,str(tools/"relic-system/closeout/trial"))
    from stage import overlay
    with sqlite3.connect(db) as conn:
        raw,=conn.execute("select payload from section where name='growthTrial'").fetchone()
        edit,changes=overlay(raw,-2 if sys.argv[3]=="last" else -1,[])
        assert conn.execute("update section set payload=? where name='growthTrial' and payload=?",(edit,raw)).rowcount==1
    conn.close()
    store.export(db,work/"shifted.json")
    target=json.loads((work/"copy.json").read_bytes())
    next(row for row in target["tables"]["section"] if row["name"]=="growthTrial")["payload"]=edit
    assert target==json.loads((work/"shifted.json").read_bytes())
    (work/"changes.json").write_text(json.dumps(changes))
