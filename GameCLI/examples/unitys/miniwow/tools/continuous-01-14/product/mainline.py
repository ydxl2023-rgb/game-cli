"""Campaign 1–14. Only execute the exact protected continuation or a separate documented history."""
from pathlib import Path
import argparse, sys
sys.path.insert(0,str(Path(__file__).resolve().parents[1]))
from preflight_chain import execute, BASE
from checkpoint import latest, paid
from recovery import Recovery
from verified_session import verify
from continuous import IDS
from history import Route, press, purchase, use_offer
from late import config, current, require, ready, Late, NeedResources

STAGES={61197,61100,61206,61316,61420,61422,61427}
GEAR={61203,61204,61205,61310,61312,61314,61424,61425,61426}
CALLS={61195,61198,61419}
POST=BASE/'MW078/history/20261215-042511-late/0034-claimed-61201-natural-preferences.json'
POST_HASH='c939083ec7e9de2b582469575f76babe45e4b1b1f84b5e5002ae296e038505c1'


class Campaign(Recovery):
    def home(self):
        def clear():
            state=self.progress()
            if state['top']=='UIFirstRecharge' and state['chapter']==11:
                if not getattr(self,'automatic_closed',False):
                    with self.segment('automatic-first'):
                        self.note('automatic-page',self.observe())
                        self.close_first()
                    self.automatic_closed=True
                return False
            return state['input'] and (not state['tracked'] or self.ready('TaskChapterPlate'))
        self.wait(clear,'town input after page release',45)

    def stage(self,i):
        stage=config('Task')[str(i)]['Param1']
        before=self.money()
        assert not paid(before) and stage not in before['passedStages']
        self.horn()
        with self.segment('stage-'+str(stage)):
            Route.fixed(self,stage)
        _,saved=self.mark('won-'+str(stage))
        attempt=saved['lastFight']['attemptId']
        assert attempt not in before['fightReceipts'] and saved['fightReceipts'].count(attempt)==1

    def activity(self,i):
        with self.segment('activity-'+str(i)):
            self.jump(i)
            if i in (61431,61418):
                press(self,'Main/MainPage/FunctionBtns/0')
                if i==61418:
                    press(self,'Shop/ShopMainPage/tabList/1')
                    use_offer(self,401,'BuyClick',False)
                    purchase(self,use_offer(self,401,'BuyClick'),401,1)
            elif i in (61421,61423):
                sign=i==61421
                press(self,'Main/MainPage/ActivityButtonListCom/Activities/'+('2' if sign else '3'))
                press(self,'Activity/SignSevenDayPage/GetBtn' if sign else 'Activity/TaskActivityPage/Tasks/0/GetBtn')
            elif i==61428:
                for key in ('Main/MainPage/ExploreBtn','Level/ExploreMapPage/SwitchMapBtn','Level/ExploreBigMapPage/2'):
                    press(self,key)
            else:
                raise ValueError(i)
            self.wait(lambda:current(self.progress(),i)['status']=='Completed','activity committed',45)
            self.note('confirmed',self.observe())
            self.close()
            self.home()

    def advance(self,i,s):
        row=config('Task')[str(i)]
        if i in CALLS:
            count=s['recruit']['regularCount']
            assert count<row['FinishValue']
            self.draw()
            assert self.money()['recruit']['regularCount']==count+1
        elif i in STAGES:
            self.stage(i)
        elif i in GEAR:
            owners=(set(s['recruit']['heroes'])|{s['heroId']})&ready
            if i in (61203,61204,61205) and len(owners)<9:
                self.note('ownership-gap',dict(task=i,owners=sorted(owners)))
                self.draw()
            else:
                self.gear(i)
        elif i==61201:
            self.first()
        elif i==61307:
            self.level(i)
        elif i in (61309,61311,61313):
            self.level(i,row['Param1'])
        elif i in (61308,61417):
            self.dungeon()
        elif i in (61429,61430):
            key=str(row['Param1'])
            before=s['buildings'][key]
            assert before<row['FinishValue']
            with self.segment('facility-'+str(i)):
                self.jump(i)
                press(self,'Consumable/ConsumableShopPage/panel/upgradeBtn')
                self.wait(lambda:self.progress(True)['save']['buildings'][key]==before+1,'building commit',35)
                press(self,'CloseClick')
                self.home()
        else:
            self.activity(i)

    def campaign(self):
        self.misses=0
        self.enter(self.arguments.source)
        self.resume_paid()
        if self.previous[0]['chapterId']<11:
            Late.play(self)
        previous=None
        while True:
            self.home()
            data=self.note('next-task',self.observe())
            i=data['tracked']
            s=data['save']
            if not i:
                assert data['chapter']==14 and not config('TaskChapter')['14']['NextChapterID']
                self.restart_check('terminal14')
                tasks,_=self.mark('terminal')
                assert tasks['chapterId']==14 and not self.progress()['tracked']
                assert all(current(tasks,key)['status']==2 for key in IDS)
                assert not {x['id'] for x in tasks['tasks']}.intersection(config('TaskChapter')['15']['TaskIDs'])
                return
            assert i in IDS[63:] and i in config('TaskChapter')[str(data['chapter'])]['TaskIDs']
            row=current(data,i)
            state=(i,row['status'],row['progress'],len(s['fightReceipts']),s['recruit']['regularCount'],
                   sum(s['blacksmith']['sold'].values()),sorted(s['buildings'].items()))
            require(state!=previous,'Unchanged task and transaction counters')
            previous=state
            if row['status']=='Completed':
                self.claim(i)
            else:
                assert row['status']=='Active'
                self.advance(i,s)
                self.mark('progress-'+str(i))

    def representative(self):
        self.arguments.deadline=float('inf')
        try:
            self.campaign()
        except NeedResources as error:
            self.note('blocked-reason',str(error))
            self.mark('blocked')
            raise


if __name__=='__main__':
    parser=argparse.ArgumentParser()
    parser.add_argument('mode',choices=['natural','history14'])
    parser.add_argument('--observer',required=True)
    parser.add_argument('--execute',action='store_true')
    args=parser.parse_args()
    verify('T3')
    source=latest() if args.mode=='natural' else (POST,POST_HASH)
    print(args.mode,source[1],flush=True)
    if args.execute:
        execute(Campaign,args.mode,args.observer,*source)
