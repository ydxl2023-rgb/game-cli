"""Protected player route for the first six chapters. Offline unless --execute is explicit."""
import argparse
from collections import Counter
from datetime import datetime, timezone
import json
from pathlib import Path
import signal
import sys
import time
import traceback

from prepare_route import ROOT, HERE, gear, digest
from cases import table, use_offer, open_auction, purchase
from equipment_batch import EquipmentReview
from runner import BACKUP, FFMPEG, protect_current_user, verify_original, read
from search_cases import active
sys.path.insert(0,str(HERE.parent/'late'))
from late import Late, available

AUTOMATIC = {60003,60004,60112,60113,60114,60218}
CHAPTERS = read(ROOT/'research/config-study/tables/tbchaptertask.json')[:6]
IDS = [i for c in CHAPTERS for i in c['TaskId']]
TASKS = table('Task')
CALL = table('RecruitStep')
RECIPES = table('BlacksmithRecipe')
KEY = 'task.taskcollectionentity.chapterid'
RUNDIR = ROOT/'client/Library/GameCLI/MW054/natural-r2'


def task(data, identity):
    return next(row for row in data['tasks'] if row['id'] == identity)


def claimed(data):
    return {row['id'] for row in data['tasks'] if row['status']=='Claimed'}


class Route(Late):
    def mark(self,name):
        return self.save_point(f'{self.sequence:04}-prefix-{name}')

    def ready(self, name, identity=0):
        return json.loads(self.call('Chapter076Observer','Pointer',name,identity,False))

    def hit(self,name,identity=0,timeout=35):
        self.wait(lambda:self.ready(name,identity), 'top raycast '+name, timeout)
        pointer = self.note('pointer-'+name.replace('/','-'),json.loads(self.call('Chapter076Observer','Pointer',name,identity,True)))
        assert pointer and pointer['accepted'] and pointer['stamp']>2**53
        self.marks.append(pointer)
        time.sleep(.26)
        return pointer

    def save_point(self, label):
        prefs = json.loads(self.call('MiniwowChapterProbe','CapturePreferences'))
        self.save(label+'-natural-preferences',prefs)
        path = self.output/(label+'-natural-preferences.json')
        self.save(label+'-origin',dict(source=str(self.output),sha256=digest(path),candidate=self.arguments.candidate,
                                        chapter=json.loads(prefs[KEY])['chapterId'] if KEY in prefs else None,syntheticFields=[]))
        print('checkpoint',path,flush=True)
        return path

    def check_dialogue(self, data, allowed=('ContinueClick',)):
        buttons = {b['name'] for b in data['buttons'] if b['interactable']}
        for name in allowed:
            if name in buttons and self.ready(name):
                self.note('line',data)
                self.hit(name)
                time.sleep(.35)
                return True
        return False

    def until(self, test, label, options=('ContinueClick',), timeout=70):
        def read_state():
            current=self.observe()
            if test(current):
                return current
            self.check_dialogue(current,options)
        return self.wait(read_state,label,timeout)

    def close(self):
        for _ in range(4):
            now=self.observe()
            if now['input'] and self.ready('TaskClick'):
                return
            if self.check_dialogue(now,('ContinueClick','CloseClick','BackClick')):
                continue
            break

    def reach(self, name, options=('ContinueClick',), timeout=60):
        return self.until(lambda s: self.ready(name), 'available '+name,options,timeout)

    def phase(self, name, water=None):
        data=self.wait(lambda:s if (s:=self.observe())['phase']==name else None, name, 100)
        self.note(name,data)
        if water is not None:
            assert data['water']==water
        return data

    def fresh(self):
        from stick import fetch,go
        if not self.arguments.resume:
            with (RUNDIR/'fresh.json').open('x',encoding='utf8') as stream:
                json.dump(dict(root=str(self.output),candidate=self.arguments.candidate),stream)
        with self.video('opening'):
            if self.arguments.resume:
                prefs=read(self.arguments.resume)
                village=json.loads(prefs['home.homeentity.village'])
                assert not village['heroId'] and not village['receipts'] and not village['buildings']
                assert not village['recruit']['randomInitialized'] and not village['recruit']['regularCount']
                assert KEY not in prefs and 'home.homeentity.opening' not in prefs
                self.call('MiniwowPrebattleProbe','PrepareReplay',str(self.output/'pre-restore.json'))
                self.call('MiniwowPrebattleProbe','RestoreUser',str(self.arguments.resume))
                assert json.loads(self.call('MiniwowChapterProbe','CapturePreferences'))==prefs
            else:
                self.call('MiniwowPrebattleProbe','PrepareReplay',str(self.output/'new-player-checkpoint.json'))
            self.call('MiniwowSessionProbe','ClickStart')
            self.wait_read(lambda:self.call('MiniwowPrebattleProbe','IsOpeningReady').lower()=='true','opening loaded',90)
            initial=self.phase('Movie')
            assert not initial['save']['heroId'] and not initial['save']['receipts'] and not initial['save']['buildings']
            assert not claimed(initial)
            self.note('movie-at-start',json.loads(self.call('MiniwowChapterProbe','ObserveMovies')))
            self.hit('SkipClick')
            self.hit('ConfirmClick')
            self.phase('Introduction')
            time.sleep(.6)
            self.hit('DialogueSkipClick')
            self.phase('FetchWater')
            time.sleep(2.1)
            fetch(self)
            self.phase('CarryWater',10)
            self.hit('TaskClick')
            time.sleep(1.9)
            self.phase('CarryWater',10)
            go(self,'RescueClick')
            self.phase('Thanks')
            time.sleep(.55)
            self.hit('DialogueSkipClick')
            self.phase('Claim')
            time.sleep(1.7)
            self.receive(60001,initial)
            self.phase('FetchSecondWater')
            go(self,'ResourceClick')
            self.phase('CarryHotelWater')
            go(self,'RescueClick')
            self.phase('HotelThanks',5)
            time.sleep(.55)
            self.hit('DialogueSkipClick')
            self.phase('CarryHospitalWater')
            go(self,'RescueClick')
            before=self.phase('SecondClaim')
            time.sleep(1.7)
            self.receive(60002,before)
            before=self.phase('ClearDebris')
            go(self,'ClearClick')
            self.phase('RescuePerson')
            go(self,'ClearClick')
            self.phase('AwaitRecruit')
            self.receive(60003,before)
            before=self.observe()
            self.reach('RecruitClick')
            self.hit('RecruitClick')
            self.hit('RecruitCloseClick')
            self.receive(60004,before)
            self.reach('RepairClick')
            self.save_point('opening')

    def receive(self, identity, origin):
        automatic=identity in AUTOMATIC
        target='Claimed' if automatic else 'Completed'
        before=self.until(lambda s:task(s,identity)['status']==target, 'actual '+str(identity)+' '+target,
                          ('RecruitCloseClick','RecruitClick','ContinueClick','FractureClick','BrotherClick','HornClick'),150)
        if automatic:
            after=before
            before=origin
        else:
            self.note('pending-'+str(identity),before)
            assert identity not in before['save']['receipts']
            if before['tracked']==identity and self.ready('ClaimClick'):
                self.hit('ClaimClick')
            else:
                self.close()
                self.until(lambda s:s['tracked']==identity and self.ready('TaskClick'),'HUD '+str(identity),
                           ('ContinueClick','CloseClick','BackClick'))
                before=self.note('before-hand-'+str(identity),self.observe())
                assert before['tracked']==identity and task(before,identity)['status']=='Completed'
                self.hit('TaskClick')
            after=self.wait(lambda:s if identity in claimed(s:=self.observe()) else None,'manual receipt '+str(identity),15)
        self.note('collected-'+str(identity),after)
        assert identity not in claimed(before)
        expected=Counter()
        for row in TASKS[str(identity)]['Rewards'] or []:
            expected[str(row['Id'])]+=row['Num']
        actual = {k:after['save']['items'].get(k,0)-before['save']['items'].get(k,0) for k in expected}
        receipts=after['save']['receipts'].count(identity)
        record=dict(task=identity,automatic=automatic,expected=dict(expected),observed=actual,receiptCount=receipts,
                    successor=after['tracked'],chapter=after['chapter'],requiresIndependentLedgerReview=True)
        with (self.output/'claims.jsonl').open('a',encoding='utf8') as stream:
            stream.write(json.dumps(record)+'\n')
        print(record,flush=True)
        if expected:
            assert receipts==1
        if identity in (60217,60329,60432,60756):
            page=json.loads(self.call('Chapter076Observer','Page'))
            if page['popup']:
                self.note('chapter-reward',page)
                self.hit('CloseClick')
            self.reach('FeatureCloseClick',timeout=45)
            self.note('feature-open',self.observe())
            time.sleep(1.3)
            self.hit('FeatureCloseClick')
            self.wait(lambda:not self.ready('FeatureCloseClick'),'feature dismissed',12)
            self.note('feature-closed',self.observe())
        if identity==60753:
            if 138 not in before['save']['recruit']['heroes'] or self.ready('CloseClick'):
                self.hit('CloseClick',timeout=35)
            assert 138 in self.observe()['save']['recruit']['heroes']
        time.sleep(.55)

    def jump(self, identity):
        self.close()
        data=self.until(lambda s:self.ready('TaskClick'),'HUD ready')
        assert data['tracked']==identity and task(data,identity)['status']=='Active'
        self.hit('TaskClick')

    def buy(self, offer, quantity=1):
        use_offer(self,offer)
        if offer in (6001,6006):
            assert quantity==1
            row=table('ShopGoods')[str(offer)]
            before=self.note('offer-before',self.observe())['save']
            self.hit('ConfirmClick')
            after=self.note('offer-purchased',self.observe())['save']
            item=str(row['ItemID'])
            assert after['items'][item]-before['items'].get(item,0)==row['Amount']
            for currency,price in zip(row['CurrencyIDs'],row['Prices'],strict=True):
                assert before['items'][str(currency)]-after['items'].get(str(currency),0)==price
            assert after['shopPurchases'][str(offer)]-before['shopPurchases'].get(str(offer),0)==1
            time.sleep(1.6)
            return
        for _ in range(quantity-1):
            self.press('UIShopPurchase','PlusClick')
        pointer=self.press('UIShopPurchase','ConfirmClick')
        purchase(self,pointer,offer,quantity)

    def deploy(self):
        self.close()
        self.press('UIHomeEntry',identity=402)
        self.hit('DeployClick')
        self.hit('FastClick')
        formation=self.note('actual-deployment',self.parsed('Deployment'))
        roster=[slot['ownedHeroId'] for slot in formation['savedDeployment']['slots']]
        assert roster and len(set(roster))==len(roster)
        self.hit('CloseClick')
        self.until(lambda s:s['input'] and self.ready('TaskClick'),'deployment returned home',('CloseClick',))
        return roster

    def fixed(self, stage, gather_only=False):
        self.close()
        def page():
            return json.loads(self.call('Chapter076Observer','Page'))
        if page()['fingers']:
            self.hit('Main/MainPage/ExploreBtn')
            self.wait(lambda:page()['map'],'guided map ready',35)
            self.hit('Level/ExploreMapPage/BossLayer/101001/Button')
            index=table('ExploreArea')['1']['BossIDs'].index(stage)
            self.hit('Level/BossListPage/List/'+str(index))
            self.note('guided-stage',self.wait(lambda:v if (v:=page()) and not v['masks'] and
                      any(row['stageId']==stage and row['Selected'] for row in v['stage'])
                      else None,'selected guided stage',25))
        else:
            self.button('MapClick')
            self.button('StageClick')
            self.select_stage(stage)
        self.hit('GatherClick')
        gathering=self.note('gathered',self.wait(lambda:s if (b:=(s:=self.route()).get('departure')) and
                      b['interactable'] and b['hitOwnsCenter'] else None, 'real gathering '+str(stage),120))
        assert gathering['stageId']==stage
        if gather_only:
            assert self.note('gather-return',self.parsed('ClickGatheringBack'))['accepted']
        else:
            assert self.note('departure',self.parsed('ClickDeparture'))['accepted']
            self.wait(lambda:self.route()['ready'],'battle playback',100)
            self.hit('ContinueClick')
            self.wait(lambda:(b:=self.parsed('HeroBattleReturn',False)) and b['active'] and b['interactable'] and
                      b['hitOwnsCenter'],'settlement return',540)
            self.note('fixed-settlement',self.route())
            assert self.note('battle-return',self.parsed('HeroBattleReturn',True))['accepted']
        self.wait(lambda:not self.route()['active'] and self.observe()['input'],'real town',80)
        save=self.note('battle-result',self.observe())['save']
        if not gather_only:
            assert save['lastFight']['attemptId']==gathering['attemptId'] and save['lastFight']['won']
            assert stage in save['passedStages'], ('actual battle not won',stage)

    def upgrade(self, level):
        definition=table('HomeSettlement')[str(level)]
        before=self.observe()['save']
        assert before['settlementLevel']==level-1
        assert not definition['RequiredBossID'] or definition['RequiredBossID'] in before['passedStages']
        self.hit('LeaderPlate')
        self.hit('UpgradeClick')
        after=self.until(lambda s:s['save']['settlementLevel']==level,'village '+str(level))['save']
        key=str(definition['CostItemID'])
        assert before['items'][key]-after['items'].get(key,0)==definition['Cost']
        self.reach('ResultCloseClick')
        self.hit('ResultCloseClick')

    def draw(self, identity, total):
        self.jump(identity)
        entrance=('ContinueClick','HornClick','RecruitClick','RecruitCloseClick')
        starters={r['ID'] for r in table('RecruitHero').values() if r['TaskID']>0}
        while True:
            data=self.note('recruit-before',self.observe())['save']
            n=data['recruit']['regularCount']
            if n>=total:
                break
            self.until(lambda s:self.ready('DrawClick') or self.ready('AgainClick'),
                       'actual recruit entrance',entrance)
            data=self.note('pool-ready',self.observe())['save']
            rec=data['recruit']
            assert rec['regularCount']==n and not rec['pendingCall']
            dynamic=starters<=set(rec['heroes'])
            again=dynamic and bool(rec['callDrawn'])
            button='AgainClick' if again else 'DrawClick'
            currency,price=('70008',80) if again else ('81001',1)
            assert data['items'].get(currency,0)>=price
            if dynamic:
                assert rec['callMultiplier']==1
            self.hit(button)
            paid=self.note('recruit-actual',self.observe())['save']
            result=paid['recruit']
            token=result['pendingCallReceipt']
            assert result['regularCount']==n+1 and token and result['pendingCall']
            assert set(result['callReceipts'])-set(rec['callReceipts'])=={token}
            assert data['items'][currency]-paid['items'].get(currency,0)==price
            if any(r.get('callReceipt')==token for r in result['pendingRewards']):
                self.reach('CloseClick',timeout=55)
                self.hit('CloseClick')
                assert self.observe()['save']['recruit']['pendingCallReceipt']==token
            self.reach('ResultCloseClick',timeout=80)
            self.hit('ResultCloseClick')
            self.until(lambda s:not s['save']['recruit']['pendingCall'],'actual recruit acknowledged')
            if self.ready('PopupCloseClick'):
                self.hit('PopupCloseClick')
        if identity in (60327,60753):
            assert starters<=set(data['recruit']['heroes'])
        self.close()

    @staticmethod
    def wallet(saved,hero):
        return saved['heroGold'] if hero==saved['heroId'] else saved['heroGoldById'].get(str(hero),0)

    @staticmethod
    def white_weapon(hero):
        trade=table('BlacksmithHero')[str(hero)]['Trade']
        return next(row for row in RECIPES.values() if row['BuildingID']==60002 and
                    row['Slot']==1 and row['Trade']==trade and row['Tier']==1 and row['Quality']==0)

    def prepare_task(self,identity):
        # battle() owns its MP4. Finish every segment before opening the next.
        if identity in (60330,60437):
            with self.video('formation-'+str(identity)):
                self.deploy()
            self.random_fight(identity)
            return
        buyers={60434:[139],60435:[133],60540:[125,127,129,133,139,143]}
        if identity==60755:
            # The seventh deployed hero can differ after actual dynamic recruitment.
            save=self.observe()['save']
            roster=[row['ownedHeroId'] for row in save['deployment']['slots']]
            missing=[hero for hero in roster if str(hero) not in save['blacksmith']['equipped']]
            self.seventh_buyer=138 if 138 in missing else next(iter(missing))
            buyers[identity]=[self.seventh_buyer]
        for hero in buyers[identity]:
            save=self.observe()['save']
            if str(hero) in save['blacksmith']['equipped']:
                continue
            price=self.white_weapon(hero)['Price']
            required=sum(row['Amount'] for row in table('BlacksmithCost').values()
                         if row['RecipeID']==self.white_weapon(hero)['ID'] and row['ItemID']==76002)
            while save['items'].get('76002',0)<required and not any(
                    item['recipeId']==self.white_weapon(hero)['ID'] for item in save['blacksmith']['shelf']):
                self.random_fight(identity)
                save=self.money()
            while self.wallet(save,hero)<price:
                roster=[row['ownedHeroId'] for row in save['deployment']['slots']]
                if hero not in roster:
                    raise RuntimeError(('unfunded buyer outside formation',hero,roster))
                before=self.wallet(save,hero)
                self.random_fight(identity)
                save=self.observe()['save']
                if self.wallet(save,hero)<=before:
                    raise RuntimeError(('no personal net income from paid attempt',hero,save['lastFight']['attemptId']))

    def collect_tax(self):
        before=self.observe()['save']
        self.hit('ReceiveButton')
        after=self.note('tax-received',self.until(lambda s:s['save']['tax']['collections']==
            before['tax']['collections']+1,'manual tax receipt',(),25))['save']
        assert after['items']['70001']-before['items'].get('70001',0)==before['tax']['balance']
        self.hit('CloseClick')

    def random_fight(self, identity):
        label=f'{identity}-{self.sequence:04}'
        found=available(self.money())
        if not found:
            prior=self.group
            found=self.discover()
            self.group=prior
        self.horn()
        target=next((k for k,v in found.items() if v['defId']==1),next(iter(found)))
        source=self.note('before-encounter',self.observe())['save']
        definition=table('ExploreRandomEvent')[str(source['explore']['randomEvents'][target]['defId'])]
        if source['items'].get('83008',0)<definition['CostAmount']:
            raise RuntimeError('Need real horn recovery before the next encounter')
        event,report,terminal=self.battle('random-'+label,target)
        assert event==target
        keys=[k for k,v in terminal['tax']['entries'].items() if v['attemptId']==report['attemptId']
              and (v['tax'] or v['materials'])]
        with self.video('delivery-'+label):
            delivered=self.wait(lambda:s if (s:=self.observe()['save']) and
                all(s['tax']['entries'][k]['submitted'] for k in keys) else None,'actual tax point delivery',250)
            self.note('tax-transport',delivered)
            assert report['won'], ('natural loss',event,report['attemptId'])
            if identity!=60330 and delivered['tax']['balance']:
                self.walk_to(60020)
                self.hit('TaxClick')
                self.collect_tax()
            before=self.observe()['save']
            self.event('event-reward-'+label,event)
            self.wait(lambda:self.observe()['save']['explore']['randomEvents'][event]['status']==3,'event collected',35)
            after=self.note('event-collected',self.observe())['save']
            for item,amount in zip(definition['RewardItemIDs'],definition['RewardAmounts'],strict=True):
                assert after['items'][str(item)]-before['items'].get(str(item),0)==amount
            self.hit('CloseClick')
            self.wait(lambda:self.observe()['input'],'event return home',30)

    def weapon(self, hero):
        before=self.observe()['save']
        if str(hero) in before['blacksmith']['equipped']:
            return
        definition=self.white_weapon(hero)
        recipe=definition['ID']
        assert self.wallet(before,hero)>=definition['Price']
        item=next((piece for piece in before['blacksmith']['shelf'] if piece['recipeId']==recipe
                   and not piece.get('locked')),None)
        costs={v['ItemID']:v['Amount'] for v in table('BlacksmithCost').values() if v['RecipeID']==recipe}
        copper=costs.get(76001,0)-before['items'].get('76001',0)
        if not item and copper>0:
            open_auction(self)
            self.buy(6011,copper)
            self.press('UIShop','CloseClick')
            gear.wait_home(self,'UIShop')
        gear.open_forge(self,60002)
        if not item:
            item=gear.produce(self,recipe)
        self.press('UIBlacksmith','HeroClick')
        self.press('UIBlacksmithHero','DealClick',hero)
        self.press('UIDealItem','DealButton',item['id'])
        self.press('UIBlacksmithConfirm','ConfirmClick',click=False)
        self.call(gear.PROBE,'ConfigureOwner','runtime.village.purchase')
        trace=self.output/f'{self.group}-{hero}-counter.jsonl'
        def cleaned():
            snapshot=json.loads(self.call(gear.PROBE,'Snapshot'))
            worn=snapshot['economy']['blacksmith']['equipped'].get(str(hero))
            views=snapshot['purchaseViews']
            if worn and worn['id']==item['id'] and not snapshot['purchases'] and views and all(
                    str(hero) not in view['fields'][field] for view in views for field in ('visuals','results')):
                return snapshot
        try:
            self.call(gear.PROBE,'Start',str(trace.resolve()))
            pointer=self.note('reserve-'+str(hero),json.loads(self.call(gear.PROBE,'ConfirmAndClose')))
            assert pointer['confirm']['accepted'] and pointer['close']['accepted']
            order=next(p for p in pointer['confirm']['after']['purchases'] if p['heroId']==hero)
            assert not order['committed'] and order['equipmentId']==item['id']
            self.note('counter-retired',self.wait(cleaned,'actual equipment trade and feedback',170))
        finally:
            self.call(gear.PROBE,'Stop')
        after=self.note('equipped-'+str(hero),self.observe())['save']
        assert after['blacksmith']['equipped'][str(hero)]['id']==item['id']
        assert after['blacksmith']['revenue']-before['blacksmith']['revenue']==definition['Price']
        assert self.wallet(before,hero)-self.wallet(after,hero)==definition['Price']
        gear.collect(self,60002)

    def craft_card(self,identity):
        owner,product,material=('Hospital',77101,77001) if identity==60103 else ('Inn',77111,77011)
        def ready():
            v=json.loads(self.call('CompletionReviewObserver','CraftReady',owner,product))
            b=v.get('button') or {}
            return v if b.get('ownsRaycast') and b.get('interactable') and v['vmSelectInteractable'] else None
        view=self.note('material-ready',self.wait(ready,'actual material '+owner,45))
        time.sleep(1.55)
        self.note('material-guide',json.loads(self.call('Chapter076Observer','Page')))
        self.cli('screenshot','--dst',str(self.output/(owner+'-guide.png')))
        assert view['materialStock']>=view['materialCount'] and view['materialId']==material
        order=self.note('craft',json.loads(self.call('CompletionReviewObserver','Craft',owner,product)))
        assert order['pointer']['accepted']
        a,b=order['before']['items'],order['after']['items']
        assert a[str(material)]-b.get(str(material),0)==view['materialCount']
        assert b[str(product)]-a.get(str(product),0)==view['outputCount']
        time.sleep(3.8)

    def act(self, identity, start):
        if identity in (60101,60107):
            if not self.ready('RepairClick'):
                self.jump(identity)
            self.until(lambda s:task(s,identity)['status']=='Completed' or self.ready('ConfirmClick') or self.ready('RepairClick'),'repair entrance')
            if task(self.observe(),identity)['status']=='Active':
                self.hit('ConfirmClick' if self.ready('ConfirmClick') else 'RepairClick')
        elif identity in (60102,60108):
            self.jump(identity)
            self.buy(6001 if identity==60102 else 6006)
        elif identity in (60103,60109):
            self.jump(identity)
            self.craft_card(identity)
        elif identity==60110:
            if not self.ready('RestClick'):
                self.jump(identity)
            self.hit('RestClick')
            self.hit('HeroRestClick',start['save']['heroId'])
            self.hit('HeroesCloseClick')
            self.note('first-meal',self.until(lambda s:task(s,identity)['status']=='Completed',
                                              'actual first meal consumed',(),95))
        elif identity in (60104,60105):
            # The actual service, return and next departure are asynchronous.
            return
        elif identity in (60111,60220,60329,60543,60756):
            if identity == 60329:
                self.deploy()
            self.jump(identity)
            time.sleep(.9)
            self.note('stage-guide',json.loads(self.call('Chapter076Observer','Page')))
            self.fixed({60111:101001,60220:101002,60329:101002,60543:101003,60756:101004}[identity],identity==60220)
        elif identity==60212:
            self.jump(identity)
            self.until(lambda s:task(s,identity)['status']=='Completed','real hospital revenue')
        elif identity in (60219,60327,60753):
            self.draw(identity,TASKS[str(identity)]['FinishValue'])
        elif identity in (60325,60651):
            self.upgrade(2 if identity==60325 else 3)
        elif identity in (60432,10010):
            if not start['save']['buildings'].get('60002'):
                self.jump(identity)
                self.until(lambda s:self.ready('ConfirmClick'),
                           'forge repair control',('ForgeClick',))
                self.hit('ConfirmClick')
                paid=self.until(lambda s:s['save']['buildings'].get('60002',0)==1,'real repair')
                self.note('forge-repaired',paid)
                setting=table('BlacksmithSetting')['60002']
                currency=str(setting['RepairCurrencyID'])
                assert start['save']['items'][currency]-paid['save']['items'].get(currency,0)==setting['RepairCost']
                self.shop_result(60002,1,start['save'])
            if identity==10010:
                return
            current=self.observe()
            if any(row['id']==10010 and row['status']!='Claimed' for row in current['tasks']):
                self.receive(10010,current)
                assert self.observe()['save']['receipts'].count(10010)==1
            self.jump(identity)
            self.hit('ForgeClick')
            for line in [r['Content'] for r in read(ROOT/'research/config-study/tables/tbconversation.json')
                         if r['GroupID']==3036]:
                self.note('complete-line',self.wait(lambda:s if (s:=self.observe()) and any(t['name']=='Dialogue'
                    and t['text']==line for t in s['texts']) else None,'actual blacksmith line',45))
                self.hit('ContinueClick')
        elif identity==60218:
            self.jump(identity)
            self.reach('FractureClick',('ContinueClick','HornClick','RecruitClick','RecruitCloseClick'))
            self.hit('FractureClick')
        elif identity in CALL_IDS:
            self.jump(identity)
            if identity==60644:
                self.until(lambda s:task(s,identity)['status']=='Completed','griffin conversation',
                           ('ContinueClick','HornClick'))
        elif identity==60431:
            self.wait(lambda:self.observe()['save']['tax']['balance']>0,'real tax balance',180)
            self.jump(identity)
            self.until(lambda s:self.ready('ReceiveButton'),'tax page',('TaxClick',))
            self.collect_tax()
        elif identity in (60434,60435):
            self.weapon({60434:139,60435:133}[identity])
        elif identity==60755:
            self.weapon(self.seventh_buyer)
        elif identity==60540:
            for hero in (125,127,129,133,139,143):
                self.weapon(hero)
        elif identity==60754:
            assert len(self.deploy())>=TASKS[str(identity)]['FinishValue']
        else:
            raise RuntimeError(('unmapped task',identity))

    def run_chain(self):
        if self.arguments.resume and KEY in read(self.arguments.resume):
            self.enter(self.arguments.resume)
        else:
            self.load_observer()
            self.fresh()
        start=self.observe()
        assert {60001,60002,60003,60004} <= claimed(start)
        self.advance()

    def advance(self):
        from control import choose
        while True:
            try:
                return self.remaining_tasks()
            except RuntimeError as error:
                if not choose(self,error):
                    raise
                self.save_point(f'operator-{self.sequence:04}')

    def remaining_tasks(self):
        seen=set()
        while True:
            data=self.observe()
            remaining=set(IDS)-claimed(data)
            if not remaining:
                assert data['chapter']==7
                self.save_point('prefix-done')
                self.note('prefix',data)
                return
            identity=data['tracked']
            assert identity in remaining or identity==10010, (identity,remaining)
            assert identity not in seen, identity
            seen.add(identity)
            self.group=str(identity)
            print('Task',identity,flush=True)
            self.note('before',data)
            if identity in (60330,60437,60434,60435,60540,60755) and data['status']=='Active':
                self.prepare_task(identity)
                data=self.observe()
            with self.video('task-'+str(identity)):
                if data['status']=='Active':
                    self.act(identity,data)
                self.receive(identity,data)
                self.close()
            self.save_point(str(identity)+'-claimed')
            self.note('next',self.observe())
            if identity in (60111,60437,60756):
                self.login()
                self.full_restart()
                self.load_observer()
                restored=self.wait_read(lambda:s if (s:=self.observe())['input'] else None,'restored town',60)
                self.note('reloaded',restored)
                assert identity in claimed(restored) and restored['save']['receipts'].count(identity)==1


