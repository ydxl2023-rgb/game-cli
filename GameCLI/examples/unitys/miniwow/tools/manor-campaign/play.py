"""Use the existing protected chapter driver and actual UGUI raycasts."""
from pathlib import Path
import sys
import time

sys.path.insert(0, str(Path(__file__).resolve().parents[1]/'manor-mystic-realm'))
import route049 as r

source = r.ROOT/'Mystic-R3Entry/20261217-034552-cef66e36/checkpoints/00012.json'
expected = '6bbb278ef8b36e821d902337d5be90402b985a413275e0440c533d563285a32e'
r.ORDER = r.config('TaskChapter')['27']['TaskIDs'] + r.config('TaskChapter')['28']['TaskIDs']
assert r.ORDER[-1] == 62811 and r.digest(source) == expected


def check():
    path = source
    while path.parent.name == 'checkpoints' and (path.parent.parent/'source.json').exists():
        folder = path.parent.parent
        parent = Path(r.read(folder/'source.json')['path'])
        assert path in r.links(folder,parent)
        path = parent
    t,v = r.roundtrip(r.read(source))
    assert r.current(t,62810)['status'] == 2 and v['receipts'].count(62810)==1
    assert not r.paid(v) and not v['arena']['pending'] and not v['tower']['pending']
    assert not any(v['recruit'][k] for k in ('pendingHorn','pendingRewards','pendingCall','pendingCallReceipt'))
    assert not v['blacksmith']['listings'] and not v['manor']['rewards']
    assert all(not p['workers'] for p in v['manor']['points'])
    run=v['mysticRealm']['run']
    assert run['level']==2 and run['mainId']==1 and not run['pending'] and run['items']['70062']==20
    assert 'campaign' not in v
    print('Verified inherited assisted input. No edits.',flush=True)


