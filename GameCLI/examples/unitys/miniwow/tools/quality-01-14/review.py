"""Run one case on a sealed product. Launch with python -B -X utf8."""
import sys, time, json
from pathlib import Path
HERE=Path(__file__).resolve().parent
sys.path.insert(0,str(HERE.parent/'continuous-01-14/closure'))
import review_final as r
from report import checked_restore

class DailyOnly(r.Background,r.Daily):
    def panel(self,owner,seconds=1.6):
        if owner!='UIDailyTask':
            return super().panel(owner,seconds)
        self.pointer('CloseClick',owner=owner,u=.10,v=.045)

class Payment(DailyOnly):
    def exercise(self):
        _,start=self.previous
        assert '80006' not in start['daily']['progress']
        with self.segment('ring-buyer'):
            r.Trade.trade(self,(60003,'rings',20,110121,31))
            _,sold=self.previous
            assert sold['daily']['progress'].get('80006')==1
        super().exercise()
        _,paid=self.previous
        self.restart_check('ring-daily')
        _,again=self.previous
        for key in ('daily','heroGoldById','blacksmith','items'):
            assert again[key]==paid[key],key
        with self.segment('claimed-on-reopen'):
            self.pointer('OpenClick',owner='UIHomeEntry',identity=202)
            time.sleep(1.2)
            self.panel('UIDailyTask')
            self.home()
            _,after=self.mark('closed')
            assert after['daily']==paid['daily']

class Activity(r.Cases):
    def exercise(self):
        _,before=self.previous
        assert not before['growthTrial']['tasks']
        with self.segment('trial-and-modal'):
            self.pointer('OpenClick',owner='UIHomeEntry',identity=105)
            self.pointer('GetBtn',owner='UIGrowthTrialRow',identity=90001,click=False)
            time.sleep(1)
            self.pointer('GetBtn',owner='UIGrowthTrialRow',identity=90001)
            self.wait(lambda:r.current(self.progress(),61423)['status']=='Completed','trial condition',20)
            self.panel('UIGrowthTrial',2)
            time.sleep(.5)
            self.pointer('OpenClick',owner='UIHomeEntry',identity=202)
            time.sleep(2.7)
            self.pointer('CloseClick',owner='UIDailyTask',u=.10,v=.045)
            self.home()
            time.sleep(3)
            _,end=self.mark('notice-returned')
            assert list(end['growthTrial']['tasks'])==['90001'] and 61423 not in end['receipts']
            assert all(r.balance(end,k)-r.balance(before,k)==q for k,q in [(83001,2),(70008,100),(81001,10)])
        with self.segment('market-transition'):
            self.pointer('OpenClick',owner='UIHomeEntry',identity=201)
            self.pointer('MarketTab',owner='UIMarketShop',click=False)
            time.sleep(1)
            self.pointer('MarketTab',owner='UIMarketShop')
            self.panel('UIMarketShop')
            self.home()
            self.mark('market-closed')

class Map(r.Tall):
    def exercise(self):
        self.positions(3)
        with self.segment('map-world'):
            self.button('MapClick')
            self.pointer('StageClick',owner='UIBattleEntry',click=False)
            for height in (2400,2340,2160,1920):
                self.size(height,height in (2400,1920))
                time.sleep(1.1)
            self.pointer('StageClick',owner='UIBattleEntry')
            time.sleep(1.4)
            self.pointer('StageBackClick',owner='UIBattleEntry')
            self.panel('UIBattleEntry')
            self.safe(False)
            self.home()
            self.mark('map-return')
        with self.segment('forge-navigation'):
            self.open_store(60016)
            self.press(r.equip.FORGE,'RecommendClick')
            self.press(r.equip.FORGE,'DealClose',click=False)
            time.sleep(1)
            self.press(r.equip.FORGE,'DealClose')
            self.press(r.equip.FORGE,'CloseClick')
            self.home()
            self.mark('cancelled')

class Interrupt(r.Cases):
    def exercise(self):
        probe=r.equip.PROBE
        self.open_store(60016)
        self.press(r.equip.FORGE,'HeroClick')
        self.press('UIBlacksmithHero','DealClick',143)
        self.press('UIDealItem','DealButton',15,click=False)
        self.call(probe,'ConfigureOwner','runtime.village.purchase')
        _,before=self.mark('unpaid')
        trace=self.output/'interrupt-counter.jsonl'
        self.call(probe,'Start',str(trace))
        try:
            self.press('UIDealItem','DealButton',15)
            self.login()
        finally:
            self.call(probe,'Stop')
        orders=[p for f in r.lines(trace) for p in f.get('purchases') or []]
        assert len({p['purchaseId'] for p in orders})==1
        assert all(p['heroId']==143 and p['equipmentId']==15 for p in orders)
        self.full_restart()
        self.load_observer()
        self.home()
        self.call(probe,'ConfigureOwner','runtime.village.purchase')
        assert not json.loads(self.call(probe,'Snapshot'))['purchases']
        _,after=self.mark('restart-after-reservation')
        if any(p['committed'] for p in orders):
            assert after['blacksmith']['armor']['143']['id']==15
            self.note('paid-before-exit',dict(retry=False))
            return
        assert r.assets(before)==r.assets(after)
        with self.segment('reselect'):
            r.Trade.trade(self,(60016,'armor',15,110111,28))

CASES={'payment':(Payment,'trialview'),'activity':(Activity,'entry'),'map':(Map,'entry'),
       'daily':(DailyOnly,'dailywindow'),'interrupt':(Interrupt,'trialview')}

def main():
    assert __debug__
    label,action,*args=sys.argv[1:]
    assert label.isalnum()
    manifest=r.ROOT/(label+'.json')
    record=r.reviewed(label)
    record['quality']=r.digest(Path(__file__))
    if action=='seal':
        assert not args
        with manifest.open('x') as f:
            json.dump(record,f,indent=2)
        print(record['core'],r.digest(manifest))
        return
    assert action in CASES and args==[r.digest(manifest),'--execute'] and record==r.read(manifest)
    case,src=CASES[action]
    mode='quality-'+label+'-'+action
    assert not (r.ROOT/mode).exists()
    r.execute(case,mode,label+'New',*r.original(src))
    run,=(r.ROOT/mode).iterdir()
    checked_restore(run)
    assert r.read(run/'actual-input.json')['sha256']==record[src]

if __name__=='__main__':
    main()
