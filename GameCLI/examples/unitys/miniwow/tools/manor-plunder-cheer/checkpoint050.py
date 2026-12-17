from pathlib import Path
import sys
sys.path.insert(0,str(Path(__file__).resolve().parents[1]/'manor-mystic-realm'))
import route049 as r
source=r.ROOT/'Campaign-R2Main/20261217-044451-75994808/checkpoints/00020.json'
def check():
    assert r.digest(source)=='8bcc5da17a88672db13610b37537150711de4228d57423dc4db972e2e9bf45eb'
    path=source
    while path.parent.name=='checkpoints' and (path.parent.parent/'source.json').exists():
        folder=path.parent.parent
        parent=Path(r.read(folder/'source.json')['path'])
        assert path in r.links(folder,parent)
        path=parent
    t,v=r.roundtrip(r.read(source))
    assert r.current(t,62811)['status']==2 and v['receipts'].count(62811)==1
    assert not r.paid(v) and not v['arena']['pending'] and not v['tower']['pending']
    assert not any(v['recruit'][k] for k in ('pendingHorn','pendingRewards','pendingCall','pendingCallReceipt'))
    assert not v['blacksmith']['listings'] and not v['manor']['rewards']
    assert all(not p['workers'] for p in v['manor']['points'])
    run=v['mysticRealm']['run']
    assert run['level']==2 and run['mainId']==1 and not run['pending'] and run['items']['70062']==20
    campaign=v['campaign']
    assert not campaign['pending'] and campaign['claimed']==[1] and list(campaign['victories'])==['1']
    assert v['tower']['clearedId']==10015 and v['manor']['level']==2 and len(v['receipts'])==200
    print('Verified 62811, campaign 1, tower 15, manor 2 and mystic 1-2')
if __name__=='__main__':
    check()
