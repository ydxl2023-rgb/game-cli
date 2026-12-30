import sqlite3, sys
from pathlib import Path

# Run from rpg3x. Use a schema 51 test copy at the end of the first sawmill defense.
if len(sys.argv) != 2:
    raise SystemExit('Usage: python tools/building-unlocks/fixtures.py <test-copy.sqlite3>')
folder=Path('client/Library/BuildingUnlockTests')
folder.mkdir(exist_ok=True)
real=Path(sys.argv[1]).resolve(strict=True)
if real.parent == folder.resolve():
    raise SystemExit("Supply a backup from outside the fixture directory.")
with sqlite3.connect(real.as_uri()+'?mode=ro',uri=True) as source:
    assert source.execute('pragma user_version').fetchone()[0]==51
    assert source.execute('select claimed from master_tasks where task_id=62029').fetchone()==(1,)
    assert source.execute('select count(*) from master_facilities where facility_id=5').fetchone()==(0,)
    assert source.execute('select count(*) from server_hero where id in (6,7) and injured=0').fetchone()==(2,)
def clone(src,dest):
    con=sqlite3.connect(src.absolute().as_uri()+'?mode=ro',uri=True)
    cp=sqlite3.connect(dest)
    con.backup(cp)
    con.close()
    return cp
copy=clone(real,folder/'baseline.sqlite3')
copy.close()
for name in ['afterOrder','replacement','overnight','live']:
    test=clone(folder/'baseline.sqlite3',folder/(name+'.sqlite3'))
    with test:
        test.execute('delete from master_tasks where task_id in (62005,64006,64007,64009)')
        if name in ['afterOrder','live']:
            test.execute('delete from master_facilities where facility_id=11')
            test.execute('update master_tasks set progress=0,claimed=0 where task_id in(62010,59018,62028,62029)')
        if name=='replacement':
            test.execute('insert or replace into master_tasks values (64011,1,1)')
            test.execute('insert or replace into master_tasks values (64010,1,1)')
        if name=='overnight':
            test.execute('delete from master_facilities where facility_id=1')
            test.execute('update master_tasks set progress=0,claimed=0 where task_id=62001')
    test.close()
