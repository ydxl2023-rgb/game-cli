from pathlib import Path
import json,sqlite3,sys,csv,hashlib
base=Path(__file__).parent
def check(tag):
    folder=Path('C:/MWPerf22')/tag
    path=folder/'miniwow.db'
    expected=json.loads((folder/'verified.json').read_bytes())
    assert expected['isolated'] and expected['integrity']=='ok'
    if not (folder/'home.homeentity.village.json').exists():return
    v=json.loads((folder/'home.homeentity.village.json').read_bytes())
    with sqlite3.connect(path.as_uri()+'?mode=ro',uri=True) as db:
        db.execute('pragma query_only=1')
        assert db.execute('select initialized from profile').fetchone()[0]==2
        fields={n:json.loads(payload) for n,payload in db.execute('select name,payload from section')}
        out=dict(tag=tag,bytes=path.stat().st_size,chapter=db.execute('select chapter from profile').fetchone()[0],
                 reports=db.execute('select count(*) from reports').fetchone()[0],growth=len(v.get('growth') or {}),heroes=len(v.get('heroGoldById') or {}),buildings=len(v.get('buildings') or {}),receipts=len(v.get('receipts') or []))
        for name in ['idle','blacksmith','explore','hospital','inn','tower','arena','recruit','manor']:
            old=v.get(name) or {};new=fields.get(name) or {}
            out[name]=' '.join(k for k in new if new[k]!=old.get(k))
            if name=='idle':
                for k in ['elapsedMs','throughMs']:
                    out[k+'Delta']=new.get(k,0)-old.get(k,0)
                out['pendingChanged']=new.get('pending')!=old.get('pending')
        print(tag,out['chapter'],out['heroes'],out['buildings'],out['reports'],out['elapsedMsDelta'],out['throughMsDelta'],out['pendingChanged'])
        (base/'data'/tag/'storage.json').write_text(json.dumps(out,indent=2))
    db.close()
if __name__=='__main__':
    for name in sys.argv[1:]:check(name)
