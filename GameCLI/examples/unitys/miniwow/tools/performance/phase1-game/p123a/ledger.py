from pathlib import Path
import hashlib,sqlite3,json,sys
from contextlib import closing
root=Path('C:/MWP123a')
assert root==root.resolve()
result={}
for tag in sys.argv[2:]:
    assert tag.isalnum()
    p=root/tag
    assert (p/'verified.json').is_file()
    f=p/'miniwow.db'
    assert f.resolve()==f and f.is_file() and not any((p/('miniwow.db'+s)).exists() for s in ('-wal','-journal','-shm'))
    before=hashlib.sha256(f.read_bytes()).hexdigest()
    with closing(sqlite3.connect(f.as_uri()+'?mode=ro',uri=True)) as db:
        db.execute('PRAGMA query_only=ON')
        assert db.execute('SELECT initialized FROM profile').fetchall()==[(2,)]
        assert db.execute('PRAGMA integrity_check').fetchall()==[('ok',)]
        assert not db.execute('PRAGMA foreign_key_check').fetchall()
        def q(query):return db.execute('SELECT '+query).fetchall()
        def h(query):return hashlib.sha256(json.dumps(q(query)).encode()).hexdigest()
        data=dict(size=f.stat().st_size,sha256=before,chapter=q('chapter FROM profile')[0][0],
                  task63826=q('progress,status FROM task WHERE id=63826'),
                  receipt63826=q('COUNT(*) FROM ledger_receipts WHERE id=63826')[0][0],
                  wallet133=q('amount FROM ledger_heroGoldById WHERE id=133'),
                  taskHash=h('* FROM task ORDER BY ordinal'),receiptHash=h('* FROM ledger_receipts ORDER BY rowid'),
                  buildingsHash=h('* FROM ledger_buildings ORDER BY rowid'),itemsHash=h('* FROM ledger_items ORDER BY rowid'),
                  count=q('COUNT(*) FROM task')[0][0],reports=q('COUNT(*) FROM reports')[0][0])
        result[tag]=data
    assert hashlib.sha256(f.read_bytes()).hexdigest()==before
    print(tag,data['chapter'],data['task63826'],data['receipt63826'],data['wallet133'],data['taskHash'][:8],data['receiptHash'][:8])
with (Path(__file__).parent/sys.argv[1]).open('x') as fp:json.dump(result,fp,indent=2)
