"""Natural continuation after 60756. Requires an exact retained checkpoint, no fixture or bypass APIs."""
from pathlib import Path
import argparse, json, runpy, signal, sys, time, traceback
from collections import Counter
from contextlib import contextmanager
from datetime import datetime,timezone
from types import SimpleNamespace
from build_late import ROOT, TOOLS, sha

sys.path.insert(0, str(TOOLS/'equipment-system/acceptance'))
import equipment_batch as equip
from cases import open_auction, use_offer, purchase, balance, table, wait_home
from batch import protect_current_user, verify_original
sys.path.insert(0,str(TOOLS/'hero-system/completion/acceptance'))
from routes import Routes as HeroActions
sys.path.insert(0,str(TOOLS/'task-dialogue-guide-foundation/acceptance'))
from branch import page, press
from run076 import open_tasks, popup
from functools import lru_cache

def read(p): return json.loads(p.read_bytes())
config=lru_cache(None)(table)
chapters={r['ID']:r['TaskId'] for r in read(ROOT/'research/config-study/tables/tbchaptertask.json')[:10]}
all_ids=[i for ids in chapters.values() for i in ids]
tax_audit=runpy.run_path(str(TOOLS/'random-dungeon-system/acceptance/ledger.py'))
assert len(all_ids)==len(set(all_ids))==63
next_chapter=config('TaskChapter')['10']['NextChapterID']
assert next_chapter in (0,11)
if next_chapter:
    assert config('TaskChapter')['11']['TaskIDs']==read(ROOT/'research/config-study/tables/tbchaptertask.json')[10]['TaskId']
for c,ids in chapters.items():
    row=config('TaskChapter')[str(c)]
    assert ids==row['TaskIDs'] and row['NextChapterID']==(c+1 if c<10 else next_chapter)
assert chapters[7][0]==60972 and chapters[10][-1]==61194
ready={row['ID'] for row in config('HeroResource').values() if row['WorldReady'] and row['BattleReady']}
dialogues=read(ROOT/'research/config-study/tables/tbconversation.json')
vill='home.homeentity.village'
task_key='task.taskcollectionentity.chapterid'

class NeedResources(Exception):
    """The next player action needs an actual timer, resource or qualification."""

def require(ok, text):
    if not ok:
        raise NeedResources(text)

def available(s):
    return {k:e for k,e in s['explore']['randomEvents'].items() if e['areaId']==1 and e['status']==0}

def wallet(s,hero):
    return s['heroGold'] if hero==s['heroId'] else s['heroGoldById'].get(str(hero),0)

def shortage(s,owner):
    service=s[owner]
    if service['automatic']:
        return 0
    return sum(v['waitReason']==3 for v in service['visits'].values())

def check_observer(dll):
    meta=read(dll.with_name('build.json'))
    assert sha(dll)==meta['dll']
    for group in ['sources','references']:
        for f,h in meta[group].items():
            assert sha(ROOT/f)==h,f

def current(data,key):
    return next(x for x in data['tasks'] if x['id']==key)

def roundtrip(data):
    return json.loads(data[task_key]),json.loads(data[vill])

def verify_prefix(data):
    tasks,s=roundtrip(data)
    assert 6<=tasks['chapterId']<=(14 if next_chapter else 10)
    claimed=[t['id'] for t in tasks['tasks'] if t['status']==2]
    for i in all_ids[:41]:
        assert claimed.count(i)==1,i
        if config('Task')[str(i)]['Rewards']:
            assert s['receipts'].count(i)==1,i
    return tasks,s

def check_delivery(terminal,delivered):
    report=terminal['lastFight']
    audit=tax_audit['battle'](terminal,report)
    tax_audit['accounts'](delivered)
    materials=Counter()
    submitted=0
    for k,entry in delivered['tax']['entries'].items():
        if entry['submitted'] and not terminal['tax']['entries'][k]['submitted']:
            submitted+=entry['tax']
            materials.update(tax_audit['items'](entry['materials']))
    assert delivered['tax']['balance']==terminal['tax']['balance']+submitted
    copper=delivered['explore']['counts'].get('2',0)-terminal['explore']['counts'].get('2',0)
    for item in range(76001,76008):
        expected=materials[item]+(copper if item==76001 else 0)
        assert balance(delivered,item)-balance(terminal,item)==expected,(item,expected)
    return dict(battle=audit,submittedTax=submitted,delivered=materials,dispatchCopper=copper)

