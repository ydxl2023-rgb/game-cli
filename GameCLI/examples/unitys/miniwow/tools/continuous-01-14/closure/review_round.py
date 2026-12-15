"""Independent UI cases using intact historical or terminal evidence. Never used to advance the campaign."""
import sys
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parents[1]/'regression'))
import cover
from cover import *
from preflight_chain import Timed
sys.path.insert(0,str(Path(__file__).resolve().parent/'equipment'))
from trade_round import Trade

SAMPLES.update({
 'daily':('screen-cover/20261215-091838-0607abc3/checkpoints/00007.json',
          '9c24a33bc978b25583182b73e76e2f9cd1e1cbb18c25e0e04fe4a1729b58b699'),
 'trialview':('screen-badge/20261215-092110-412bd299/checkpoints/00002.json',
          '83fd4e78082d04f3aa6e59b7ac6e74f035a671380477347d1875f0d49e4add7e'),
 'sign':('assisted/20261215-065918-20927b93/checkpoints/00020.json',
          '850f9db744dd82da24182c5693c7675ae961f81fa3437a3fd0c3b07586684b32')
})

class Cases(Focus):
    def panel(self,owner,seconds=1.6):
        self.pointer('CloseClick',owner=owner,click=False)
        time.sleep(seconds)
        self.pointer('CloseClick',owner=owner)

    def representative(self):
        self.group=self.current_case=self.arguments.case
        self.enter(self.arguments.source)
        self.home()
        self.exercise()

class Daily(Cases):
    def exercise(self):
        _,before=self.previous
        rows={80001,80005,80006}
        assert set(map(int,before['daily']['progress']))==rows and not before['daily']['tasks']
        assert not before['daily']['stages'] and not balance(before,20005)
        with self.segment('daily-claim'):
            self.pointer('OpenClick',owner='UIHomeEntry',identity=202)
            self.pointer('ReceiveClick',task=80001,click=False)
            time.sleep(1)
            self.pointer('ReceiveClick',task=80001)
            self.panel('UIChapterReward')
            _,paid=self.mark('three')
            assert set(paid['daily']['tasks'])==rows and not paid['daily']['stages']
            assert balance(paid,20005)==30 and balance(paid,70008)-balance(before,70008)==60
        with self.segment('daily-box'):
            self.pointer('Box0',owner='UIDailyTask')
            self.panel('UIChapterReward')
            _,box=self.mark('first-box')
            assert box['daily']['stages']==[1] and balance(box,20005)==30
            assert all(balance(box,i)-balance(paid,i)==5 for i in (70047,83008))
        with self.segment('daily-previews'):
            for key in ('Box0','Box1'):
                self.pointer(key,owner='UIDailyTask')
                time.sleep(1)
                self.pointer('Preview',owner='UIDailyTask',u=.12,v=.12)
            self.panel('UIDailyTask',.5)
            self.home()
            _,end=self.mark('no-second-grant')
            assert all(box[k]==end[k] for k in ('daily','items','receipts'))

class Sign(Cases):
    def exercise(self):
        _,before=self.previous
        assert not before['sevenDaySign']['receipts']
        with self.segment('sign-claim'):
            self.open_activity(61421)
            self.pointer('Activity/SignSevenDayPage/GetBtn')
            self.panel('UIChapterReward',3.5)
            _,after=self.mark('first-day')
            assert balance(after,70008)==balance(before,70008)+1000
            assert after['sevenDaySign']['receipts']['1']['status']==2
            self.panel('UISevenDaySign',3)
            self.home()
            _,end=self.mark('closed')
            assert end['sevenDaySign']==after['sevenDaySign'] and end['receipts']==before['receipts']

class Tall(Cases):
    def start(self):
        Timed.start(self)
        with self.video('login-ready'):
            self.media.event('login-capture')

    def video(self,label,resize=True):
        return self.media.segment(label,True)

    def size(self,height,inset):
        self.call('MiniwowHomeProbe','SetResolution',1080,height)
        def reading():
            v=json.loads(self.call('Chapter076Observer','Page'))
            return v if v['height']==height and v['width']==1080 else None
        self.note('height-'+str(height),self.wait(reading,'viewport',15))
        self.safe(inset)

    def safe(self,inset):
        self.note('insets',json.loads(self.call('EquipmentReviewObserver','ApplySafeArea',inset)))
        time.sleep(.65)

    def exercise(self):
        with self.segment('tall'):
            self.size(2400,True)
            self.walk_to(60017)
            self.pointer('HotelClick',owner='UIHomeBuildingEntries')
            self.pointer('CloseClick',owner='UIInn',click=False)
            self.safe(True)
            self.panel('UIInn')
            self.home()
            self.walk_to(60004)
            self.pointer('HornClick')
            self.pointer('DrawClick',owner='UIRecruitCall',click=False)
            self.safe(True)
            self.panel('UIRecruitCall')
            self.home()
            self.mark('tall-readback')
        with self.segment('map-sizes'):
            self.button('MapClick')
            self.pointer('StageClick',owner='UIBattleEntry',click=False)
            self.safe(True)
            self.pointer('StageClick',owner='UIBattleEntry')
            time.sleep(1.4)
            self.size(2340,False)
            self.size(2160,False)
            self.size(1920,True)
            time.sleep(1)
            self.pointer('StageBackClick',owner='UIBattleEntry')
            self.panel('UIBattleEntry')
            self.safe(False)
            self.home()
            _,start=self.mark('map-closed')
        with self.segment('trial-without-jump'):
            assert not start['growthTrial']['tasks'] and 61423 not in start['receipts']
            self.pointer('OpenClick',owner='UIHomeEntry',identity=105)
            self.pointer('GetBtn',owner='UIGrowthTrialRow',identity=90001,click=False)
            time.sleep(1)
            self.pointer('GetBtn',owner='UIGrowthTrialRow',identity=90001)
            self.wait(lambda:current(self.progress(),61423)['status']=='Completed','trial achieved',20)
            self.panel('UIGrowthTrial')
            self.home()
            _,end=self.mark('trial-receipt')
            assert list(end['growthTrial']['tasks'])==['90001'] and 61423 not in end['receipts']
            assert all(balance(end,k)-balance(start,k)==q for k,q in [(83001,2),(70008,100),(81001,10)])

def reviewed(label):
    record=cover.reviewed(label)
    for key,prior in (('daily','cover'),('trialview','badge'),('sign',None)):
        path,h=original(key)
        if prior:
            run=path.parents[1]
            assert guard(read(run/'source.json'),read(run/'actual-input.json')['path'])==str(original(prior)[0])
        record[key]=h
    record['tradeFile']=digest(Path(__file__).parent/'equipment/trade_round.py')
    record['caseFile']=digest(Path(__file__))
    return record

if __name__=='__main__':
    label,key,mode=sys.argv[1:]
    assert __debug__ and label.isalnum()
    manifest=ROOT/(label+'.json')
    assert digest(manifest)==key and read(manifest)==reviewed(label)
    execute({'daily':Daily,'sign':Sign,'trialview':Tall,'trade':Trade}[mode],'closure-'+mode,label+'New',*original('trialview' if mode=='trade' else mode))
