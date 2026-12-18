"""Protected real event preflight using an unchanged D-FIX checkpoint and Continuous guard."""
from pathlib import Path
import sys,subprocess,json,time
tools=Path(__file__).resolve().parents[1]
sys.path.insert(0,str(tools/'mainline-chapters-27-40/route'))
from reopen056 import Continuation,r,BACKUP
from route056 import idle
source=r.ROOT/'DFIX-R3/20261218-023713-fe99c62d/checkpoints/00010.json'
sha='d3c913347460b10c1c33f401f21733a595a1bfd2a536ee48b44ce4a54c52eadd'
assert __debug__ and r.digest(source)==sha and r.read(source.parents[1]/'restoration.json')['exactNamespace']
v=r.roundtrip(r.read(source))[1]
idle(v)
assert not BACKUP.exists() and v['items']['83008']>0
assert not any(x['status']==1 for x in v['explore']['randomEvents'].values())

def build(label):
    cache=tools/'mainline-chapters-01-10/route/cache'
    base=cache/'DFIXDNew-route'
    dst=cache/(label+'-route')
    dst.mkdir()
    cmd=r.read(base/'compile.json')['command']
    dll=dst/'HeroReview.dll'
    cmd=['/out:'+str(dll) if a.startswith('/out:') else a for a in cmd]
    subprocess.run(cmd,cwd=tools.parent,check=True)
    review=dict(dll=str(dll),sha256=r.digest(dll),references={a[11:]:r.digest(tools.parent/a[11:]) for a in cmd if a.startswith('/reference:')},
                sources={a:r.digest(tools.parent/a) for a in cmd if a.endswith('.cs')})
    (dst/'review.json').write_text(json.dumps(review,indent=2))

class RandomRoute(Continuation):
    budget=900
    branch='random'
    def independent(self):
        self.home()
        before=self.mark('origin')[1]
        idle(before)
        e=before['explore']
        choices=[k for k,x in e['randomEvents'].items() if x['areaId']==e['currentAreaId']==6 and x['status']==0]
        assert choices
        event=choices[0]
        definition=r.config('ExploreRandomEvent')[str(e['randomEvents'][event]['defId'])]
        assert definition['ConsumerAvailable']
        api=self.note('int64',self.parsed('EquipmentContracts',str(2**53+1)))
        assert api['listing']['item']['id']==2**53+1
        event,report,terminal=self.battle('real',event)
        assert report['stageId']==definition['BattleID']
        attempt=report['attemptId']
        assert attempt not in before['fightReceipts'] and terminal['fightReceipts'].count(attempt)==1
        self.home()
        with self.video('map-return'):
            self.button('MapClick')
            self.note('returned-map',self.parsed('EventCells'))
            self.pointer('CloseClick',owner='UIBattleEntry')
            self.home()
        self.restart()
        after=self.previous[1]
        assert after['fightReceipts'].count(attempt)==1
        assert before['items']['83008']-after['items']['83008']==definition['CostAmount']
        self.note('verified',dict(stage=report['stageId'],won=report['won'],cost=definition['CostAmount'],restarted=True))

if __name__=='__main__':
    label=sys.argv[2]
    assert label.isalnum()
    if sys.argv[1]=='--build':
        build(label)
    elif sys.argv[1]=='--execute':
        r.execute(RandomRoute,label,label,source,sha)
