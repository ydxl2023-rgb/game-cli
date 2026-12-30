from pathlib import Path
import sys,json,sqlite3
sys.path.insert(0,'tools/save-db')
import save_db as db
root=Path('client/Library/GameCLI/Side81')
source=root.parent/'Joint5357/isolated-closeout-final/miniwow.db'
srcHash=db.digest(source)
with db.reader(source) as connection:
    chapter=connection.execute('select chapter from profile').fetchone()[0]
    ids=json.loads(Path('client/Assets/Data/Jsons/Excels/TaskChapterConfig.bytes').read_bytes())['data']['114']['TaskIDs']
    tasks=[row for row in connection.execute('select id,status from task order by ordinal') if row[0] in ids]
    assert [row[0] for row in tasks]==ids
    assert chapter==114 and len(tasks)==7 and all(row[1]==2 for row in tasks)
    assert not connection.execute('select id from task where id>=150001 and id<=150006').fetchall()
p,meta=db.duplicate(source,root/'isolated-closeout-terminal')
assert meta['isolated'] and srcHash==db.digest(source)
record=dict(source=str(source),sha256=srcHash,sandbox=str(p),copy=db.digest(p),chapter=chapter,tasks=[list(row) for row in tasks],changes=[])
(root/'terminal.json').write_text(json.dumps(record))
print(record)
