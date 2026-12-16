"""Chapter 15+ extension of the protected continuous route. No synthesized receipts."""
import argparse
import json
import sys
import time
from collections import Counter
from pathlib import Path

sys.path.insert(0,str(Path(__file__).resolve().parents[1]/'tower-system'))
from access import Access, BASE, config, current, digest, execute, publish, read, roundtrip

from late import balance, check_delivery, equip, wallet, ready, require, NeedResources
from run076 import page, popup
from activities import Activities
from late_routes import LateRoutes

HISTORY=BASE/'Continuous/statue-R2-chapter/20261216-110635-ad2f8665/checkpoints'
SOURCES={
    'r10':(BASE/'Continuous/MW055-R9/20261216-132127-61c7ec17/checkpoints/00211.json',
           '0f010cc11c7f19b37919e6301b7f278ce4f79116532582b40a53f5ad013611cd'),
    'r9':(BASE/'Continuous/MW055-R8/20261216-131831-befe1d97/checkpoints/00004.json',
          'a00f0c36669e5979ef212297ac7fc5f896dc11b14bf544de6fe3b7a6c915ccf2'),
    'r8':(BASE/'Continuous/MW055-R7/20261216-131718-678bf123/checkpoints/00001.json',
          '7ff62a4edd2a28f4c55b400d9abb8de21efb020e1aef79de4a2f98391048b047'),
    'r7':(BASE/'Continuous/MW055-assist7/roster/preferences.json',
          'a918fc47212f2dcb6befb3e5948f0ed9fb406cf7a167a9dd5eacf0fb3fcca189'),
    'r6':(BASE/'Continuous/MW055-R5/20261216-121942-bbbbe6da/checkpoints/00081.json',
          '0f1d042495f92a5b994ac20d596e4d273a680a542f3ba2af28f040bbdcfa1d2d'),
    'r5':(BASE/'Continuous/MW055-R4/20261216-121206-613cd1e3/checkpoints/00027.json',
          '8c7a4f004770d9d0eed3d464b4058ee207825bbdaa130050ed502a6fb8ef34f4'),
    'r4':(BASE/'Continuous/MW055-R3-fast/20261216-115256-e664f1e1/checkpoints/00004.json',
          '2d0a0cc0c799cabbc1fabf8eef840b9ca9ed9f6465daa2ec782c36c8f5d5502a'),
    'fast':(BASE/'MW055/resource-copy/preferences.json',
            '18a62eae581f9a3befc78e4d023b852963ab6f7c9f5498df4296249bd44a168c'),
    'four':(BASE/'Continuous/tower-R1/20261216-094919-8042ff8a/checkpoints/00012.json',
            '1c594b5379bb46cae3141f451db68b35a1968f76b74b66b34225cdda2f4f72a6'),
    'resume':(BASE/'Continuous/MW055-R1/20261216-113411-6d7a58a3/checkpoints/00024.json',
              '7c5bba9829700841836c4784ea9ba482414154f1d65e1bf1e9115aa0982f658d'),
    'pending':(HISTORY/'00006.json','83640fc9970719cff2294ed96c835917a86c138466a9a0df6224267ca8176cf0'),
    'claimed':(HISTORY/'00007.json','a7373e3f2b610ed591cd5c6f6975adee25f444d547f5053db723762709fcd397'),
}
CHAPTERS={n:config('TaskChapter')[str(n)]['TaskIDs'] for n in range(15,27)}

