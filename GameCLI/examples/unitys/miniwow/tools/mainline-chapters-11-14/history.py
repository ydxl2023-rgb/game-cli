"""Historical branch only. Use the retained MW054 archive and existing protected runner."""
from pathlib import Path
import sys, json, time
from collections import Counter
HERE=Path(__file__).resolve().parent
sys.path.insert(0,str(HERE.parent/'mainline-chapters-01-10/route'))
from route import Route, Late, read, ROOT, digest
from late import all_ids, config, current, roundtrip, equip, press, require, balance, ready, main
from cases import viewport, purchase, use_offer

BASE=ROOT/'client/Library/GameCLI'
ORIGINAL=BASE/'MW054/20261214-105718-late/0975-terminal-natural-preferences.json'
HASH='9f539c30778cb496936e23d2e4ad54b134128c2fe7eef98ea21346ea72f8f697'
MIGRATED=BASE/'MW078/history/20261215-033003-late/0008-interrupted-natural-preferences.json'
POST_HASH='e9e666e8a0c7305d0b7491cb3351238bb209b3c4877180f9733cbfcc1396b1ca'
assert digest(MIGRATED)==POST_HASH
# Independent cases may continue from the observed automatic-popup receipt if the earlier UI blocks.
RECRUITED=BASE/'MW078/history/20261215-034039-late/0058-restart-recruited-natural-preferences.json'
DRAW_HASH='16606ba56ead002907548ca8d0a035b97d4ef537dd4991839b66db48ede10a99'
assert digest(RECRUITED)==DRAW_HASH
case='all'
for option in ('armor','rings','manual','draw','linked','sales','fixed','ring-sale','armor-sale'):
    if '--'+option in sys.argv:
        sys.argv.remove('--'+option)
        case=option

