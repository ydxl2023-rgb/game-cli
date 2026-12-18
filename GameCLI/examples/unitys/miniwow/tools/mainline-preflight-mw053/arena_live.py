"""Rerun only the affected rank viewport and a ticketed guided fight in protected copies."""
import sys
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parents[1]/'arena-system'))
from insets_review import Insets, cases, execute, read, digest, base
from final_review import Review, current, roundtrip

class Rank(Insets):
    def sample(self,key,height,inset=True):
        super().sample(key,height,inset)
        if key in ('plain','initial','returned','reopened') or key.startswith('rank-'):
            data=read(self.output/('bounds-'+key+'.json'))
            mask=next(m for m in data['masks'] if m['name']=='Standings')
            rows=sorted(data['rows'],key=lambda r:int(r['Position']))
            positions=[int(row['Position']) for row in rows]
            gap=rows[-1]['bounds']['bottom']-mask['bottom']
            print(key,positions,'gap',gap,flush=True)
            if gap>2 or positions!=list(range(4,4+len(rows))):
                self.errors.append([key,gap,positions])

class Guided(Insets):
    def guide(self):
        import time
        from late import config
        t,v=self.record('eligible')
        rule=config('ArenaSetting')['1']
        tickets=v['items']['70041']
        assert current(t,61502)['status']==0 and tickets>0 and not v['arena']['pending']
        assert v['arena']['participation']==0 and not v['arena']['records']
        self.jump(61502)
        for i in range(1025003,1025013):
            self.click(config('TaskGuide')[str(i)]['ActionExpression'].split('"')[1])
        # Read the full receipt only once the uninterrupted battle presentation has settled.
        self.pointer('ResultExit',click=False,timeout=115)
        self.picture('settled')
        t,start=self.record('submitted')
        assert start['arena']['pending']==1 and start['items'].get('70041',0)==tickets-1
        assert len(start['arena']['records'])==1 and start['arena']['participation']==1
        self.click('ResultExit')
        time.sleep(1.0)
        if self.see('HistoryExit'):
            self.picture('history')
            self.click('HistoryExit')
        self.click('RankExit')
        self.home()
        t,end=self.record('acknowledged')
        assert end['arena']['pending']==0 and end['arena']['records']==start['arena']['records']
        assert current(t,61502)['status']==1 and not end['arena']['activeCounts'].get('64226',0)
        assert all(end['items'].get(k)==start['items'].get(k) for k in ('70041','70042','190003'))
        print('rating',end['arena']['points'],'participants',end['arena']['participation'])
        self.login()
        self.full_restart()
        self.load_observer()
        self.home()
        t,restored=self.record('restored')
        assert current(t,61502)['status']==1 and restored['arena']==end['arena']
        assert all(restored['items'].get(k)==end['items'].get(k) for k in ('70041','70042','190003','70008'))
        self.errors=[]
        try:
            self.rank()
            self.resize(2400,'after-fight')
            self.click('Challenge')
            assert tickets-1<=rule['Limit']-rule['OnceBuyNum']
            self.click('BuyOpen')
            self.pointer('BuyExit',click=False,timeout=8)
            self.sample('buy-long',2400)
            self.click('BuyExit')
            self.click('ChallengeExit')
            self.click('Shop')
            self.sample('shop',2400)
            self.click('ShopExit')
            self.click('Defense')
            self.sample('defense',2400)
            self.click('DefendExit')
            self.resize(1920,'returned')
            self.click('Reward')
            self.sample('rewards',1920)
            self.click('RewardsExit')
            self.click('RankExit')
            self.home()
            self.rank()
            self.sample('reopened',1920,False)
            self.click('RankExit')
            _,after=self.record('cancelled')
            assert restored['arena']==after['arena'] and not self.errors
            assert all(after['items'].get(k)==end['items'].get(k) for k in ('70041','70042','190003','70008'))
        finally:
            self.save('geometry-errors',self.errors)
            self.call('MiniwowHomeProbe','SetResolution',1080,1920)
            time.sleep(.6)

    def representative(self):
        self.outcomes={}
        self.enter(self.arguments.source)
        with self.video('guided-settlement',True):
            self.guide()

if __name__=='__main__':
    assert __debug__
    case,label,round_id=sys.argv[1:]
    assert round_id in ('dry','R1','R2','R3')
    if case=='account':
        _,path,h=cases[1]
        cls=Rank
    else:
        assert case=='guide'
        path=base.parent/'Continuous/arena-R3-chapter/20261216-084230-c0185392/snapshot-first-ticket.json'
        h='ac956e1a39d17432bd23ca5b41efcc8447607c3a48008e2ed84c6d991d893f26'
        assert read(path.parent/'restoration.json')['exactNamespace']
        cls=Guided
    assert digest(path)==h
    t,v=roundtrip(read(path))
    assert not v['arena']['pending'] and not any(v['recruit'].get(k) for k in ('pendingHorn','pendingCall','pendingRewards'))
    print(case,h,t['chapterId'],v['arena']['participation'],v['items'].get('70041',0),flush=True)
    if round_id!='dry':
        mode='JointArena-'+round_id+'-'+case
        assert not (base.parent/'Continuous'/mode).exists()
        execute(cls,mode,label,path,h)