class Campaign(r.Mystic):
    def tap(self, name, owner='UIManorCampaign', **options):
        self.pointer(name,owner=owner,timeout=9,**options)
        time.sleep(.45)

    def picture(self,label):
        self.cli('screenshot','--dst',str(self.output/(label+'.png')))

    def record(self, label):
        t,v=self.mark(label)
        assert v['mysticRealm']['run']==self.original['mysticRealm']['run']
        assert v['deployment']==self.original['deployment']
        return r.current(t,62811)['status'],v

    def representative(self):
        self.arguments.deadline=time.monotonic()+540
        self.original=self.previous[1]
        self.misses=0
        self.row_samples={}
        self.enter(self.arguments.source)
        try:
            if self.arguments.case.endswith('Edges'):
                self.edges()
            elif self.arguments.case.endswith('Layouts'):
                self.dimensions()
            else:
                self.play()
        except BaseException:
            self.picture('stop')
            self.inspect('stop-state')
            raise

    def play(self):
        assert self.record('issued-campaign')[0]==0
        with self.video('guide-campaign'):
            self.jump(62811)
            self.pointer('Main/MainPage/WorldBtn',owner='UIHomeEntry',identity=406)
            self.wait(lambda:self.view()['open'],'manor',15)
            time.sleep(1)
            for step in (1060004,1060005,1060006):
                self.picture('before-'+str(step))
                self.pointer(r.config('TaskGuide')[str(step)]['ActionExpression'].split('"')[1],timeout=12)
                time.sleep(.85)
            self.picture('adjust')
            for hero in (127,125,139,129,133):
                self.tap('Choose','UIArenaHero',identity=hero)
            self.picture('formed')
            self.tap('saveBtn')
            assert set(self.record('saved')[1]['campaign']['heroes'])=={127,125,139,129,133}
            self.tap('challengeBtn')
            self.picture('confirm')
            self.tap('confirmBtn')
            time.sleep(1)
            self.picture('combat')
            assert self.record('in-flight')[1]['campaign']['pending']
            self.tap('speedBtn')
            time.sleep(4)
            self.pointer('Backdrop',owner='UIManorCampaign',click=False,timeout=115,u=.1,v=.12)
            time.sleep(1)
            self.picture('result')
            status,v=self.record('victory')
            assert status==1 and v['campaign']['victories']['1'] and not v['campaign']['claimed']
            self.tap('Backdrop',u=.1,v=.12)
            self.picture('pending')
        self.restart()
        with self.video('unclaimed'):
            status,restored=self.record('pending-restart')
            assert status==1 and restored['campaign']==v['campaign']
            self.open_land()
            self.ui('warLevelBtn')
            self.tap('Claim','UIManorCampaignStage',identity=1)
            time.sleep(1)
            self.picture('granted')
            status,end=self.record('stage-grant')
            assert status==1 and end['campaign']['claimed']==[1]
            for key,amount in ((70062,5),(70064,1),(70008,4)):
                assert r.balance(end,key)-r.balance(v,key)==amount
            self.tap('Backdrop',u=.1,v=.12)
            self.tap('closeBtn')
            self.leave()
        self.collect(62811)
        self.restart()
        status,terminal=self.record('terminal')
        assert status==2 and terminal['campaign']==end['campaign']
        assert r.balance(terminal,70001)==r.balance(end,70001)+10
        assert not self.inspect('terminal-hud')['tracked']
        with self.video('report-replay'):
            self.open_land()
            self.ui('warLevelBtn')
            time.sleep(.75)
            self.picture('stage2')
            self.tap('checkTeamBtn')
            self.tap('reportBtn')
            self.picture('reports')
            assert self.record('opened-report')[1]['campaign']==terminal['campaign']
            self.tap('Replay','UIManorCampaignRecord')
            time.sleep(3)
            self.picture('replay')
            assert self.record('during-replay')[1]['campaign']==terminal['campaign']
            self.pointer('Backdrop',owner='UIManorCampaign',click=False,timeout=115,u=.1,v=.12)
            self.picture('replay-result')
            self.tap('Backdrop',u=.1,v=.12)
            self.tap('closeBtn')
            self.tap('closeBtn')
            self.tap('closeBtn')
            self.leave()
            status,after=self.record('replayed')
            assert status==2 and terminal['campaign']==after['campaign']
            assert terminal['receipts']==after['receipts']
            assert all(r.balance(terminal,k)==r.balance(after,k) for k in (70001,70062,70064,70008))

        self.restart()
        status,resumed=self.record('replay-restart')
        assert status==2 and resumed['campaign']==after['campaign'] and resumed['receipts']==after['receipts']
        with self.video('stage-two'):
            self.open_land()
            self.ui('warLevelBtn')
            self.tap('Challenge','UIManorCampaignStage',identity=2)
            self.picture('second-party')
            self.tap('challengeBtn')
            self.tap('confirmBtn')
            time.sleep(2)
            self.picture('second-combat')
            self.tap('jumpBtn')
            time.sleep(.8)
            self.picture('second-result')
            status,v=self.record('second-result')
            assert status==2 and v['campaign']['records'][0]['stageId']==2
            assert v['campaign']['claimed']==[1] and v['receipts']==after['receipts']

    def edges(self):
        with self.video('decline-timeout'):
            self.open_land()
            self.ui('warLevelBtn')
            self.tap('checkTeamBtn')
            self.tap('reportBtn')
            self.picture('empty')
            self.tap('closeBtn')
            self.tap('leaveBtn')
            self.picture('quit')
            self.tap('btnConfirm')
            self.tap('deployBtn')
            self.tap('saveBtn')
            self.picture('invalid-empty')
            self.tap('Choose','UIArenaHero',identity=127)
            self.tap('saveBtn')
            self.tap('checkTeamBtn')
            self.tap('challengeBtn')
            self.tap('closeBtn')
            status,v=self.record('cancelled')
            assert status==0 and not v['campaign']['records'] and not v['campaign']['deadline']
            self.tap('challengeBtn')
            time.sleep(30.5)
            self.picture('timeout')
            status,v=self.record('timeout')
            assert status==0 and not v['campaign']['deadline'] and not v['campaign']['records']
            self.tap('challengeBtn')
            self.tap('confirmBtn')
            time.sleep(.6)
            status,v=self.record('interrupt')
            assert status==0 and v['campaign']['pending']
        self.restart()
        with self.video('interrupted-defeat'):
            self.open_land()
            self.ui('warLevelBtn')
            time.sleep(1.5)
            self.picture('resumed')
            self.tap('jumpBtn')
            time.sleep(.7)
            self.picture('lost')
            status,v=self.record('defeat')
            assert status==0 and not v['campaign']['pending'] and not v['campaign']['victories']
            assert len(v['campaign']['records'])==1 and not v['campaign']['records'][0]['won']

    def dimensions(self):
        import json
        with self.video('dimensions',True):
            self.open_land()
            try:
                for height,safe in [(1920,False),(2160,False),(2340,False),(2400,False),(2400,True)]:
                    label='size-'+str(height)+('-safe' if safe else '')
                    self.call('MiniwowHomeProbe','SetResolution',1080,height)
                    time.sleep(.65)
                    self.note(label+'-insets',json.loads(self.call('EquipmentReviewObserver','ApplySafeArea',safe)))
                    time.sleep(.5)
                    view=self.view(label)
                    assert (view['width'],view['height'])==(1080,height)
                    self.picture(label+'-land')
                    self.ui('warLevelBtn')
                    time.sleep(.75)
                    self.picture(label+'-list')
                    self.tap('checkTeamBtn')
                    self.picture(label+'-party')
                    self.tap('closeBtn')
                    self.tap('closeBtn')
            finally:
                self.call('EquipmentReviewObserver','ApplySafeArea',False)
                self.call('MiniwowHomeProbe','SetResolution',1080,1920)
                time.sleep(.75)
            self.ui('warLevelBtn')
            time.sleep(.8)
            for delta in (-5000,0,5000,0):
                self.note('scroll',json.loads(self.call('ManorObservation','ScrollCampaign',delta)))
                time.sleep(1)
                if delta:
                    self.picture('scroll-'+str(delta))
            self.pointer('Challenge',owner='UIManorCampaignStage',identity=1,click=False,timeout=6)
            self.tap('closeBtn')
            self.leave()


if __name__=='__main__':
    check()
    if len(sys.argv)>1:
        case,label=sys.argv[1:]
        assert case.startswith('Campaign-') and not (r.ROOT/case).exists()
        r.execute(Campaign,case,label,source,expected)
