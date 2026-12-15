"""Second-round regressions. Never retry a dispatched grant or order."""
from pathlib import Path
import sys,time,json
import review
from review import r
from door import Door

r.SAMPLES['paid']=('quality-qa1-payment/20261215-103210-dfa7aa21/checkpoints/00007.json',
    'd0f63f98667166ab3b1b76f6b956f8cfa1e2fe150e22288b673d4cc7c0273f57')

class Readback(r.Tall):
    def exercise(self):
        _,source=r.roundtrip(r.read(self.arguments.source))
        _,saved=self.previous
        keys=('items','blacksmith','heroGoldById','daily','receipts')
        assert all(source[k]==saved[k] for k in keys)
        self.restart_check('paid-once')
        _,restored=self.previous
        assert all(saved[k]==restored[k] for k in keys)
        with self.segment('preview-after-restart'):
            self.pointer('OpenClick',owner='UIHomeEntry',identity=202)
            for name in ['Box0','Box1']:
                self.pointer(name,owner='UIDailyTask')
                time.sleep(1.3)
                self.pointer('Preview',owner='UIDailyTask',u=.12,v=.12)
            self.pointer('CloseClick',owner='UIDailyTask',u=.10,v=.045)
            self.home()
            _,closed=self.mark('no-grant-on-reentry')
            assert all(restored[k]==closed[k] for k in keys)
        with self.segment('bag-and-lock'):
            self.pointer('OpenClick',owner='UIHomeEntry',identity=105)
            self.pointer('GetBtn',owner='UIGrowthTrialRow',identity=90001,click=False)
            time.sleep(1)
            self.pointer('GetBtn',owner='UIGrowthTrialRow',identity=90001)
            self.wait(lambda:r.current(self.progress(),61423)['status']=='Completed','trial achieved',20)
            time.sleep(2.1)
            _,paid=self.mark('paid-90001')
            assert list(paid['growthTrial']['tasks'])==['90001'] and 61423 not in paid['receipts']
            assert all(r.balance(paid,k)-r.balance(closed,k)==q for k,q in [(83001,2),(70008,100),(81001,10)])
            self.pointer('LockBtn',owner='UIGrowthTrialRow',identity=90002)
            time.sleep(1.6)
            self.panel('UIGrowthTrial')
            self.home()
            _,after=self.mark('locked-unpaid')
            assert all(after[k]==paid[k] for k in (*keys,'growthTrial'))

class World(r.Tall):
    def exercise(self):
        self.positions(5)
        with self.segment('area-and-preview'):
            _,saved=self.previous
            self.button('MapClick')
            self.pointer('StageClick',owner='UIBattleEntry',click=False)
            time.sleep(1.5)
            for height in (2400,2340,2160,1920):
                self.size(height,height in (2400,1920))
                time.sleep(1)
                if height==2400:
                    self.pointer('StageClick',owner='UIBattleEntry')
                    time.sleep(1)
                    self.pointer('StageBackClick',owner='UIBattleEntry')
            _,current=self.mark('current-map')
            events=current['explore']['randomEvents']
            ids=[key for key,event in events.items() if event['areaId']==current['explore']['currentAreaId'] and event['status']==0]
            assert len(ids)>=2
            for key in sorted(ids,key=lambda k:events[k]['x']):
                self.pointer('RandomEventClick',owner='UIBattleEntry',discovery=key)
                self.pointer('RandomEntranceClose',owner='UIBattleEntry',click=False)
                time.sleep(1)
                self.pointer('RandomEntranceClose',owner='UIBattleEntry')
                time.sleep(.45)
            self.panel('UIBattleEntry')
            self.safe(False)
            self.home()
            _,end=self.mark('map-closed')
            assert all(saved[k]==end[k] for k in ('passedStages','fightReceipts','receipts'))
            assert all(end['explore']['randomEvents'][k]['status']==0 for k in ids)
        with self.segment('waiting-station'):
            self.walk_to(60018)
            self.positions(5)
            self.pointer('EnterClick',owner='UIHomeBuildingEntries')
            self.panel('UIHospital',2)
            self.home()
            self.mark('hospital-return')

class Store(r.Cases):
    def exercise(self):
        with self.segment('ring-recheck'):
            r.Trade.trade(self,(60003,'rings',20,110121,31))
            self.positions(4)
            self.mark('return-town')
        with self.segment('shared-backgrounds'):
            self.open_store(60016)
            self.pointer('SelectClick',owner='UIBlacksmithEntry',identity=110111)
            self.pointer('CancelClick',owner='UIBlacksmithConfirm',click=False)
            time.sleep(1.6)
            self.pointer('CancelClick',owner='UIBlacksmithConfirm')
            self.press(r.equip.FORGE,'CloseClick')
            self.home()
            self.mark('cancelled-formula')

cases={'readback':(Readback,'paid'),'world':(World,'entry'),'store':(Store,'sign'),'door':(Door,'door')}
if __name__=='__main__':
    label,action,*args=sys.argv[1:]
    assert __debug__ and label.isalnum()
    manifest=r.ROOT/(label+'.json')
    record=r.reviewed(label)
    path,h=r.original('paid')
    run=path.parents[1]
    assert r.guard(r.read(run/'source.json'),r.read(run/'actual-input.json')['path'])==str(r.original('trialview')[0])
    record.update(paid=h,quality=r.digest(Path(review.__file__)),regression=r.digest(Path(__file__)))
    if action=='seal':
        assert not args
        with manifest.open('x') as f:
            json.dump(record,f,indent=2)
        print(record['core'],r.digest(manifest))
    else:
        assert action in cases and args==[r.digest(manifest),'--execute'] and record==r.read(manifest)
        case,src=cases[action]
        mode='quality-'+label+'-'+action
        assert not (r.ROOT/mode).exists()
        r.execute(case,mode,label+'New',*r.original(src))
        run,=(r.ROOT/mode).iterdir()
        r.checked_restore(run)
        assert r.read(run/'actual-input.json')['sha256']==r.original(src)[1]