CALL_IDS={int(k) for k in CALL}


def main():
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--observer',default='check1')
    parser.add_argument('--manifest',type=Path)
    parser.add_argument('--sha256')
    parser.add_argument('--resume',type=Path)
    parser.add_argument('--execute',action='store_true')
    args=parser.parse_args()
    assert __debug__ and len(IDS)==len(set(IDS))==41
    assert FFMPEG.is_file() and FFMPEG.with_name('ffprobe.exe').is_file()
    folder=HERE/'cache'/(args.observer+'-route')
    review=read(folder/'review.json')
    args.observer=Path(review['dll'])
    assert digest(args.observer)==review['sha256']
    for key,val in {**review['sources'],**review['references']}.items():
        assert digest(ROOT/key)==val, ('Rebuild route observer',key)
    assert set(IDS)-set(IDS[:4])-CALL_IDS-{60101,60102,60103,60104,60105,60107,60108,60109,60110,60111,
        60212,60220,60325,60327,60329,60330,60431,60434,60435,60437,60540,60543,60651,60753,60754,60755,60756}==set()
    assert {int(k) for k,v in CALL.items() if v['AutoClaim']}|{60003,60004}==AUTOMATIC
    if not args.execute:
        print('offline only: observer hash, references, controls inventory and task membership checked')
        return
    assert args.manifest and digest(args.manifest)==args.sha256 and not BACKUP.exists()
    args.candidate=args.sha256
    args.mode='mainline-natural'
    args.height=1920
    args.safe_area=False
    if args.resume:
        checkpoint=args.resume=args.resume.resolve()
        assert checkpoint.parent.parent==RUNDIR.resolve() and checkpoint.name.endswith('-natural-preferences.json')
        origin=read(checkpoint.with_name(checkpoint.name.replace('-natural-preferences.json','-origin.json')))
        assert origin['sha256']==digest(checkpoint) and Path(origin['source']).resolve()==checkpoint.parent
        assert read(checkpoint.parent/'lineage.json')['root']==read(RUNDIR/'fresh.json')['root']
        if origin['candidate']!=args.candidate:
            assert origin['candidate']=='94eeeab841fa00eda5ce5911aef88824216eb1e600523f7a462262881aeb1d4f'
            assert origin['sha256']=='2eb9b38b176d3f9a102d41c50fa6c64ec5b91f9105b40937085489f26669e42d'
            assert checkpoint.name=='interrupted-natural-preferences.json'
            assert checkpoint.parent.name=='20261214-104119'
            assert digest(checkpoint.parent/'60102-claimed-natural-preferences.json')==origin['sha256']
    else:
        assert not (RUNDIR/'fresh.json').exists(), 'Use an exact same-run natural continuation, never reroll.'
    output=RUNDIR/datetime.now(timezone.utc).strftime('%Y%m%d-%H%M%S')
    output.mkdir(parents=True,exist_ok=False)
    print(output,flush=True)
    args.protection=Path(protect_current_user()['protection'])
    verify_original(args.protection)
    route=Route(args,output)
    route.save('lineage',dict(root=read(RUNDIR/'fresh.json')['root'] if args.resume else str(output),
                             source=str(args.resume),candidate=args.candidate,observer=review['sha256']))
    def cancel(sig,frame):
        raise KeyboardInterrupt(sig)
    signals=(signal.SIGBREAK,signal.SIGINT,signal.SIGTERM)
    for sig in signals:
        signal.signal(sig,cancel)
    try:
        route.start()
        route.run_chain()
    except BaseException:
        route.save('failure',traceback.format_exc())
        try:
            if route.call('MiniwowPrebattleProbe','IsOpeningReady').lower()=='true':
                route.note('at-failure',route.observe())
                route.save_point('interrupted')
                route.capture('interrupted')
        except BaseException:
            route.save('failure-observation',traceback.format_exc())
        raise
    finally:
        for sig in signals:
            signal.signal(sig,signal.SIG_IGN)
        route.cleanup()


if __name__=='__main__':
    main()