class Mainline(Activities,LateRoutes,Access):
    def mark(self,label):
        raw=json.loads(self.call('MiniwowChapterProbe','CapturePreferences'))
        task,village=roundtrip(raw)
        old,previous=self.previous
        self.serial+=1
        path=self.checkpoints/f'{self.serial:05}.json'
        publish(path,raw)
        assert read(path)==raw
        chapter=task['chapterId']
        record=dict(label=label,path=str(path),parent=self.parent,sha256=digest(path),
                    chapter=chapter,receipts=village['receipts'],passed=village['passedStages'])
        self.journal('transactions',**record)
        self.note('checkpoint',record)
        print(label,chapter,record['sha256'],flush=True)
        assert old['chapterId']<=chapter<=min(26,old['chapterId']+1)
        receipts=Counter(village['receipts'])
        assert receipts>=Counter(previous['receipts']) and len(receipts)==len(village['receipts'])
        assert set(village['passedStages'])>=set(previous['passedStages'])
        assert Counter(village['fightReceipts'])>=Counter(previous['fightReceipts'])
        issued=[r['id'] for r in task['tasks']]
        assert len(set(issued))==len(issued)
        for n,ids in CHAPTERS.items():
            assert [i for i in issued if i in ids]==(ids if n<=chapter else [])
            if n<=chapter:
                for i in ids:
                    paid=current(task,i)['status']==2
                    assert receipts[i]==int(paid and bool(config('Task')[str(i)]['Rewards']))
                    assert n==chapter or paid
        for row in old['tasks']:
            if row['status']==2:
                assert current(task,row['id'])['status']==2
        self.parent=record['sha256']
        self.previous=task,village
        return task,village

    def picture(self,label):
        self.call('UnityEditorInternal.InternalEditorUtility','RepaintAllViews')
        time.sleep(.22)
        super().picture(label)

    def restore_draw(self):
        self.group=self.current_case="pending-recruit"
        _,before=self.previous
        token=before['recruit']['pendingCallReceipt']
        if not token:
            return
        if not self.heroes.call('Page','UIRecruitCall')['pages']:
            self.home()
            self.heroes.open_call()
        if self.money()['recruit']['pendingCall']:
            self.heroes.acknowledge(skip=True)
        self.heroes.close('UIRecruitCall')
        self.home()
        _,after=self.mark('acknowledged-draw')
        a,b=before['recruit'],after['recruit']
        assert not b['pendingCall'] and b['callReceipts'].count(token)==1
        for field in ('regularCount','callReceipts','callResults','heroes'):
            assert a[field]==b[field]
        for k in (81001,31137):
            assert balance(before,k)==balance(after,k)

    def parsed(self,member,*values):
        if member=='Navigation' and values==(60005,):
            return json.loads(self.call('ExploreReviewObserver','SanctuaryNavigation'))
        return super().parsed(member,*values)

    def sanctuary(self):
        with self.segment('sanctuary'):
            _,v=self.mark('before-sanctuary')
            if not v['buildings'].get('60005'):
                self.walk_to(60005)
                self.form('UIGraveyardEntry','RepairClick')
                self.wait(lambda:self.shown('UIGraveyard'),'graveyard panel',20)
                self.picture('before-repair')
                before=self.money()
                self.form('UIGraveyard','Repair')
                self.wait(lambda:self.shown('UIGraveyardUpgrade'),'building receipt',20)
                self.picture('sanctuary-built')
                _,after=self.mark('sanctuary-commit')
                assert after['buildings']['60005']==1 and balance(before,70001)-balance(after,70001)==1100
                self.form('UIGraveyardUpgrade','CloseClick')
                self.form('UIGraveyard','Close')
                self.home()
            waiting={k:r['visitId'] for k,r in v['graveyard']['visits'].items() if r['phase']!=4}
            def done():
                time.sleep(1.5)
                _,a=roundtrip(json.loads(self.call('MiniwowChapterProbe','CapturePreferences')))
                return all(a['healthPoints'][k]>0 and token in a['graveyard']['receipts']
                           and a['graveyard']['visits'][k]['phase']==4 for k,token in waiting.items())
            self.wait(done,'actual revival and exit',55)
            self.mark('revivals-finished')

    def enter(self,path):
        with self.video('login-copy'):
            self.login()
            assert not json.loads(self.call('MiniwowRuntimeProbe','Snapshot'))['instances']
            self.call('MiniwowPrebattleProbe','RestoreUser',str(path.resolve()))
            assert json.loads(self.call('MiniwowChapterProbe','CapturePreferences'))==read(path)
            self.call('MiniwowSessionProbe','ClickStart')
            self.wait_read(lambda:self.call('MiniwowPrebattleProbe','IsOpeningReady').lower()=='true','Home',60)
            self.load_observer()
            if self.previous[1]['recruit'].get('pendingCall'):
                self.restore_draw()
            self.home()
            self.inspect('issued')
            _,previous=self.previous
            _,v=self.mark('loaded')
            assert Counter(v['receipts'])==Counter(previous['receipts'])

    def restart(self):
        task,v=self.mark('before-restart')
        self.login()
        self.full_restart()
        self.load_observer()
        self.home()
        restored,after=self.mark('restarted')
        assert task['chapterId']==restored['chapterId']
        for key in ('receipts','totems','passedStages','buildings','buildingUpgradeReceipts'):
            assert v[key]==after[key],key
        self.inspect('restored')

    def redeploy(self):
        with self.video('eligible-roster'):
            self.pointer('OpenClick',owner='UIHomeEntry',identity=402)
            self.pointer('DeployClick')
            self.pointer('FastClick')
            self.pointer('CloseClick',owner='UIBattleDeployment',click=False)
            self.note('actual-deployment',self.parsed('Deployment'))
            self.pointer('CloseClick',owner='UIBattleDeployment')
            if self.shown('UIHero'):
                self.button('CloseClick')
            self.home()
            _,v=self.mark('redeployed')
            slots=v['deployment']['slots']
            ids={r['ownedHeroId'] for r in slots}
            require(len(ids)==len(slots) and {r['lane'] for r in slots}=={1,2,3}
                    and all(v['healthPoints'].get(str(h),1)>0 for h in ids),'Unavailable formation')
            print('eligible deployment',sorted(ids),flush=True)

    def mine(self,task,stage):
        self.redeploy()
        with self.video('guided-mine'):
            self.jump(task)
            self.hit('Main/MainPage/ExploreBtn')
            self.hit('Level/ExploreMapPage/BossLayer/'+str(config('ExploreArea')['2']['BossIDs'][0])+'/Button')
            self.pointer('Level/BossListPage/List/'+str(config('ExploreArea')['2']['BossIDs'].index(stage)),scroll=True)
            self.wait(lambda:not self.progress()['masks'],'guide release',12)
            self.pointer('GatherClick',owner='UIBattleEntry')
            gathering=self.note('mine-gather',self.wait(lambda:s if (b:=(s:=self.route()).get('departure'))
                and b['interactable'] and b['hitOwnsCenter'] else None,'mine gathering',120))
            assert gathering['stageId']==stage and current(self.progress(),task)['status']=='Active'
            assert self.parsed('ClickDeparture')['accepted']
            self.battle_wait(lambda:self.route()['ready'],'battle playback',100)
            self.hit('ContinueClick')
            self.battle_wait(lambda:(b:=self.parsed('HeroBattleReturn',False)) and b['active']
                and b['interactable'] and b['hitOwnsCenter'],'settlement return',540)
            self.note('fixed-settlement',self.route())
            self.picture('mine-settlement-'+str(stage))
            assert self.parsed('HeroBattleReturn',True)['accepted']
            self.wait(lambda:not self.route()['active'],'fight unloaded',80)
            self.home()
            return gathering['attemptId']

    def progress_task(self,i):
        from late import balance
        row=config('Task')[str(i)]
        if i in (61601,61604,61607,61903,61906,61909,62303,62306,62309):
            shop=row['Param1']
            with self.segment('shop-'+str(shop)):
                before=self.money()
                self.jump(i)
                self.wait(lambda:self.shown('UIBlacksmith'),'guided equipment store',60)
                self.form('UIBlacksmith','UpgradeClick')
                self.shop_result(shop,row['FinishValue'],before)
        elif row['Param1'] in config('ExploreArea')['2']['BossIDs']:
            stage=row['Param1']
            _,before=self.mark('pre-mine')
            assert stage not in before['passedStages']
            attempt=self.mine(i,stage)
            _,after=self.mark('settlement')
            assert after['lastFight']['attemptId']==attempt and attempt not in before['fightReceipts']
            assert after['fightReceipts'].count(attempt)==1
            if not after['lastFight']['won']:
                assert stage not in after['passedStages']
                self.note('defeat',dict(stage=stage))
                return False
            assert stage in after['passedStages']
            if stage==102002:
                assert balance(after,83004)-balance(before,83004)==1
        elif i in (61701,61901,62101,62301,62501):
            with self.segment('area-level'):
                before=self.money()
                self.jump(i)
                self.hit('Main/MainPage/ExploreBtn')
                self.hit('Level/ExploreMapPage/ExploreLevelBtn')
                self.hit('Level/ExploreUpgradeLevelPage/UpgradeBtn')
                self.form('UIExploreLevelTips','CloseClick',True)
                self.form('UIExploreLevel','CloseClick')
                self.pointer('CloseClick',owner='UIBattleEntry')
                self.home()
                assert balance(before,83004)-balance(self.money(),83004)==1
        elif i in (61706,62111,62505):
            with self.segment('settlement'):
                self.jump(i)
                self.hit('Main/MainPage/LeaderCom')
                self.hit('Main/GuildMainPage/UpgradeBtn')
                self.button('ResultCloseClick')
                if self.shown('UIHomeSettlement'):
                    self.form('UIHomeSettlement','CloseClick')
                self.home()
        elif i in (61707,62112):
            while self.money()['recruit']['regularCount']<row['FinishValue']:
                self.draw()
        elif i in (61708,62113,62507):
            while len(({self.money()['heroId']}|set(self.money()['recruit']['heroes']))&ready)<row['FinishValue']:
                require(balance(self.money(),81001)>0,'No whistle left for eligible recruits')
                self.draw()
            if options.route in ('r7','r8','r9'):
                v=self.money()
                eligible=({v['heroId']}|set(v['recruit']['heroes']))&ready
                require(sum(v['healthPoints'].get(str(h),1)>0 for h in eligible)>=row['FinishValue'],'Need recovery')
            with self.segment('deploy'):
                self.jump(i)
                self.hit('Main/MainPage/Tabs/0')
                self.hit('Hero/DeployHeroPage/deployBtn')
                self.button('FastClick')
                self.note('formation',self.parsed('Deployment'))
                self.pointer('CloseClick',owner='UIBattleDeployment')
                if self.shown('UIHero'):
                    self.button('CloseClick')
                self.home()
            require(current(self.progress(),i)['status']=='Completed','Inspect actual deployment')
        elif i in (62102,62302,62107,62608,62609,62610):
            return self.late_task(i)
        elif i in (61801,62401,61802,62402,62002,62202,62001,62201,62601,62602):
            return self.activity(i)
        elif row['SourceConditionType']==72:
            self.gear(i)
        else:
            raise NeedResources('Missing route for '+str(i))
        self.mark('progress-'+str(i))
        return True

    def layouts(self):
        with self.video('layouts',resize=True):
            try:
                for height in (1920,2160,2340,2400):
                    self.call('MiniwowHomeProbe','SetResolution',1080,height)
                    self.wait(lambda:page(self)['height']==height,'size')
                    self.pointer('TaskChapterPlate')
                    self.wait(lambda:page(self)['chapter'],'visible chapter')
                    self.note('insets',json.loads(self.call('EquipmentReviewObserver','ApplySafeArea',height==2400)))
                    time.sleep(.8)
                    view=self.note('geometry-'+str(height),page(self))
                    assert view['width']==1080 and view['height']==height
                    self.picture('geometry-'+str(height))
                    if height==2400:
                        self.note('scroll',self.call('Chapter076Observer','Scroll','Chapters',-3))
                        time.sleep(.6)
                        self.note('scroll-result',page(self))
                    self.pointer('BackClick',owner='UIChapterTask')
                    self.wait(lambda:self.progress()['input'],'input')
                self.pointer('OpenClick',owner='UIHomeEntry',identity=404)
                self.pointer('Enter',owner='UIArena')
                self.pointer('Challenge',owner='UIArena',click=False)
                for height in (2400,1920,2400,1920):
                    self.call('MiniwowHomeProbe','SetResolution',1080,height)
                    time.sleep(1)
                    self.note('rank-'+str(height),self.observe_page('UIArena'))
                    self.picture('rank-'+str(self.sequence))
                self.pointer('RankExit',owner='UIArena')
            finally:
                self.call('MiniwowHomeProbe','SetResolution',1080,1920)
                time.sleep(.8)
        self.home()

    def dungeon(self,desired):
        # Only a task-required quality fight is permitted in the assisted test.
        assert desired in (6,7)
        target={6:62302,7:62102}[desired]
        assert current(self.progress(),target)['status']=='Active'
        def available():
            return {k:v for k,v in self.money()['explore']['randomEvents'].items()
                    if v['areaId']==2 and v['status']==0}
        found=available()
        if not found:
            self.mark('awaiting-discovery')
            try:
                found=self.wait(available,'natural discovery in area 2',210)
            except RuntimeError as error:
                if 'Timed out: natural discovery' not in str(error):
                    raise
                raise NeedResources('No new event after 210s of ordinary exploration')
        self.redeploy()
        self.horn()
        identity=next(key for key,a in found.items() if a['defId']==desired)
        label=f'{self.sequence:04}-encounter'
        event,report,terminal=self.battle(label,identity)
        assert event==identity
        self.mark('paid-battle')
        with self.segment('return-tax'):
            entries={k:v for k,v in terminal['tax']['entries'].items() if v['attemptId']==report['attemptId']}
            self.note('tax-entries',entries)
            def returned():
                s=self.money()
                return s if all(s['tax']['entries'][k]['submitted'] for k,v in entries.items()
                                if v['tax'] or v['materials']) else None
            delivered=self.note('submitted',self.wait(returned,'real hero returns to tax point',200))
            self.note('delivery-ledger',check_delivery(terminal,delivered))
            if delivered['tax']['balance']:
                if not self.ready('TaxClick'):
                    self.walk_to(60020)
                self.button('TaxClick')
                self.collect_income()
            if report['won']:
                definition=config('ExploreRandomEvent')[str(found[event]['defId'])]
                before=self.money()
                self.event(label+'-reward',event)
                self.wait(lambda:self.money()['explore']['randomEvents'][event]['status']==3,'event receipt',25)
                after=self.note('event-claim',self.money())
                for item,amount in zip(definition['RewardItemIDs'],definition['RewardAmounts'],strict=True):
                    assert balance(after,item)-balance(before,item)==amount
                self.button('CloseClick')
            self.home()
        self.mark('returned-tax')
        require(report['won'],'Battle lost. Recheck health, paid recovery, formation and remaining resources.')
        return definition

    def sell(self,item,hero,recipe):
        self.press(equip.FORGE,'HeroClick')
        self.press('UIBlacksmithHero','DealClick',hero)
        slot=['armor','equipped','rings'][recipe['Slot']]
        key=str(hero)
        store=recipe['BuildingID']
        def revenue(b):
            return b['revenue'] if store==60002 else b['income'].get(str(store),0)
        def paid():
            state=self.money()
            if state['blacksmith'][slot].get(key,{}).get('id')==item['id']:
                return state
        pre=self.note('buyer-before',self.money())
        a=pre['blacksmith']
        assert item in a['shelf'] and not paid()
        self.press('UIDealItem','DealButton',item['id'])
        post=self.note('buyer-after',self.wait(paid,'counter payment',110))
        b=post['blacksmith']
        rid=str(recipe['ID'])
        self.note('payment',dict(hero=hero,item=item,price=recipe['Price'],
            walletDelta=wallet(pre,hero)-wallet(post,hero),income=revenue(b)-revenue(a)))
        assert b['sold'][rid]==a['sold'].get(rid,0)+1 and revenue(b)-revenue(a)==recipe['Price']
        assert item not in b['shelf'] and (key not in a[slot] or a[slot][key] in b['shelf'])
        if self.shown(equip.FORGE):
            self.press(equip.FORGE,'CloseClick')
        self.home()

    def gear(self,i):
        # Gear decisions follow real ownership and personal wallet. Prefer known starter buyers.
        row=config('Task')[str(i)]
        slot,quality=row['Param3'],row['Param2']
        s=self.money()
        worn=s['blacksmith'][['armor','equipped','rings'][slot]]
        recipes=config('BlacksmithRecipe')
        owned=set(s['recruit']['heroes'])|{s['heroId']}
        deployed={r['ownedHeroId'] for r in s['deployment']['slots']}
        unfunded={}
        for hero in sorted(owned & ready):
            key=str(hero)
            if key in worn and recipes[str(worn[key]['recipeId'])]['Quality']>=quality and recipes[str(worn[key]['recipeId'])]['Tier']>=row['Param1']:
                continue
            trade=config('BlacksmithHero')[key]['Trade']
            recipe=next(v for v in recipes.values() if v['Slot']==slot and v['Tier']==row['Param1'] and
                        v['Quality']==quality and (slot!=1 or v['Trade']==trade))
            if s['healthPoints'].get(key,1)<=0:
                continue
            if wallet(s,hero)>=recipe['Price']:
                break
            if hero in deployed:
                unfunded[hero]=wallet(s,hero)
        else:
            raise NeedResources('Check eligible buyers and actual wallets '+str(unfunded))
        store=recipe['BuildingID']
        piece=next((x for x in s['blacksmith']['shelf'] if x['recipeId']==recipe['ID'] and not x.get('locked')),None)
        if not piece:
            costs={a['ItemID']:a['Amount'] for a in config('BlacksmithCost').values() if a['RecipeID']==recipe['ID']}
            missing={k:v-balance(s,k) for k,v in costs.items() if balance(s,k)<v}
            require(not missing,'Missing inputs '+str(missing))
        with self.segment(f'equip-{hero}-{recipe["ID"]}'):
            self.open_store(store)
            if not piece:
                piece=equip.produce(self,recipe['ID'])
            self.sell(piece,hero,recipe)
            # Leave earned proceeds at the store until the last buyer.
            if self.progress()["status"]=="Completed":
                self.collect_store(store)
        self.mark('worn')
        self.misses=0


    def collect(self,i,unlock=False):
        with self.video('claim-'+str(i)):
            t,v=self.mark('pending-'+str(i))
            assert current(t,i)['status']==1 and i not in v['receipts']
            self.visible_task(i)
            self.picture('pending-'+str(i))
            from run076 import press,ready as page_ready
            press(self,'ReceiveClick',i)
            page_ready(self,'reward',lambda v:v['popup'])
            time.sleep(1.5)
            self.note('bundle',page(self))
            self.picture('reward-'+str(i))
            self.pointer('CloseClick',owner='UIChapterReward',u=.06,v=.12)
            page_ready(self,'dismissed',lambda v:not v['popup'])
            time.sleep(.6)
            if unlock or self.shown('UIFeatureUnlock'):
                self.wait(lambda:self.shown('UIFeatureUnlock'),'feature unlock',15)
                time.sleep(.85)
                self.picture('unlock-'+str(i))
                self.pointer('FeatureCloseClick',owner='UIFeatureUnlock')
            if i!=62610 or page(self)['chapter']:
                self.pointer('BackClick',owner='UIChapterTask')
            self.home()
            t,end=self.mark('claimed-'+str(i))
            assert current(t,i)['status']==2 and end['receipts'].count(i)==1
            for reward in config('Task')[str(i)]['Rewards']:
                item=reward['Id']
                if item in (620102,630102):
                    added=set(end['totems'])-set(v['totems'])
                    assert len(added)==1
                    assert end['totems'][added.pop()]['defId']==item-600000
                    assert balance(end,item)==balance(v,item)
                else:
                    assert balance(end,item)-balance(v,item)==reward['Num']

    def representative(self):
        self.arguments.deadline=float('inf')
        self.misses=0
        self.enter(self.arguments.source)
        self.picture('loaded-home')
        if options.route=='r10':
            initial,v=self.previous
            assert initial['chapterId']==26 and current(initial,62608)['status']==1
            assert v['explore']['currentAreaId']==3 and v['explore']['areaSelections']['3']==1
            assert not config('TaskChapter')['26']['NextChapterID']
        if options.route in ('r7','r8','r9'):
            self.sanctuary()
            self.restart()
            self.picture('restored-home')
        if options.route in ('fast','resume','r4','r5','r6'):
            self.restart()
            self.picture('repainted-home')
        if options.route=='r6':
            _,v=self.mark('seal-recovery')
            assert v['receipts'].count(62001)==1
            assert [k for k,t in v['totems'].items() if t['receipt']=='task:62001']==['7']
            assert v['totems']['7']['defId']==20102
        if options.route=='resume':
            # Independent media-only replay of the missing R2 segment. No material fight.
            with self.video('task-scroll'):
                self.pointer('TaskChapterPlate')
                self.wait(lambda:page(self)['chapter'],'chapter')
                time.sleep(.5)
                self.note('before-scroll',page(self))
                self.pointer('JumpClick',61712,False,scroll=True)
                self.note('after-scroll',page(self))
                self.pointer('BackClick',owner='UIChapterTask')
                self.home()
        if options.route=='four':
            assert self.progress()['tracked']==61505
            self.restart()
            self.layouts()
            self.mark('legacy')
            return
        if options.route=='pending':
            self.collect(61505)
            self.restart()
            return
        try:
            while True:
                live=self.progress()
                i=live['tracked']
                if not i:
                    assert live['chapter']==26
                    break
                if options.route=='resume' and i==61709:
                    self.mark('media-end')
                    return
                if live['status']=='Completed':
                    if i==62107:
                        self.late_task(i)
                    self.collect(i,unlock=i==62101)
                    if self.progress()['chapter']!=live['chapter'] and live['chapter'] in (17,20,21,25):
                        self.restart()
                elif not self.progress_task(i):
                    break
        except NeedResources as error:
            self.note('needs',str(error))
            print(error,flush=True)
        self.inspect('stop')
        self.picture('before-final-restart')
        self.restart()
        if options.route=='r10':
            self.picture('restarted-terminal')
            task,end=self.mark('terminal-26')
            assert task['chapterId']==26 and not self.progress()['tracked']
            assert not any(62700<=r['id']<62800 for r in task['tasks'])
            for ids in CHAPTERS.values():
                for i in ids:
                    assert current(task,i)['status']==2 and end['receipts'].count(i)==1
            assert end['explore']['areaSelections']==v['explore']['areaSelections']
            assert end['fightReceipts']==v['fightReceipts']
            assert all(end['buildings'][str(k)]==21 for k in (60017,60018))

if __name__=='__main__':
    parser=argparse.ArgumentParser()
    parser.add_argument('route',choices=SOURCES)
    parser.add_argument('observer')
    parser.add_argument('case')
    options=parser.parse_args()
    import ctypes,os
    sys.path.insert(0,str(Path(__file__).resolve().parents[1]/'editor-background'))
    from video_startup import VideoStartupGuard
    u=ctypes.windll.user32
    old=u.GetForegroundWindow()
    target=int(os.environ.get('MW055_EDITOR','0'))
    try:
        if target:
            pid=ctypes.c_ulong()
            u.GetWindowThreadProcessId(target,ctypes.byref(pid))
            assert pid.value==int(os.environ['MW055_PID']) and u.IsWindowVisible(target)
            print('Editor activation',VideoStartupGuard._activate(u,target),flush=True)
        execute(Mainline,'MW055-'+options.case,options.observer,*SOURCES[options.route])
    finally:
        if target and u.GetForegroundWindow()==target and old and u.IsWindow(old):
            VideoStartupGuard._activate(u,old)