class Late(equip.EquipmentReview):
    def load_observer(self):
        super().load_observer()
        self.heroes=HeroActions(self)

    def mark(self,name):
        full=json.loads(self.call('MiniwowChapterProbe','CapturePreferences'))
        task,s=verify_prefix(full)
        path=self.output/f'{self.sequence:04}-{name}-natural-preferences.json'
        path.write_text(json.dumps(full,ensure_ascii=False),encoding='utf8')
        record=dict(path=str(path),sha256=sha(path),chapter=task['chapterId'],
                    claimed=[i for i in all_ids if any(t['id']==i and t['status']==2 for t in task['tasks'])],ticks=time.time_ns())
        self.note('checkpoint',record)
        self.save('continuation',record)
        return task,s

    def money(self):
        return self.observe()['save']

    def observe_page(self,owner):
        return json.loads(self.call('GrowthReviewObserver','Page',owner))['pages']

    def shown(self,owner):
        return any(x['active'] for x in self.observe_page(owner))

    def form(self,owner,name,corner=False):
        def ok():
            return any(b['active'] and b['interactable'] and b['name']==name and (corner or b['ownsTopRaycast'])
                    for p in self.observe_page(owner) if p['active'] for b in p['buttons'])
        self.wait(ok,owner+'/'+name,35)
        if corner:
            time.sleep(.6)
        reply=self.note(name,json.loads(self.call('GrowthReviewObserver','Click',owner,name,
                        *([.02,.85] if corner else [.5,.5]))))
        assert reply['accepted']
        return reply

    @contextmanager
    def segment(self,name):
        label=f'{self.sequence:04}-{name}'
        self.group=self.current_case=label
        with self.video(label):
            self.note('before',self.observe())
            yield
            self.note('after',self.observe())
            time.sleep(.5)

    def ready(self,name):
        return self.call('MiniwowIncomeRecruitProbe','IsButtonReady',name).lower()=='true'

    def home(self):
        def ready_home():
            state=self.observe()
            return state['input'] and (not state['tracked'] or
                json.loads(self.call('Chapter076Observer','Pointer','TaskChapterPlate',0,False)))
        self.wait_read(ready_home,'home and unobstructed chapter button',45)

    def shop_result(self,shop,level,before):
        # The committed building can precede the result by several rendered frames.
        target=shop*1000+level
        costs=[r for r in config('HomeBuildingCost').values() if r['LevelID']==target]
        assert costs and before['buildings'].get(str(shop),0)==level-1
        self.wait(lambda:self.shown('UIBlacksmithUpgrade'),'shop result '+str(target),65)
        after=self.note('shop-committed',self.money())
        assert after['buildings'][str(shop)]==level
        assert target not in before['buildingUpgradeReceipts']
        assert Counter(after['buildingUpgradeReceipts'])==Counter(before['buildingUpgradeReceipts'])+Counter([target])
        for row in costs:
            assert balance(before,row['ItemID'])-balance(after,row['ItemID'])==row['Amount']
        self.note('shop-result',self.observe_page('UIBlacksmithUpgrade'))
        self.form('UIBlacksmithUpgrade','CloseClick',True)
        self.wait(lambda:not self.shown('UIBlacksmithUpgrade'),'shop result dismissed',20)
        if self.shown('UIBlacksmith'):
            self.form('UIBlacksmith','CloseClick')
        self.home()
        self.mark('building-'+str(target))

    def visible_task(self,i):
        view=open_tasks(self)
        for _ in range(10):
            area=next(a['rect'] for a in view['areas'] if a['name']=='Tasks')
            rect=next(r['rect'] for r in view['rows'] if r['id']==i)
            if area[1]-1<=rect[1] and rect[3]<=area[3]+1:
                return view
            delta=-130 if rect[1]<area[1] else 130
            wheel=self.note('task-wheel',self.call('Chapter076Observer','Scroll','Tasks',delta))
            assert wheel.lower()=='true'
            time.sleep(.55)
            view=self.note('wheel-result',page(self))
        raise RuntimeError('Timed out: chapter row '+str(i))

    def claim(self,i):
        with self.segment(f'claim-{i}'):
            before=self.observe()
            assert current(before,i)['status']=='Completed' and i not in before['save']['receipts']
            view=self.visible_task(i)
            assert any(t['id']==i and t['claim'] for t in view['rows'])
            popup(self,i)
            if i in (60972,61316,61420,61422):
                self.wait(lambda:self.shown('UIFeatureUnlock'),'dual-shop unlock',25)
                time.sleep(.85)
                self.note('shop-unlocks',self.observe_page('UIFeatureUnlock'))
                press(self,'FeatureCloseClick')
            self.note('after-popup',page(self))
            press(self,'BackClick')
            self.home()
            after=self.observe()
            assert after['save']['receipts'].count(i)==1
            expected={str(r['Id']):r['Num'] for r in config('Task')[str(i)]['Rewards']}
            for item,n in expected.items():
                a=after['save']['items'].get(item,0)-before['save']['items'].get(item,0)
                assert a==n,(i,item,n,a)
            self.note('claim-deltas',dict(task=i,rewards=expected,next=after['tracked']))
        task,s=self.mark(f'claimed-{i}')
        assert current(task,i)['status']==2 and s['receipts'].count(i)==1
        if before['chapter']!=after['chapter'] or (not after['tracked'] and all(current(task,t)['status']==2 for t in all_ids)):
            self.login()
            self.full_restart()
            self.load_observer()
            self.home()
            restored,saved=self.mark(f'restart-{i}')
            assert task['chapterId']==restored['chapterId']
            assert set(s['receipts'])==set(saved['receipts'])
            assert s['blacksmith']==saved['blacksmith'] and s['buildings']==saved['buildings']
            assert s['passedStages']==saved['passedStages'] and s['recruit']['heroes']==saved['recruit']['heroes']
            assert current(restored,i)['status']==2
            assert self.observe()['tracked']==after['tracked']

    def jump(self,i):
        view=self.visible_task(i)
        assert any(t['id']==i and t['jump'] for t in view['rows'])
        press(self,'JumpClick',i)
        self.wait(lambda:not page(self)['chapter'],'leave chapter page',12)
        self.note('guide',page(self))

    def level(self,i,shop=None):
        if i!=60757 and balance(self.money(),70001)<(3000 if i==60972 else 1100):
            self.dungeon()
            return
        with self.segment(f'upgrade-{i}'):
            s=self.money()
            self.jump(i)
            if i==60972:
                require(balance(s,70001)>=3000,'Village 4 needs 3000 gold')
                press(self,'Main/MainPage/LeaderCom')
                press(self,'Main/GuildMainPage/UpgradeBtn')
                self.button('ResultCloseClick')
                if self.shown('UIHomeSettlement'):
                    self.form('UIHomeSettlement','CloseClick')
                assert self.money()['settlementLevel']==4 and balance(s,70001)-balance(self.money(),70001)==3000
            elif i in (60757,61307):
                press(self,'Main/MainPage/ExploreBtn')
                self.form('UIBattleEntry','ExploreLevelClick')
                order=self.form('UIExploreLevel','UpgradeClick')
                assert balance(order['before'],83003)-balance(order['after'],83003)==1
                assert balance(order['after'],70008)-balance(order['before'],70008)==50
                self.form('UIExploreLevelTips','CloseClick',True)
                self.form('UIExploreLevel','CloseClick')
                press(self,'CloseClick')
                assert self.money()['explore']['areaLevels']['1']==s['explore']['areaLevels']['1']+1
            else:
                self.wait(lambda:self.shown('UIBlacksmith'),'guided equipment store',60)
                self.note('upgrade-guide',page(self))
                pointer=self.form('UIBlacksmith','UpgradeClick')
                a,b=pointer['before'],pointer['after']
                assert a['buildings'][str(shop)]==s['buildings'][str(shop)] and b['buildings'][str(shop)]==s['buildings'][str(shop)]+1
                assert balance(a,70001)-balance(b,70001)==1100
                self.shop_result(shop,s['buildings'][str(shop)]+1,s)
            self.home()

    def talk(self,i):
        row=config('RecruitStep')[str(i)]
        shop=row['BuildingID']
        if not self.money()['buildings'].get(str(shop)):
            if balance(self.money(),70001)<1100:
                self.dungeon()
                return
            with self.segment(f'repair-{shop}'):
                self.jump(i)
                self.wait(lambda:self.shown('UIBuildingRepairConfirm'),'guided first construction',60)
                s=self.money()
                require(balance(s,70001)>=1100,'Need 1100 gold to repair')
                self.form('UIBuildingRepairConfirm','ConfirmClick')
                self.shop_result(shop,1,s)
        with self.segment(f'talk-{shop}'):
            before=self.money()
            assert before['buildings'][str(shop)]>=row['RequiredBuildingLevel']
            assert i not in before['recruit']['completed'] and i not in before['receipts']
            self.jump(i)
            entry={60016:'ArmorClick',60003:'AccessoriesClick'}[shop]
            self.press('UIHomeBuildingEntries',entry,click=False,timeout=65)
            self.note('npc-arrival',page(self))
            self.press('UIHomeBuildingEntries',entry)
            lines=[r for r in dialogues if r['GroupID']==row['DialogueGroupID']]
            assert lines
            for source in lines:
                def revealed():
                    state=self.observe()
                    if any(t['name']=='Dialogue' and t['text']==source['Content'] for t in state['texts']):
                        return state
                shown=self.note('npc-line',self.wait(revealed,'original NPC text '+str(source['GroupID']),45))
                assert i not in shown['save']['recruit']['completed']
                self.note('npc-portrait',page(self))
                time.sleep(.35)
                press(self,'ContinueClick')
            after=self.note('npc-confirmed',self.wait(lambda:s if i in (s:=self.observe())['save']['recruit']['completed']
                            and current(s,i)['status']=='Completed' else None,'original NPC confirmation',25))
            assert after['save']['recruit']['completed'].count(i)==1 and i not in after['save']['receipts']
            assert before['buildingUpgradeReceipts']==after['save']['buildingUpgradeReceipts']
            self.home()

    def search(self):
        # The map may fill while opening. Never replace an available or paid event.
        definition=config('ExploreSearch')['1']
        ticket,cost=definition['TicketID'],definition['Cost']
        with self.segment('search'):
            self.button('MapClick')
            self.button('MapMotion_SearchBtn')
            self.button('SearchBtn',False)
            before=self.note('search-open',self.money())
            if not any(e['status']!=3 and e['areaId']==1 for e in before['explore']['randomEvents'].values()):
                result=self.heroes.click('UIBattleEntry','SearchBtn')
                a,b=result['before'],result['after']
                old,new=(v['explore']['search']['purchases'] for v in (a,b))
                assert all(new[k]==v for k,v in old.items())
                if balance(a,ticket)>=cost:
                    key,=new.keys()-old.keys()
                    receipt=new[key]
                    assert (receipt['ticketId'],receipt['amount'],receipt['areaId'])==(ticket,cost,1)
                    assert balance(a,ticket)-balance(b,ticket)==cost
                    assert {e['eventId']:e for e in receipt['discoveries']}==available(b)
                    self.note('search-paid',dict(key=key,receipt=receipt))
                else:
                    assert before['explore']['currentAreaId']==1 and new==old
                    assert balance(a,ticket)==balance(b,ticket)
                    self.note('search-unfunded',self.observe_page('UIBattleEntry'))
                    self.checked_empty_ticket=True
            self.button('CloseBtn')
            self.button('CloseClick')
            self.home()

    def supply(self,owner):
        inn=owner=='inn'
        offer,material,product=(6006,77011,77111) if inn else (6001,77001,77101)
        state=self.money()
        building=60017 if inn else 60018
        level=next(row for row in config('HomeBuildingLevel').values()
                   if row['BuildingID']==building and row['Level']==state['buildings'][str(building)])
        count=min(level['Capacity'],shortage(state,owner))
        if not count:
            return
        per=config('HomeInnSetting')['60017']['MaterialCount'] if inn else config('VillageSetting')['1']['MaterialCost']
        missing=count*per-balance(state,material)
        if missing>0:
            goods=config('ShopGoods')[str(offer)]
            assert goods['ItemID']==material and goods['Amount']==1
            affordable=balance(state,goods['CurrencyID'])//goods['Price']
            if affordable:
                self.purchase_material(offer,min(affordable,missing))
            count=min(count,balance(self.money(),material)//per)
            require(count>0,f'No stock or funds for {owner} material {material}')
        with self.segment(owner+'-supply'):
            before=self.money()
            self.heroes.craft(owner.title(),count)
            self.home()
            after=self.note(owner+'-crafted',self.money())
            assert after[owner]['crafts'][str(product)]-before[owner]['crafts'].get(str(product),0)==count
            # HeroActions.craft checks each material debit and output on the actual click frame.
            self.note(owner+'-production',dict(batches=count,material=material,consumed=count*per,
                      product=product,stockBefore=balance(before,product),stockAfter=balance(after,product)))
            receipts='mealReceipts' if inn else 'treatmentReceipts'
            deadline=time.monotonic()+55
            while not (set(after[owner][receipts])-set(before[owner][receipts])) and time.monotonic()<deadline:
                if available(after):
                    break
                time.sleep(.8)
                after=self.money()
            self.note(owner+'-service',dict(visits=after[owner]['visits'],
                completed=sorted(set(after[owner][receipts])-set(before[owner][receipts])),
                revenue=after[owner+'Revenue']-before[owner+'Revenue'],
                personalDebits={h:wallet(before,int(h))-wallet(after,int(h)) for h in before[owner]['visits']}))
        self.mark(owner+'-supply')

    def discover(self):
        initial=self.note('empty-map',self.money())
        if available(initial):
            return available(initial)
        search=config('ExploreSearch')['1']
        if balance(initial,search['TicketID'])>=search['Cost'] or not getattr(self,'checked_empty_ticket',False):
            self.search()
        deadline=time.monotonic()+210
        supplied=set()
        while time.monotonic()<deadline:
            state=self.money()
            found=available(state)
            if found:
                break
            for name in ('hospital','inn'):
                if name not in supplied and shortage(state,name):
                    supplied.add(name)
                    self.supply(name)
                    break
            else:
                time.sleep(1)
        else:
            self.note('discovery-blocked',self.money())
            raise NeedResources('No available event after actual supply and exploration. Inspect visits, health, wallets and search deadline.')
        self.note('discovery-state',state)
        receipts=set(state['inn']['mealReceipts'])-set(initial['inn']['mealReceipts'])
        assert state['innMeals']-initial['innMeals']==len(receipts)
        debits={h:wallet(initial,int(h))-wallet(state,int(h)) for h in initial['explore']['dispatches']}
        revenue=sum(state[k]-initial[k] for k in ('innRevenue','hospitalRevenue'))
        self.note('discovery-receipts',dict(events=list(found),meals=sorted(receipts),
            treatments=sorted(set(state['hospital']['treatmentReceipts'])-set(initial['hospital']['treatmentReceipts'])),
            journeys=sorted(set(state['explore']['eventReceipts'])-set(initial['explore']['eventReceipts'])),
            innRevenue=state['innRevenue']-initial['innRevenue'],
            serviceRevenue=revenue,personalDebits=debits))
        return found

    def horn(self):
        s=self.money()
        if balance(s,83008)>0:
            return
        setting=config('ExploreHornSetting')['1']
        call=config('RecruitCallSetting')['1']
        reserve=0
        if 60975 not in s['receipts'] and len(({s['heroId']}|set(s['recruit']['heroes']))&ready)<8:
            reserve=sum(call['WhistleDiamondPrice']*call[k]//100 for k in ('SecondDiscount','ThirdDiscount'))
        if (balance(s,70008)<setting['CostAmount']+reserve or
                s['explore']['horn']['purchased']>=setting['DayBuyLimit']):
            self.note('horn-wait',dict(horn=s['explore']['horn'],reserve=reserve,diamonds=balance(s,70008)))
            deadline=time.monotonic()+120
            while time.monotonic()<deadline:
                if balance(self.money(),83008)>0:
                    return
                time.sleep(3)
            raise NeedResources('Await actual horn recovery. See horn-wait for nextRefreshTicks and reserve.')
        with self.segment('horn'):
            self.button('MapClick')
            self.form('UIBattleEntry','StrengthClick')
            p=self.form('UIExploreHorn','BuyClick')
            assert balance(p['after'],83008)==balance(p['before'],83008)+1
            assert balance(p['before'],70008)-balance(p['after'],70008)==setting['CostAmount']
            assert len(p['after']['explore']['horn']['purchases'])==len(p['before']['explore']['horn']['purchases'])+1
            self.form('UIExploreHornReward','CloseClick',True)
            self.form('UIExploreHorn','CloseClick')
            press(self,'CloseClick')
            self.home()

    def collect_income(self):
        # The idle-production integration adds a second ledger and a separate popup.
        # Read both sides of the actual receive pointer in the same frame.
        self.current_case=f'{self.sequence:04}-income'
        result=self.heroes.click('UIHomeTax','ReceiveButton')
        before,taken=result['before'],result['after']
        tax=taken['tax']['collectionReceipts']
        token,=tax.keys()-before['tax']['collectionReceipts'].keys()
        assert tax[token]==before['tax']['balance']>0
        assert taken['tax']['collections']==before['tax']['collections']+1
        idle=taken['idle']['receipts']
        assert idle.keys()-before['idle']['receipts'].keys()<={token}
        assert token not in before['idle']['receipts']
        assert balance(taken,70001)-balance(before,70001)==tax[token]+idle.get(token,0)
        self.note('claimed-tax',taken)
        self.note('tax-ledger',dict(receipt=token,tax=tax[token],idle=idle.get(token,0),
                                    accounts=tax_audit['accounts'](taken)))
        self.wait(lambda:self.heroes.ready('UIHomeTaxReward','CloseClick'),'income reward',35)
        self.heroes.page('UIHomeTaxReward')
        time.sleep(.8)
        self.heroes.close('UIHomeTaxReward')
        self.heroes.close('UIHomeTax')
        self.home()

    def dungeon(self,desired=2):
        if not available(self.money()):
            self.discover()
        self.horn()
        found=available(self.money())
        require(found,'Event expired before assembly. Inspect calendar and new discoveries.')
        identity=next((key for key,a in found.items() if a['defId']==desired),next(iter(found)))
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

    def purchase_material(self,offer,n):
        with self.segment('merchant-'+str(offer)):
            open_auction(self)
            use_offer(self,offer)
            tens,ones=divmod(n-1,10)
            for _ in range(tens):
                self.press('UIShopPurchase','AddTen')
            for _ in range(ones):
                self.press('UIShopPurchase','PlusClick')
            choice=self.view('selected')
            assert (choice['quantity'],choice['selectedId'])==(n,offer)
            purchase(self,self.press('UIShopPurchase','ConfirmClick'),offer,n)
            self.press('UIShop','CloseClick')
            wait_home(self,'UIShop')

    def open_store(self,store):
        # Keep the same viewport through every store, including the accessory counter.
        entry={60002:'ForgeClick',60016:'ArmorClick',60003:'AccessoriesClick'}[store]
        if not self.parsed('ShopPointer','UIHomeBuildingEntries',entry,0,False):
            def reachable():
                nav=self.parsed('Navigation',store)
                return nav if nav['input'] and nav['freePointers'] and nav['route'] else None
            self.note('store-route',self.wait(reachable,'resident route '+str(store),25))
            self.walk_to(store)
        self.press('UIHomeBuildingEntries',entry)
        self.press(equip.FORGE,'RecipesClick',click=False,timeout=30)
        self.view('shop-'+str(store))

    def collect_store(self,store):
        self.open_store(store)
        def revenue(state):
            return state['revenue'] if store==60002 else state['income'].get(str(store),0)
        proceeds=revenue(self.money()['blacksmith'])
        assert proceeds>0
        before,after=equip.verify_money(self.press(equip.FORGE,'CollectClick'),{70001:proceeds})
        assert revenue(before)==proceeds and revenue(after)==0
        self.press(equip.FORGE,'CloseClick')
        wait_home(self,equip.FORGE)

    def sell(self,item,hero,recipe):
        self.press(equip.FORGE,'HeroClick')
        self.press('UIBlacksmithHero','DealClick',hero)
        self.press('UIDealItem','DealButton',item['id'])
        self.press('UIBlacksmithConfirm','ConfirmClick',click=False)
        probe=equip.PROBE
        self.call(probe,'ConfigureOwner','runtime.village.purchase')
        trace=self.output/(self.group+'-counter.jsonl')
        slot=['armor','equipped','rings'][recipe['Slot']]
        key=str(hero)
        def cleaned():
            v=json.loads(self.call(probe,'Snapshot'))
            if v['purchases'] or v['economy']['blacksmith'][slot].get(key,{}).get('id')!=item['id']:
                return None
            views=v['purchaseViews']
            if views and all(key not in w['fields']['visuals'] and key not in w['fields']['results'] for w in views):
                return v
        try:
            self.call(probe,'Start',str(trace))
            p=self.note('order',json.loads(self.call(probe,'ConfirmAndClose')))
            assert p['confirm']['accepted'] and p['close']['accepted']
            self.note('counter',self.wait(cleaned,'actual hero walk and sale',110))
        finally:
            self.call(probe,'Stop')
        frames=[json.loads(s) for s in trace.read_text(encoding='utf-8-sig').splitlines() if s.strip()]
        assert frames[-1]['samplerStopped'] and not any('samplerError' in f for f in frames)
        live=[f for f in frames if f.get('homePresent')]
        orders=[(k,p) for k,f in enumerate(live) for p in f['purchases'] if p['equipmentId']==item['id'] and p['heroId']==hero]
        assert orders and len({p['purchaseId'] for _,p in orders})==1
        paid=next(k for k,p in orders if p['committed'])
        a,b=live[paid-1]['economy'],live[paid]['economy']
        assert paid>0 and live[paid-1]['actualOwnerFields']['routes'][key]['arrived']
        assert live[paid-1]['actualOwnerFields']['routes'][key]['arrivedSeconds']<.5
        def revenue(s):
            return s['revenue'] if recipe['BuildingID']==60002 else s['income'].get(str(recipe['BuildingID']),0)
        assert wallet(a,hero)-wallet(b,hero)==recipe['Price']
        left,right=a['blacksmith'],b['blacksmith']
        assert right[slot][key]['id']==item['id'] and revenue(right)-revenue(left)==recipe['Price']
        assert right['sold'][str(recipe['ID'])]==left['sold'].get(str(recipe['ID']),0)+1
        assert item in left['shelf'] and item not in right['shelf']
        if key in left[slot]:
            assert left[slot][key] in right['shelf']
        self.note('payment',dict(hero=hero,item=item,price=recipe['Price'],frame=live[paid]['frame']))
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
            if key in worn and recipes[str(worn[key]['recipeId'])]['Quality']>=quality:
                continue
            trade=config('BlacksmithHero')[key]['Trade']
            recipe=next(v for v in recipes.values() if v['Slot']==slot and v['Tier']==1 and
                        v['Quality']==quality and (slot!=1 or v['Trade']==trade))
            if s['healthPoints'].get(key,1)<=0:
                continue
            if wallet(s,hero)>=recipe['Price']:
                break
            if hero in deployed:
                unfunded[hero]=wallet(s,hero)
        else:
            require(unfunded,'No eligible deployed buyer. Check health, ownership and existing equipment.')
            self.dungeon()
            after=self.money()
            gain={h:wallet(after,h)-old for h,old in unfunded.items()}
            self.note('buyer-funding',dict(before=unfunded,delta=gain,attempt=after['lastFight']['attemptId']))
            require(any(g>0 for g in gain.values()),'No personal income for eligible buyers. Inspect combat and formation.')
            return
        store=recipe['BuildingID']
        piece=next((x for x in s['blacksmith']['shelf'] if x['recipeId']==recipe['ID'] and not x.get('locked')),None)
        if not piece:
            costs={a['ItemID']:a['Amount'] for a in config('BlacksmithCost').values() if a['RecipeID']==recipe['ID']}
            missing={k:v-balance(s,k) for k,v in costs.items() if k not in (70001,76001) and balance(s,k)<v}
            if missing:
                definition=self.dungeon(quality+1)
                new=self.money()
                gain={k:balance(new,k)-balance(s,k) for k in missing}
                # Green encounters cannot drop white materials. Distinguish clearing a full map
                # from an actual draw against the requested material pool.
                eligible=set(missing).intersection(definition['MaterialItemIDs'])
                if any(v>0 for v in gain.values()):
                    self.misses=0
                elif eligible:
                    self.misses+=1
                self.note('material-funding',dict(recipe=recipe['ID'],short=missing,gain=gain,
                          eligible=sorted(eligible),misses=self.misses,attempt=new['lastFight']['attemptId']))
                require(self.misses<5,'Five eligible battles without the required material. Keep actual results.')
                return
            n=max(0,costs[76001]-balance(s,76001))
            if balance(s,70001)<costs[70001]+n*config('ShopGoods')['6011']['Prices'][0]:
                self.dungeon()
                return
            if n:
                self.purchase_material(6011,n)
        with self.segment(f'equip-{hero}-{recipe["ID"]}'):
            self.open_store(store)
            if not piece:
                piece=equip.produce(self,recipe['ID'])
            self.sell(piece,hero,recipe)
            self.collect_store(store)
        self.mark('worn')
        self.misses=0

    def star(self):
        with self.segment('star-127'):
            hero=127
            source=config('HeroGrowth')[str(hero)]
            chips=source['ChipID']
            cost=config('HeroStar')[str(source['StarGroup']*1000+1)]['CostValue']
            profession=config('BlacksmithHero')[str(hero)]['Trade']
            self.press('UIHomeEntry',identity=402)
            self.heroes.click('UIHero',f'Filter{profession+1}Click')
            time.sleep(.5)
            if not self.parsed('ShopPointer','UIHeroCard','SelectClick',hero,False):
                wheel=self.parsed('RevealEquipmentRow','UIHeroCard','SelectClick',hero)
                if wheel:
                    assert self.note('hero-card-scroll',wheel)['accepted']
                    time.sleep(.4)
            self.press('UIHeroCard','SelectClick',hero)
            self.wait(lambda:self.ready('BackClick'),'selected hero detail',20)
            self.heroes.page('UIHero')
            s=self.money()
            require(balance(s,chips)>=cost,'Need dedicated fragments for 127')
            assert s['growth']['127']['star']==1
            self.button('UpgradeClick')
            self.wait(lambda:self.ready('ResultClick') or self.ready('ConfirmClick'),'skill change or upgrade',18)
            if self.ready('ConfirmClick'):
                self.button('ConfirmClick')
            self.button('ResultClick',False)
            after=self.money()
            assert after['growth']['127']['star']==2 and balance(s,chips)-balance(after,chips)==cost
            token,=set(after['heroReceipts'])-set(s['heroReceipts'])
            assert token==f'{hero}:1' and after['heroReceipts'][token]['dedicated']==cost
            self.note('star-receipt',dict(hero=hero,chip=chips,cost=cost,token=token,receipt=after['heroReceipts'][token]))
            self.heroes.page('UIHero')
            self.button('ResultClick')
            self.button('BackClick')
            self.wait(lambda:self.ready('Filter0Click'),'restored roster',20)
            self.button('CloseClick')
            self.home()

    def recruit_or_deploy(self):
        s=self.money()
        owned={s['heroId'],*s['recruit']['heroes']}
        if len(owned & ready)>=8:
            with self.segment('deploy'):
                self.press('UIHomeEntry',identity=402)
                self.button('DeployClick')
                self.button('FastClick')
                deployment=self.note('formation',self.parsed('Deployment'))
                self.button('CloseClick')
                if self.shown('UIHero'):
                    self.button('CloseClick')
                self.home()
                require(len(deployment['savedDeployment']['slots'])>=8,'Check deployed roster health and capacity')
            return
        with self.segment('recruit'):
            self.heroes.open_call()
            seen=set()
            settings=config('RecruitCallSetting')['1']
            while True:
                self.wait(lambda:self.heroes.ready('UIRecruitCall','DrawClick') or
                          self.heroes.ready('UIRecruitCall','AgainClick'),'recruit pool ready',35)
                st=self.money()
                rec=st['recruit']
                require(rec['callPoolSequence'] not in seen,'No new candidates after refresh')
                seen.add(rec['callPoolSequence'])
                available=set(rec['callCandidates'])-set(rec['callDrawn'])
                if (ready-owned)&available:
                    require(rec['callMultiplier']==1,'Review retained multiplier before drawing')
                    require(balance(st,70008)>=80*(len(available)-int(not rec['callDrawn'])),
                            'Reserve diamonds for this candidate group')
                    require(rec['callDrawn'] or balance(st,81001)>=1,'Need a real whistle')
                    self.heroes.draw(bool(rec['callDrawn']))
                    break
                amount=0
                if rec['callDrawn']:
                    change=self.heroes.click('UIRecruitCall','ChangeClick')
                    if change['after']['recruit']['callPoolSequence']==rec['callPoolSequence']:
                        self.heroes.click('UIRecruitCall','AbandonConfirmClick')
                else:
                    free=rec['callFreeRefreshes']>0
                    if not free:
                        amount=settings['RefreshDiamondCount']
                        require(balance(st,settings['CostItemID'])>=settings['CostCount'] and
                                balance(st,settings['DiamondID'])>=settings['RefreshDiamondCount']+160,
                                'Await ordinary refresh. Preserve one full group of draws.')
                    self.heroes.click('UIRecruitCall','RefreshClick')
                    self.heroes.click('UIRecruitCall','FreeRefreshClick' if free else 'PaidRefreshClick')
                changed=self.wait(lambda:v if (v:=self.money())['recruit']['refreshReceipts']!=rec['refreshReceipts']
                                  else None,'new pool',20)
                recorded=changed['recruit']['refreshReceipts']
                key,=recorded.keys()-rec['refreshReceipts'].keys()
                receipt=self.note('refresh-receipt',recorded[key])
                assert receipt['costCount']==amount==balance(st,70008)-balance(changed,70008)
            self.heroes.close('UIRecruitCall')
            self.home()
        self.mark('draw')

    def fixed(self):
        with self.segment('fixed-101005'):
            self.button('MapClick')
            self.button('StageClick')
            self.select_stage(101005)
            self.button('GatherClick')
            self.wait(lambda:(v:=self.route())['stageId']==101005 and (v['departure'] or {}).get('hitOwnsCenter'),
                      'real camp gathering',115)
            self.note('camp',self.route())
            assert self.parsed('ClickDeparture')['accepted']
            self.wait(lambda:self.route()['ready'],'battle room readiness',100)
            self.button('ContinueClick')
            self.wait(lambda:(b:=self.parsed('HeroBattleReturn',False)) and b['interactable'] and
                      b['hitOwnsCenter'],'camp settlement',550)
            self.note('result',self.route())
            assert self.note('battle-return',self.parsed('HeroBattleReturn',True))['accepted']
            self.home()
            outcome=self.note('returned',self.money())
            require(101005 in outcome['passedStages'],'Camp battle lost. Need recovery and formation review.')

    def play(self):
        self.misses=0
        previous=None
        while True:
            self.home()
            data=self.note('tracked',self.observe())
            i=data['tracked']
            if not i or (next_chapter and data['chapter']==next_chapter):
                final,s=self.mark('terminal')
                assert final['chapterId']==(next_chapter or 10) and all(current(final,t)['status']==2 for t in all_ids)
                expected=config('TaskChapter')['11']['TaskIDs']
                if next_chapter:
                    assert i in expected and all(current(final,t)['status']!=2 for t in expected)
                else:
                    assert not set(ch['id'] for ch in final['tasks'])&set(expected)
                assert all(s['receipts'].count(t)==1 for t in all_ids if config('Task')[str(t)]['Rewards'])
                return
            assert i in all_ids[41:],i
            # A paid battle, a changed pool or a new equipment instance is observable progress.
            saved=data['save']
            state=(i,current(data,i)['status'],current(data,i)['progress'],len(saved['fightReceipts']),
                   saved['recruit']['regularCount'],sum(saved['blacksmith']['sold'].values()),
                   len(saved['deployment']['slots']),len(saved['heroReceipts']))
            require(state!=previous,'No change in task or business receipts. Stop before repeating the action.')
            previous=state
            if current(data,i)['status']=='Completed':
                self.claim(i)
                continue
            if i in (60972,60757,60860,61084,61090):
                self.level(i,{60860:60002,61084:60016,61090:60003}.get(i))
            elif i in (61082,61088):
                self.talk(i)
            elif i in (60861,60862,60980,60859,60869,60978,61087,61093):
                self.gear(i)
            elif i in (60758,60979):
                self.dungeon()
            elif i==60646:
                self.star()
            elif i==60975:
                self.recruit_or_deploy()
            elif i in (60981,61194):
                self.fixed()
            else:
                raise AssertionError('60974 must inherit the six calls of 60753')
def main(session=Late,folder='MW054'):
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--observer',type=Path,required=True)
    parser.add_argument('--checkpoint',type=Path,required=True)
    parser.add_argument('--sha256',required=True)
    parser.add_argument('--origin',required=True)
    parser.add_argument('--execute',action='store_true')
    args=parser.parse_args()
    if not __debug__:
        raise RuntimeError('Assertions must be enabled')
    path=args.checkpoint.resolve(strict=True)
    dll=args.observer.resolve(strict=True)
    check_observer(dll)
    assert sha(path)==args.sha256.lower() and args.origin.strip()
    tasks,s=verify_prefix(read(path))
    assert not equip.runner.BACKUP.exists() and equip.runner.FFMPEG.is_file()
    print(dict(chapter=tasks['chapterId'],ledger=len(s['receipts']),stage=sorted(s['passedStages']),
               heroes=sorted((set(s['recruit']['heroes'])|{s['heroId']}) & ready),execute=args.execute),flush=True)
    if not args.execute:
        return
    start=time.monotonic()
    output=ROOT/'client/Library/GameCLI'/folder/datetime.now(timezone.utc).strftime('%Y%m%d-%H%M%S-late')
    output.mkdir(parents=True)
    print(output,flush=True)
    protected=Path(protect_current_user()['protection'])
    verify_original(protected)
    r=session(SimpleNamespace(mode='continuation',observer=dll,protection=protected),output)
    r.save('source',dict(path=str(path),sha256=sha(path),origin=args.origin,observer=sha(dll),driver=sha(Path(__file__))))
    def cancel(sig,frame):
        raise KeyboardInterrupt(sig)
    signals=signal.SIGINT,signal.SIGBREAK,signal.SIGTERM
    for sig in signals:
        signal.signal(sig,cancel)
    try:
        r.start()
        r.enter(path)
        r.mark('entered')
        from control import choose
        while True:
            try:
                r.play()
                break
            except RuntimeError as error:
                if not choose(r,error):
                    raise
                r.mark('operator')
        r.save('completed',dict(terminal=True,independentSignoff=False))
    except BaseException as error:
        r.save('failure',dict(detail=traceback.format_exc(),resources=isinstance(error,NeedResources)))
        try:
            r.note('interruption',r.observe())
            r.note('console',r.cli('console','--type','error','--count','100'))
            r.mark('interrupted')
        except Exception:
            r.save('observation-error',traceback.format_exc())
        raise
    finally:
        for sig in signals:
            signal.signal(sig,signal.SIG_IGN)
        try:
            r.cleanup()
        finally:
            r.save('duration',dict(seconds=time.monotonic()-start))

if __name__=='__main__':
    main()

