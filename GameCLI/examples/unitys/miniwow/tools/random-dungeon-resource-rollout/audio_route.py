"""MW-073 final round. Reuse an unconsumed discovery from R2 without replaying a paid instance."""
from candidate import Candidate,r,idle,sys,json,time
from live import tools
from pathlib import Path
import csv,subprocess,collections
here=Path(__file__).resolve().parent
work=tools.parent/'client/Library/GameCLI/MW073'
source=r.ROOT/'MW073R2/20261218-033115-5e50794e/checkpoints/00017.json'
sha='f37e2b383377340c34f8dd00d8a8e95558428f84e357f9c94f210ea3f771a24f'
assert __debug__ and r.digest(source)==sha and r.read(source.parents[1]/'restoration.json')['exactNamespace']
idle(r.roundtrip(r.read(source))[1])
def build(label):
    cache=tools/'mainline-chapters-01-10/route/cache'
    dst=cache/(label+'-route')
    dst.mkdir()
    cmd=r.read(cache/'DFIXDNew-route/compile.json')['command']
    dll=dst/'HeroReview.dll'
    cmd=['/out:'+str(dll) if a.startswith('/out:') else a for a in cmd]+[str(here/'ReactionProbe.cs')]
    subprocess.run(cmd,cwd=tools.parent,check=True)
    review=dict(dll=str(dll),sha256=r.digest(dll),references={a[11:]:r.digest(tools.parent/a[11:]) for a in cmd if a.startswith('/reference:')},
                sources={a:r.digest(tools.parent/a) for a in cmd if a.endswith('.cs')})
    (dst/'review.json').write_text(json.dumps(review,indent=2))

class AudioRoute(Candidate):
    def independent(self):
        self.home()
        before=self.mark('origin')[1]
        idle(before)
        plan=r.read(work/'reactions.json')
        selections=collections.defaultdict(list)
        for row in csv.DictReader((here/'skills.csv').open(encoding='utf-8-sig')):
            if row['projectile']=='True':
                path=r.config('FightRule')[row['battleIDs'].split('|')[0]]['RoomPath']
                selections[path].append(int(row['attackPlayID']))
        assert sum(map(len,selections.values()))==40
        checks={}
        with self.video('isolated-audio'):
            for path in plan['rooms']:
                if label.endswith('Dev') and path!='Assets/Data/Scenes/FirstBattle/map_11.prefab':
                    continue
                try:
                    checks[path]=json.loads(self.call('ReactionProbe','Sample',path,json.dumps(selections[path])))
                except Exception as exc:
                    checks[path]=dict(error=str(exc))
                self.save('reaction-checks',checks)
            time.sleep(.7)
            self.note('isolated-remaining',int(self.call('ReactionProbe','Clean')))
        if label.endswith('Dev'):
            return
        eligible=[k for k,e in before['explore']['randomEvents'].items() if e['defId']==25 and e['status']==0]
        assert eligible
        with self.video('tall-battle-entry',True):
            self.call('MiniwowHomeProbe','SetResolution',1080,2400)
            self.wait(lambda:r.page(self)['height']==2400,'tall battle',15)
            self.note('tall-safe',json.loads(self.call('EquipmentReviewObserver','ApplySafeArea',True)))
        self.call('ReactionProbe','Listen',True)
        try:
            attempt=self.encounter(eligible[0],r.config('ExploreRandomEvent')['25'])
        finally:
            self.note('lane-audio',json.loads(self.call('ReactionProbe','Listen',False)))
            with self.video('restore-geometry',True):
                self.call('EquipmentReviewObserver','ApplySafeArea',False)
                self.call('MiniwowHomeProbe','SetResolution',1080,1920)
                self.wait(lambda:r.page(self)['height']==1920,'restore resolution',15)
        self.restart()
        after=self.previous[1]
        assert after['fightReceipts'].count(attempt)==1 and attempt not in before['fightReceipts']
        assert before['items']['83008']-after['items']['83008']==1
        self.note('verified-audio-route',dict(stage=206003,won=after['lastFight']['won'],restarted=True))

if __name__=='__main__':
    label=sys.argv[2]
    assert label in ('MW073AudioDev','MW073R3')
    if sys.argv[1]=='--build':
        build(label)
    elif sys.argv[1]=='--execute':
        r.execute(AudioRoute,label,label,source,sha)
