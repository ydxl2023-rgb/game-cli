"""P2 independent recruit page observation from the acknowledged P1 terminal."""
from presentation import Header,Starter,folder,read,digest,observer,Counter,HERE,checked_restore,execute,sys,time,Path
source=folder/'p1-starter/20261215-073630-1fec6c57/checkpoints/00004.json'
expected='c9fdc3270c97e618e3bca395d5a45ef5b96cc321d8ec066066d62090f84fcafd'

class Countdown(Header):
    def representative(self):
        self.group='clock'
        self.enter(source)
        self.home()
        old=self.previous[1]
        with self.segment('recruit-clock'):
            self.walk_to(60004)
            self.pointer('HornClick')
            self.pointer('DrawClick',owner='UIRecruitCall',click=False)
            a=Starter.page(self,'UIRecruitCall')
            time.sleep(3)
            b=Starter.page(self,'UIRecruitCall')
            assert a['TaskText']==b['TaskText'] == ''
            assert a['ExpireText'] and b['ExpireText'] and a['ExpireText']!=b['ExpireText']
            self.pointer('CloseClick',owner='UIRecruitCall')
            self.home()
            _,new=self.mark('closed')
            for key in ('heroes','regularCount','callReceipts','pendingCall','pendingRewards'):
                assert old['recruit'][key]==new['recruit'][key]
            assert new['items']['81001']==old['items']['81001']==4

def check():
    assert __debug__ and digest(folder/'P1.json')=='935912b31f0679f40b39e9d57931da70f17579c375a3c8687379819bdebf6893'
    parent=read(folder/'P1.json')
    assert parent['case']==digest(Path(__file__).with_name('presentation.py'))
    assert parent['tools']==digest(folder/'T3.json')
    t=read(folder/'T3.json')
    assert t['files']=={p.name:digest(p) for p in HERE.iterdir() if p.suffix in ('.cs','.py')}
    assert t['drivers']=={p.name:digest(p) for p in (HERE/'product').glob('*.py')}
    assert t['recorder']==digest(HERE.parent/'editor-background/window_recording.py')
    a,b=observer(parent['observer']),observer('productCNew')
    assert a['sha256']==parent['dll'] and Counter(a['sources'].values())==Counter(b['sources'].values())
    assert digest(Path(b['dll']))==b['sha256']
    core=folder/'P2-core.json'
    for row in read(core)['files']:
        assert digest(HERE.parents[1]/row['path'])==row['sha256'],row['path']
    checked_restore(source.parents[1])
    assert digest(source)==expected
    return dict(observer='productCNew',dll=b['sha256'],core=digest(core),tools=parent['tools'],case=digest(Path(__file__)))

if __name__=='__main__':
    candidate=check()
    assert read(folder/'P2.json')==candidate and digest(folder/'P2.json')==sys.argv[1]
    execute(Countdown,'p2-clock',candidate['observer'],source,expected)
