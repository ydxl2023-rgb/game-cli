"""Reopen only the last observed summon pool. Reuse the frozen countdown scenario."""
from countdown import Countdown,folder,read,digest,observer,Counter,HERE,checked_restore,execute,sys,Path,source
page=folder/'p2-clock/20261215-075228-8683e10f/checkpoints/00002.json'
expected='71686359380f3be53cc6def2501d7e21609f242e393244f68a6846bf1d7fcae2'

def check():
    assert __debug__ and digest(folder/'P2.json')=='f68b12b788983d4375c2fdaa19ef342dfd096156751b96c4bc82290ccda5c719'
    old=read(folder/'P2.json')
    assert old['case']==digest(Path(__file__).with_name('countdown.py'))
    assert read(folder/'P1.json')['case']==digest(Path(__file__).with_name('presentation.py'))
    assert old['tools']==digest(folder/'T3.json')
    t=read(folder/'T3.json')
    assert t['files']=={p.name:digest(p) for p in HERE.iterdir() if p.suffix in ('.cs','.py')}
    assert t['drivers']=={p.name:digest(p) for p in (HERE/'product').glob('*.py')}
    assert t['recorder']==digest(HERE.parent/'editor-background/window_recording.py')
    a,b=observer(old['observer']),observer('productDNew')
    assert a['sha256']==old['dll'] and Counter(a['sources'].values())==Counter(b['sources'].values())
    assert digest(Path(b['dll']))==b['sha256']
    core=folder/'P3-core.json'
    for row in read(core)['files']:
        assert digest(HERE.parents[1]/row['path'])==row['sha256'],row['path']
    checked_restore(page.parents[1])
    assert digest(page)==expected
    return dict(observer='productDNew',dll=b['sha256'],core=digest(core),tools=old['tools'],case=digest(Path(__file__)))

if __name__=='__main__':
    candidate=check()
    assert read(folder/'P3.json')==candidate and digest(folder/'P3.json')==sys.argv[1]
    execute(Countdown,'p3-names',candidate['observer'],page,expected)