class History(Late):
    def close_first(self):
        # Same exposed 4% background point as MW036 review/build.py.
        pointer=self.note('dismiss-first',json.loads(self.call(
            'GrowthReviewObserver','Click','UIFirstRecharge','CloseClick',.04,.04)))
        assert pointer['accepted']
        self.wait(lambda:not self.shown('UIFirstRecharge'),'first recharge released',20)

    def enter(self,path):
        if path in (MIGRATED,RECRUITED):
            return super().enter(path)
        self.login()
        self.call('MiniwowPrebattleProbe','RestoreUser',str(path.resolve()))
        self.full_restart()
        self.load_observer()
        with self.segment('migration-auto'):
            def foreground():
                state=self.observe()
                if any(b['name']=='ChargeClick' for b in state['buttons']):
                    return state
            screen=self.note('automatic',self.wait(foreground,'automatic recharge',35))
            assert current(screen,61201)['status']=='Active'
            time.sleep(1.5)
            self.close_first()
            self.home()
            assert current(self.observe(),61201)['status']=='Active'

    def restart_check(self,label):
        before,account=self.mark(label)
        self.login()
        self.full_restart()
        self.load_observer()
        self.home()
        after,new=self.mark('restart-'+label)
        assert before['chapterId']==after['chapterId']
        assert Counter(account['receipts'])==Counter(new['receipts'])
        assert account['blacksmith']==new['blacksmith']
        assert account['recruit']['heroes']==new['recruit']['heroes']
        for row in before['tasks']:
            if row['status']:
                assert current(after,row['id'])['status']==row['status']

    def negative(self,store,recipe):
        panel='UIBlacksmithConfirm'
        before=self.money()
        with self.segment('shortage-'+str(store)):
            self.open_store(store)
            equip.select(self,recipe)
            self.press(panel,'CancelClick')
            self.wait(lambda:not self.shown(panel),'cancelled order',15)
            equip.select(self,recipe)
            costs=[v for v in config('BlacksmithCost').values() if v['RecipeID']==recipe]
            self.note('recipe-costs',costs)
            if any(balance(self.money(),v['ItemID'])<v['Amount'] for v in costs):
                self.press(panel,'ConfirmClick')
                time.sleep(.7)
                self.view('shortage')
                if self.parsed('ShopPointer',panel,'SupplyCancel',0,False):
                    self.press(panel,'SupplyCancel')
            self.press(panel,'CancelClick')
            self.press(equip.FORGE,'CloseClick')
            self.home()
            assert self.money()['blacksmith']==before['blacksmith']
            after=self.money()
            for cost in costs:
                item=cost['ItemID']
                if item!=76001:
                    assert balance(after,item)==balance(before,item)
            assert balance(after,70008)==balance(before,70008)
            self.open_store(store)
            self.press(equip.FORGE,'CloseClick')
            self.home()

    def first(self):
        if current(self.observe(),61201)['status']=='Active':
            for n in range(2):
                with self.segment('first-recharge-'+str(n)):
                    if n==0:
                        self.jump(61201)
                        press(self,'Main/MainPage/ActivityButtonListCom/Activities/0')
                    else:
                        self.note('entry',json.loads(self.call('MiniwowHomeProbe','ClickEntry',104)))
                    self.wait(lambda:current((v:=self.observe()),61201)['status']=='Completed' and any(b['name']=='ChargeClick' for b in v['buttons']),'ready page',30)
                    self.note('recharge',self.observe())
                    time.sleep(1)
                    self.close_first()
                    self.home()
            self.restart_check('pending-61201')
        if current(self.observe(),61201)['status']=='Completed':
            self.claim(61201)

    def draw(self):
        with self.segment('draw'):
            self.heroes.open_call()
            rec=self.money()['recruit']
            if rec['callDrawn']:
                self.heroes.click('UIRecruitCall','ChangeClick')
                if self.money()['recruit']['callPoolSequence']==rec['callPoolSequence']:
                    self.heroes.click('UIRecruitCall','AbandonConfirmClick')
            require(balance(self.money(),81001)>0,'No whistle')
            self.heroes.draw()
            self.heroes.close('UIRecruitCall')
            self.home()
        self.mark('draw')

    def play(self):
        assert digest(ORIGINAL)==HASH
        original,old=roundtrip(read(ORIGINAL))
        assert original['chapterId']==10 and all(current(original,i)['status']==2 for i in all_ids)
        self.misses=0
        self.home()
        tasks,s=self.mark('migrated')
        if case in ('linked','sales','fixed','ring-sale','armor-sale'):
            assert tasks['chapterId']==11 and Counter(s['receipts'])==Counter(old['receipts']+[61195,61198])
            assert s['recruit']['regularCount']==15
            if case in ('sales','ring-sale','armor-sale'):
                self.sales()
                return
            if case=='linked':
                self.first()
            self.calls()
            return
        assert tasks['chapterId']==11 and Counter(s['receipts'])==Counter(old['receipts'])
        assert [i for i in config('TaskChapter')['11']['TaskIDs'] if current(tasks,i)]==[61195,61197,61198,61100,61201]
        if case=='manual':
            self.first()
            return
        if case in ('armor','rings'):
            viewport(self,2400 if case=='armor' else 1920,case=='armor')
            self.negative(*((60016,110111) if case=='armor' else (60003,110121)))
            self.restart_check(case)
            return
        if case=='draw':
            self.calls()
            return
        self.restart_check('migration')
        for h in (2160,2340,2400,1920):
            viewport(self,h,h==2400)
            if h in (1920,2400):
                self.negative(*((60016,110111) if h==2400 else (60003,110121)))
        self.restart_check('shops')
        self.first()
        self.calls()

    def sales(self):
        # Only the two real shop feedback regressions. Use existing funded buyers and approved copper source.
        slots=[61204,61205] if case=='sales' else [61205 if case=='ring-sale' else 61204]
        need=len(slots)*12-balance(self.money(),76001)
        if need>0:
            self.purchase_material(6011,need)
        for i in slots:
            before=self.money()['blacksmith']['sold']
            self.gear(i)
            after=self.money()['blacksmith']['sold']
            assert sum(after.values())==sum(before.values())+1
        self.restart_check('two-store-feedback')

    def calls(self):
        while self.money()['recruit']['regularCount']<15:
            self.draw()
            for i in (61195,61198):
                if current(self.observe(),i)['status']=='Completed':
                    self.claim(i)
        if case=='draw':
            self.restart_check('recruited')
            return
        for i in (61195,61198):
            if current(self.observe(),i)['status']=='Completed':
                self.claim(i)
        for stage,i in ((101006,61197),(101007,61100),(101008,61206)):
            if stage not in self.money()['passedStages']:
                self.horn()
                with self.segment('stage-'+str(stage)):
                    Route.fixed(self,stage)
            if current(self.observe(),i)['status']=='Completed':
                self.claim(i)
            if case=='fixed' and stage==101007:
                self.restart_check('fixed')
                return
        self.misses=0
        for i in (61203,61204,61205):
            while current(self.observe(),i)['status']=='Active':
                s=self.money()
                require(len(({s['heroId']}|set(s['recruit']['heroes']))&ready)>=9,'Need nine ready owners')
                self.gear(i)
            if current(self.observe(),i)['status']=='Completed':
                self.claim(i)
        if current(self.observe(),61307)['status']=='Active':
            self.level(61307)
        if current(self.observe(),61307)['status']=='Completed':
            self.claim(61307)
        self.mark('chapter12')
        self.chapter13()

    def chapter13(self):
        for i in config('TaskChapter')['13']['TaskIDs']:
            row=config('Task')[str(i)]
            if current(self.observe(),i)['status']=='Active':
                if i==61308:
                    self.dungeon()
                elif i in (61309,61311,61313):
                    self.level(i,row['Param1'])
                elif i in (61310,61312,61314):
                    while current(self.observe(),i)['status']=='Active':
                        self.gear(i)
                elif i==61316:
                    self.horn()
                    with self.segment('stage-101009'):
                        Route.fixed(self,101009)
                elif i==61417:
                    self.dungeon()
            require(current(self.observe(),i)['status']=='Completed','Check real progress '+str(i))
            self.claim(i)
        self.mark('chapter14')
        self.chapter14()

    def chapter14(self):
        for i in config('TaskChapter')['14']['TaskIDs']:
            row=config('Task')[str(i)]
            if current(self.observe(),i)['status']=='Active':
                if i in (61420,61422,61427):
                    self.horn()
                    with self.segment('stage-'+str(row['Param1'])):
                        Route.fixed(self,row['Param1'])
                elif i==61419:
                    while self.money()['recruit']['regularCount']<row['FinishValue']:
                        self.draw()
                elif i in (61424,61425,61426):
                    while current(self.observe(),i)['status']=='Active':
                        self.gear(i)
                elif i in (61429,61430):
                    while self.money()['buildings'][str(row['Param1'])]<row['FinishValue']:
                        with self.segment('facility-'+str(i)):
                            before=self.money()['buildings'][str(row['Param1'])]
                            self.jump(i)
                            press(self,'Consumable/ConsumableShopPage/panel/upgradeBtn')
                            self.wait(lambda:self.money()['buildings'][str(row['Param1'])]==before+1,'building commit',35)
                            time.sleep(2)
                            press(self,'CloseClick')
                            self.home()
                else:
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
                        self.wait(lambda:current(self.observe(),i)['status']=='Completed','confirmed observation '+str(i),45)
                        self.note('confirmed',self.observe())
                        self.close()
                        self.home()
            require(current(self.observe(),i)['status']=='Completed','Check actual result '+str(i))
            self.claim(i)
        self.restart_check('terminal14')
        task,_=self.mark('terminal14-restored')
        assert task['chapterId']==14 and not self.observe()['tracked']
        assert not {x['id'] for x in task['tasks']}.intersection(config('TaskChapter')['15']['TaskIDs'])

    check_dialogue=Route.check_dialogue
    close=Route.close
    hit=Route.hit
    ready=Route.ready

if __name__=='__main__':
    path,h=(ORIGINAL,HASH) if case=='all' else (MIGRATED,POST_HASH)
    if case in ('linked','fixed','sales','ring-sale','armor-sale'):
        path,h=RECRUITED,DRAW_HASH
    sys.argv.extend(['--checkpoint',str(path),'--sha256',h,'--origin','MW054 R3 historical, '+case])
    main(History,'MW078/history')
