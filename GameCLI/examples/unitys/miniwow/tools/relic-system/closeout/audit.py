"""Read only, with all Unity play sessions stopped. Run from miniwow."""
import json, os, sqlite3
from collections import Counter
from contextlib import closing
from datetime import datetime,timedelta,timezone
from pathlib import Path
from replay_closeout import read,run,recording

root=Path('client/Library/GameCLI/RelicSystem')
zone=timezone(timedelta(hours=8))
today=datetime.now(zone).date()
stats=Counter()
dates=Counter()
for d,dirs,files in os.walk(root):
    folder=Path(d)
    dirs[:]=[name for name in dirs if not (folder/name).is_junction() and not (folder/name).is_symlink()]
    if 'miniwow.db' not in files:
        continue
    db=folder/'miniwow.db'
    if db.is_symlink() or any(s.startswith('miniwow.db-') for s in files):
        stats['skipped']+=1
        continue
    try:
        with closing(sqlite3.connect(db.resolve().as_uri()+'?mode=ro&immutable=1',uri=True)) as c:
            if c.execute('select initialized from profile where slot=1').fetchone()!=(2,):
                stats['inactive']+=1
                continue
            assert c.execute('select coalesce(chapter,0) from profile where slot=1').fetchone()[0] <= 113
            if not c.execute('select 1 from ledger_receipts where id=63213').fetchone():
                stats['locked']+=1
                continue
            sections={k:json.loads(v) for k,v in c.execute("select name,payload from section where name in ('explore','growthTrial')")}
            ticks=sections['explore']['createdDayTicks']
            start=(datetime(1,1,1,tzinfo=timezone.utc)+timedelta(microseconds=ticks//10)).astimezone(zone).date()
            day=(today-start).days+1
            trial=today.toordinal()-sections['growthTrial']['period']
            dates[day,trial]+=1
            if day>=22 or 1<=trial<=7:
                print('inspect provenance',db,day,trial)
    except (sqlite3.Error,KeyError,ValueError,TypeError) as e:
        print('unreadable',db,str(e))
        stats['unreadable']+=1
print(today,stats,dates)
chapters=read(Path('client/Assets/Data/Jsons/Excels/TaskChapterConfig.bytes'))['data']
assert chapters['113']['NextChapterID']==0
times=(133449,133519,133532,133649,133705,133727,133839,133913,133951,134038,134103,134146,
       134714,134737,134754,134829,134848,134915,134936,135045,135106,135141,135224,135258,
       135312,135349,135446,135513,135734)
rows=[]
for t in times:
    r=recording(t)
    v=read(run(t)/'manifest.json')['validation']
    assert v['decodeExit']==0 and r['frames']==v['frames']==v['sourceSamples']
    rows.append(r)
print('closed, frames, accepted click records',len(rows),sum(r['frames'] for r in rows),sum(len(r['hits']) for r in rows))
