"""Second delivery. Independent popup regressions plus readback of round-one transactions."""
import review_round
from review_round import *

class Background:
    def panel(self,owner,seconds=1.6):
        if owner!='UIChapterReward':
            return super().panel(owner,seconds)
        # A reward icon in the centre is a real InspectClick target.
        self.pointer('CloseClick',owner=owner,u=.12,v=.12,click=False)
        time.sleep(seconds)
        self.pointer('CloseClick',owner=owner,u=.12,v=.12)

class DailyWindow(Background,Daily):
    def exercise(self):
        super().exercise()
        with self.segment('sale-caption'):
            Trade.trade(self,(60016,'armor',16,110111,28))

class SignWindow(Background,Sign):
    def exercise(self):
        super().exercise()
        with self.segment('announcement-return'):
            time.sleep(3)

SAMPLES.update({
 'dailywindow':('closure-trialview/20261215-094709-0f5b6da6/checkpoints/00004.json',
                'fcdff2dca898c73e48f1d609eb70770c1cb0573a96f1fd26bc8721cf1b7b727e'),
 'entry':('closure-trade/20261215-094917-ef30c315/checkpoints/00006.json',
          'd7dc2546fcbc99696a317e5fca6b2bb46c044ba664ef891452a52a3d13fb6061')
})

class Entry(Cases):
    def exercise(self):
        _,start=self.previous
        assert start['blacksmith']['armor']['143']['id']==15
        assert start['blacksmith']['rings']['143']['id']==20
        assert all(start['blacksmith']['income'][str(i)]==0 for i in (60016,60003))
        with self.segment('trial-without-jump'):
            assert not start['growthTrial']['tasks'] and 61423 not in start['receipts']
            self.pointer('OpenClick',owner='UIHomeEntry',identity=105)
            self.pointer('GetBtn',owner='UIGrowthTrialRow',identity=90001,click=False)
            time.sleep(1)
            self.pointer('GetBtn',owner='UIGrowthTrialRow',identity=90001)
            self.wait(lambda:current(self.progress(),61423)['status']=='Completed','trial achieved',20)
            self.panel('UIGrowthTrial',3)
            time.sleep(3)
            self.home()
            _,end=self.mark('trial-receipt')
            assert list(end['growthTrial']['tasks'])==['90001'] and 61423 not in end['receipts']
            assert all(balance(end,k)-balance(start,k)==q for k,q in [(83001,2),(70008,100),(81001,10)])
        with self.segment('two-buying-entries'):
            self.open_store(60016)
            probe=equip.PROBE
            self.call(probe,'ConfigureOwner','runtime.village.purchase')
            before=self.money()
            def unchanged():
                assert not json.loads(self.call(probe,'Snapshot'))['purchases']
                assert assets(before)==assets(self.money())
            unchanged()
            self.press(equip.FORGE,'RecommendClick')
            self.press(equip.FORGE,'DealClose',click=False)
            time.sleep(1.3)
            unchanged()
            self.press(equip.FORGE,'DealClose')
            self.press(equip.FORGE,'ShelfClick')
            self.press('UIBlacksmithEntry','SelectClick',16)
            self.press(equip.FORGE,'DetailTrade',click=False)
            time.sleep(1)
            self.press(equip.FORGE,'DetailTrade')
            self.press('UIBlacksmithHero','DealClick',143,click=False)
            time.sleep(1)
            unchanged()
            self.press(equip.FORGE,'CloseClick')
            self.home()
            unchanged()
            self.mark('no-automatic-purchase')

def reviewed(label):
    record=review_round.reviewed(label)
    for key in ('dailywindow','entry'):
        path,h=original(key)
        run=path.parents[1]
        assert guard(read(run/'source.json'),read(run/'actual-input.json')['path'])==str(original('trialview')[0])
        record[key]=h
    record['secondFile']=digest(Path(__file__))
    return record

if __name__=='__main__':
    label,key,mode=sys.argv[1:]
    assert __debug__ and label.isalnum()
    manifest=ROOT/(label+'.json')
    assert digest(manifest)==key and read(manifest)==reviewed(label)
    execute({'dailywindow':DailyWindow,'signwindow':SignWindow,'entry':Entry}[mode],
            'closure-'+mode,label+'New',*original('sign' if mode=='signwindow' else mode))
