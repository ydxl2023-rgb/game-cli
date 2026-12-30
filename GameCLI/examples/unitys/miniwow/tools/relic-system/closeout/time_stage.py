import sqlite3,sys,json,datetime
from pathlib import Path
from contextlib import closing
sys.path.insert(0,'tools/save-db')
import save_db as db
r=Path('client/Library/GameCLI/RelicSystem').resolve()
safe=r/'protected-time-1519'
def move_day(label,original,day,roll=False,prior=17):
    folder=r/('isolated-closeout-'+label)
    assert not folder.exists() and original.is_relative_to(r)
    source=original/'miniwow.db'
    sha=db.digest(source)
    f,_=db.duplicate(source,folder)
    def snapshot(c):
        return {k:json.loads(v) for k,v in c.execute('select name,payload from section')}
    diff={}
    with closing(sqlite3.connect(f)) as c:
        before=snapshot(c)
        draw=before['relicDraw']
        assert not draw.get('pending')
        updates={'explore':{'createdDayTicks':before['explore']['createdDayTicks']+(prior-day)*864000000000}}
        if roll:
            assert draw['lastDay']==draw['freeDay']==before['daily']['day']==20817
            assert 80010 in before['daily']['tasks']
            updates.update(daily={'day':20816},relicDraw={'lastDay':20816,'freeDay':20816})
        for k,pairs in updates.items():
            for key,x in pairs.items():
                diff[k+'.'+key]=[before[k][key],x]
                before[k][key]=x
                assert c.execute('update section set payload=json_set(payload,?,?) where name=?',('$.'+key,x,k)).rowcount==1
        assert before==snapshot(c) and c.execute('pragma integrity_check').fetchone()==('ok',)
        assert c.total_changes==sum(map(len,updates.values()))
        c.commit()
    assert db.digest(source)==sha
    report=dict(source=str(source),original=sha,staged=db.digest(f),diff=diff)
    (safe/(label+'.json')).write_text(json.dumps(report,indent=2))
    print(report)
if __name__=='__main__':
    move_day('day22',r/'isolated-closeout-113',22,True)
