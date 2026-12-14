"""One protected, predeclared MW-077 batch. Default is offline. No auto-retry, verdict or product edits."""
from collections import Counter
from pathlib import Path
from contextlib import contextmanager
import argparse
import base64
import json
import os
import shutil
import sys
import time
import traceback

from equipment_probe import ROOT, CACHE, SHOP, HERE, runner, compile_observer, sha, build, verify_money
from cases import state, table, balance, open_auction, use_offer, wait_home, enter_again, viewport, fixture
from reconcile_preflight import reconcile
from round_jobs import JOBS, run_round
from equipment_checks import check_boundary, check_trade, source, check_attributes

READ = runner.read
PURCHASE = ROOT/'tools/equipment-purchase/acceptance'
DUNGEON = ROOT/'tools/random-dungeon-system'
FORGE = 'UIBlacksmith'
PROBE = 'EquipmentPurchaseReviewObserver'


class EquipmentReview(runner.Review):
    def start(self):
        self.note('console-before-play',self.cli('console','--type','error','--count','100'))
        super().start()
        self.note('console-after-play',self.cli('console','--type','error','--count','100'))

    def full_restart(self):
        # Login can still have UnityWebRequest callbacks in flight on the first ready frame.
        time.sleep(2.5)
        self.note('before-domain',self.cli('console','--type','error','--count','100'))
        super().full_restart()
        self.note('after-domain',self.cli('console','--type','error','--count','100'))

    def press(self,owner,name='',identity=0,click=True,timeout=16):
        if owner in ('UIBlacksmithHero','UIDealItem','UIBlacksmithEntry','UIForgeStock') and identity:
            time.sleep(.28)
            if not self.parsed('ShopPointer',owner,name,identity,False):
                receipt=self.parsed('RevealEquipmentRow',owner,name,identity)
                if receipt:
                    self.note('wheel-'+name,receipt)
                    assert receipt['accepted']
                    time.sleep(.35)
        return super().press(owner,name,identity,click,timeout)

    def cleanup(self):
        try:
            status=self.stable()
            if status['isPlaying'] and not status['isPaused']:
                self.login()
                time.sleep(2.5)
        finally:
            super().cleanup()

    @contextmanager
    def video(self,label,resize=False):
        try:
            with super().video(label,resize):
                yield
        except RuntimeError as error:
            # A genuine sealed capture of a modal may remain static when the business action failed.
            # Keep that failure and forbid passing this case. Recorder/decoder failures still stop all captures.
            original=error.__context__
            if (str(error).startswith('No substantial frame change;') and original is not None
                    and (self.output/(label+'-manifest.json')).exists()):
                self.note('static-failed-action',dict(label=label,error=str(error),action=str(original)))
                self.capture_failure=False
                raise original from None
            raise


def compile_batch(label):
    """Preserve old test source, patch only the external staged projection for current slot bindings."""
    build(label+'-tools')
    temp = runner.CACHE/(label+'-tools-sources')
    directory = runner.CACHE/(label+'-sources')
    shutil.copytree(temp, directory)
    files = [HERE/'ForgeFrames.cs', HERE/'EquipmentRows.cs', HERE/'EquipmentBoundaries.cs', DUNGEON/'RouteObserver.cs', PURCHASE/'EquipmentPurchaseReviewObserver.cs']
    for path in files:
        text = path.read_text(encoding='utf-8-sig')
        if path.name == 'EquipmentPurchaseReviewObserver.cs':
            text = text.replace('"blacksmithTitlePoint", "bubbleTemplate"', '"bubbleTemplates"')
            text = text.replace('value.name == "Point_60002" &&', 'new[] { "Point_60002", "Point_60003", "Point_60016" }.Contains(value.name) &&')
            text = text.replace('frame = Time.frameCount, gameTime', 'ticks = DateTime.UtcNow.Ticks, frame = Time.frameCount, gameTime')
            text = text.replace('saved.heroId, saved.heroGold,', 'saved.heroId, saved.healthPoints, saved.heroGold,')
        (directory / path.name).write_text(text,encoding='utf8')
    shop = directory/'ShopObserver.cs'
    text = shop.read_text(encoding='utf8')
    text = text.replace('if (model is VMBlacksmithEntry entry && !entry.shelf)',
                        'if (model is VMDealItem deal) return checked((int)deal.identity);\n        '
                        'if (model is VMBlacksmithMaterial cost) return cost.itemId;\n        '
                        'if (model is VMHeroGear) return Array.IndexOf(new[] { "Weapon", "Armor", "Ring", "Selection" },widget.name)+1;\n        '
                        'if (model is VMHeroCard card) return card.heroId;\n        '
                        'if (model is VMForgeStock piece) return checked((int)piece.identity);\n        '
                        'if (model is VMBlacksmithHero hero) return hero.heroId;\n        if (model is VMBlacksmithEntry entry)')
    text = text.replace('"UIBlacksmith", "UIBlacksmithConfirm"', '"UIBlacksmith", "UIBlacksmithConfirm", "UIHero", "UIForgePreview", "UIHome"')
    text = text.replace('name == "BatchClose"', 'name == "BatchClose" || name == "DismissListing" || name == "SourceCancel" || name == "PreviewClose" || name == "PaperInfoClose"')
    text = text.replace('bool observe = name == "CollectClick"', 'bool observe = new[] { "CollectClick", "SupplyConfirm", "DetailLock", "ConfirmStrength", "DetailBreak", "BatchConfirm" }.Contains(name)')
    text = text.replace('long stamp;', '''var guideToken = tasks.Subscribe<ContextGuideRequested>(item =>
            {
                if (name == "SourceGo")
                    reports.Add(new { item.guideId, item.sourceItemId });
            });
            long stamp;''')
    text = text.replace('tasks.Unsubscribe<TaskProgressReported>(token);',
                        'tasks.Unsubscribe<ContextGuideRequested>(guideToken); tasks.Unsubscribe<TaskProgressReported>(token);')
    shop.write_text(text,encoding='utf8')
    compile_observer.HERE = directory
    dll = compile_observer.build(label)
    metadata = READ(runner.CACHE/(label+'-tools')/'review.json')
    metadata['dll'],metadata['sha256'] = str(dll),sha(dll)
    metadata['references'] = READ(dll.with_name('compile.json'))['references']
    for path in [*files, *directory.glob('*.cs'), *HERE.glob('*.py')]:
        metadata['sources'][str(path.relative_to(ROOT))] = sha(path)
    dll.with_name('review.json').write_text(json.dumps(metadata,indent=2),encoding='utf8')


def original():
    data = READ(ROOT/'tools/growth-capability-batch/NEXT-INPUTS.json')
    record = next(row for row in data['inputs'] if row['key']=='original-legal-start')
    path = ROOT/record['path']
    assert path.stat().st_size == record['bytes'] and sha(path)==record['sha256']
    saved = json.loads(READ(path)['home.homeentity.village'])
    assert saved['heroGold']>=table('BlacksmithRecipe')['110001']['Price']
    assert table('BlacksmithHero')['125']['Trade']==table('BlacksmithRecipe')['110001']['Trade']
    assert any(row['ownedHeroId']==125 for row in saved['deployment']['slots'])
    assert saved['heroId']==125 and saved['items']['83008']>=1
    assert any(event['status']==0 for event in saved['explore']['randomEvents'].values())
    assert saved['buildings']['60002']==1 and not saved['blacksmith']['shelf']
    return path


def open_forge(r, building):
    def ready():
        nav=r.parsed('Navigation',building)
        return nav if nav['input'] and nav['freePointers'] and nav['route'] else None
    r.note('resident-ready',r.wait(ready,'unblocked native joystick and valid resident route',18))
    r.walk_to(building)
    name={60002:'ForgeClick',60003:'AccessoriesClick',60016:'ArmorClick'}[building]
    r.press('UIHomeBuildingEntries',name)
    r.press(FORGE,'RecipesClick',click=False)
    if building==60003:
        r.note('shop-safe-area',json.loads(r.call('EquipmentReviewObserver','ApplySafeArea',True)))
    r.view('shop-'+str(building))


def select(r, identity):
    return r.press('UIBlacksmithEntry','SelectClick',identity)


def manufacture(r):
    # No observer polling or serializing while the one-second fill and reward entrance are on screen.
    try:
        r.call('ForgeFrames','Begin')
        result=r.press('UIBlacksmithConfirm','ConfirmClick')
        time.sleep(2.15)
    finally:
        frames=r.note('production-frames',json.loads(r.call('ForgeFrames','Finish')))
    visible=[f for f in frames if f['progress'] and f['image']]
    finished=[f for f in frames if f['result']]
    if visible and finished:
        changes=[b['time']-a['time'] for a,b in zip(visible,visible[1:])]
        r.note('progress-window',dict(start=visible[0],last=visible[-1],result=finished[0],
               elapsed=finished[0]['time']-visible[0]['time'],frames=len(visible),
               biggestStep=max(changes,default=0),fills=len(set(f['fill'] for f in visible)),
               monotone=all(a['fill']<=b['fill'] for a,b in zip(visible,visible[1:])),
               requiresIndependentReview=True))
    else:
        r.note('missing-frames',dict(visible=len(visible),result=len(finished)))
    return result


def produce(r, recipe):
    select(r,recipe)
    r.press('UIBlacksmithConfirm','ConfirmClick',click=False)
    if r.group=='ring':
        r.note('confirmation-safe-area',json.loads(r.call('EquipmentReviewObserver','ApplySafeArea',True)))
        r.view('safe-manufacture')
    selected=state(r,'pending-manufacture')
    assert selected['selection']==recipe and selected['batch']==1
    costs={row['ItemID']: -row['Amount'] for row in table('BlacksmithCost').values() if row['RecipeID']==recipe}
    result=manufacture(r)
    before,after=verify_money(result,costs)
    item=next(piece for piece in after['shelf'] if piece['id']==before['nextId'])
    assert item['recipeId']==recipe and after['nextId']==before['nextId']+1
    assert after['forged'][str(recipe)]==before['forged'].get(str(recipe),0)+1
    r.press(FORGE,'DetailClose',click=False)
    r.view('single-result')
    r.press(FORGE,'DetailClose')
    time.sleep(.7)
    return item


def trade(r, building, item):
    hero=125
    r.press(FORGE,'HeroClick')
    r.press('UIBlacksmithHero','DealClick',hero)
    r.press('UIDealItem','DealButton',item['id'],click=False)
    r.view('buyer-stock')
    r.press('UIDealItem','DealButton',item['id'])
    r.press('UIBlacksmithConfirm','ConfirmClick',click=False)
    if building==60003:
        r.note('counter-safe-area',json.loads(r.call('EquipmentReviewObserver','ApplySafeArea',True)))
    r.view('counter-order')
    r.call(PROBE,'ConfigureOwner','runtime.village.purchase')
    trace=r.output/f'{r.group}-{building}-counter.jsonl'
    slot=table('BlacksmithRecipe')[str(item['recipeId'])]['Slot']
    ownership=['armor','equipped','rings'][slot]
    def cleaned():
        value=json.loads(r.call(PROBE,'Snapshot'))
        worn=value['economy']['blacksmith'][ownership].get(str(hero))
        if not worn or worn['id']!=item['id'] or value['purchases']:
            return None
        views = value['purchaseViews']
        if views and all(str(hero) not in v['fields']['visuals'] and str(hero) not in v['fields']['results'] for v in views):
            return value
    try:
        r.call(PROBE,'Start',str(trace.resolve()))
        pointer=r.note('confirm-and-close',json.loads(r.call(PROBE,'ConfirmAndClose')))
        assert pointer['confirm']['accepted'] and pointer['close']['accepted']
        order=next(order for order in pointer['confirm']['after']['purchases'] if order['heroId']==hero)
        assert not order['committed'] and order['equipmentId']==item['id']
        r.note('counter-retired',r.wait(cleaned,'actual walking, payment and independent feedback release',100))
    finally:
        r.call(PROBE,'Stop')
    r.note('trade-ledger',check_trade(trace,hero,item,table('BlacksmithRecipe')[str(item['recipeId'])]))


def collect(r, building):
    open_forge(r,building)
    ledger=state(r,'before-income')['blacksmith']
    proceeds=ledger['revenue'] if building==60002 else ledger['income'][str(building)]
    assert proceeds>0
    before,after=verify_money(r.press(FORGE,'CollectClick'),{70001:proceeds})
    assert (after['revenue'] if building==60002 else after['income'][str(building)])==0
    r.press(FORGE,'CloseClick')
    wait_home(r,FORGE)
    return after


def natural(r,path):
    source=original()
    r.note('source',dict(path=str(source),sha256=sha(source),modified=False))
    raw=json.loads(READ(source)['home.homeentity.village'])
    r.enter(source)
    with r.video('production-market-equipment'):
        initial=r.wait(lambda: s if (s:=state(r))['counts'].get('2',0)>raw['explore']['counts']['2'] else None,
                       'actual Area 1 production receipt',120)
        delivered=initial['counts']['2']-raw['explore']['counts']['2']
        assert balance(initial,76001)-balance(raw,76001)==delivered
        assert initial['healthPoints']['125']>0
        r.note('production',initial)
        open_auction(r)
        use_offer(r,6011)
        r.press('UIShopPurchase','AddTen')
        chosen = r.view('material-packs')
        assert (chosen['selectedId'],chosen['quantity'])==(6011,11)
        order=r.press('UIShopPurchase','ConfirmClick')
        verify_money(order,{70001:-11*table('ShopGoods')['6011']['Prices'][0],76001:11})
        receipt=order['committed']['materialTrades'][-1]
        assert receipt['offerId']==6011 and receipt['packs']==11
        r.wait(lambda:not state(r)['flights'],'end of purchase flight',12)
        r.press('UIShop','CloseClick')
        wait_home(r,'UIShop')
        open_forge(r,60002)
        item=produce(r,110001)
        trade(r,60002,item)
    event,report,terminal=r.battle('equipment-paid')
    hero=next(member for lane in report['formation'] for member in lane['members'] if member['ownedHeroId']==125)
    assert item['id'] in hero['equipmentIds'] and hero['attributes']['ruleVersion']==2
    assert hero['attributes']['equipment'][0]==item and hero['attributes']['equipmentHealth']>0
    r.note('frozen-participant',hero)
    entries=[k for k,row in terminal['tax']['entries'].items() if row['attemptId']==report['attemptId']
             and (row['tax'] or row['materials'])]
    with r.video('delivery-and-claim'):
        def settled():
            save=r.observe()['save']
            return save if all(save['tax']['entries'][key]['submitted'] for key in entries) else None
        r.note('returned',r.wait(settled,'real return and tax submission',210))
        ledger=collect(r,60002)
    closed=state(r,'before-restart')
    enter_again(r)
    r.note('restarted-accounting',reconcile(closed,state(r,'resumed')))
    saved=r.note('restarted',r.observe()['save'])
    assert saved['blacksmith']==ledger and receipt in saved['materialTrades']
    assert saved['lastFight']['attemptId']==report['attemptId']
    assert all(saved['tax']['entries'][k]['submitted'] for k in entries)


class GateRestoreError(BaseException):
    pass


def side_store(r,path,building,recipe):
    def mutate(saved):
        saved['buildings'][str(building)]=1
        for row in table('BlacksmithCost').values():
            if row['RecipeID']==recipe:
                saved['items'][str(row['ItemID'])]=row['Amount']*3
    r.enter(fixture(r,path,'declared-building-and-ingredients-'+str(building),mutate))
    try:
        r.call('EquipmentBoundaries','RequestLockedEntry',building)
        locked=r.note('locked-response',r.wait(lambda:json.loads(r.call('EquipmentBoundaries','EntryOutcome')),
                                               'actual system activation and gate response',45))
        assert locked['buildingId']==building and not locked['succeeded']
        if building==60003:
            viewport(r,2400,True)
        with r.video('counter-'+str(building)):
            r.press('UIHome','CloseFeedbackClick',click=False)
            r.view('real-lock-feedback')
            time.sleep(.7)
            r.press('UIHome','CloseFeedbackClick')
            gate=r.note('entry-gate',json.loads(r.call('EquipmentBoundaries','SideStore',building,False)))
            assert gate['Value']==60329 and gate['available'] and not gate['accepted'] and not gate['claimed'] and gate['unchanged']
            open_forge(r,building)
            item=produce(r,recipe)
            trade(r,building,item)
            ledger=collect(r,building)
        if building==60003:
            open_forge(r,building)
            for height in (2160,2340):
                viewport(r,height,False)
            r.press(FORGE,'CloseClick')
    finally:
        try:
            gate=r.note('restored-gate',json.loads(r.call('EquipmentBoundaries','SideStore',building,True)))
            assert gate['Value']==60972 and not gate['available'] and not gate['claimed'] and gate['unchanged']
        except BaseException as error:
            raise GateRestoreError('The gate could not be verified. End the protected session.') from error
        finally:
            if building==60003:
                viewport(r,1920,False)
    closed=state(r,'before-restart')
    enter_again(r)
    resumed=state(r,'retained')
    r.note('restarted-accounting',reconcile(closed,resumed))
    assert resumed['blacksmith']==ledger


def paperwork(r,path,recipe,n,supply=False):
    costs={row['ItemID']:row['Amount']*n for row in table('BlacksmithCost').values() if row['RecipeID']==recipe}
    def alter(data):
        level={520401:16,410401:10}[recipe]
        data['buildings']['60002']=level
        tiers={table('BlacksmithRecipe')[str(key)]['Tier'] for key in table('HomeBuildingLevel')[str(60002000+level)]['NormalFormula']}
        assert max(tiers)==table('BlacksmithRecipe')[str(recipe)]['Tier']
        data['items'].update({str(k):v for k,v in costs.items()})
        data['items'][str(recipe)]=n
        if supply:
            data['items']['76055']-=3
            data['items']['70008']=300
    r.enter(fixture(r,path,'paper-costs-'+str(recipe),alter))
    return costs


def select_paper(r,recipe):
    open_forge(r,60002)
    tier=table('BlacksmithRecipe')[str(recipe)]['Tier']
    r.view('default-tier')
    if recipe==520401:
        r.press(FORGE,'TradeFilter')
        r.view('trade-filter')
    if recipe==520401:
        r.press(FORGE,'PaperInfo')
        r.press(FORGE,'PaperInfoClose',click=False)
        r.view('paper-help')
        time.sleep(.6)
        r.press(FORGE,'PaperInfoClose')
    r.press(FORGE,'TierFilter')
    r.press(FORGE,'TierChoice'+str(tier),click=False)
    r.view('tier-options')
    if tier<6:
        r.note('locked-tier',r.parsed('ShopPointer',FORGE,'TierChoice6',0,False))
    time.sleep(.5)
    r.press(FORGE,'TierChoice'+str(tier))
    r.view('only-held-tier')
    select(r,recipe)
    r.press('UIBlacksmithConfirm','ConfirmClick',click=False)
    assert state(r,'selected')['selection']==recipe
    if recipe==520401:
        preview(r,'UIBlacksmithConfirm','ResultPreviewClick',0,'uncommitted-definition')


def preview(r,owner,button,identity,label):
    initial=state(r)
    r.press(owner,button,identity)
    r.press('UIForgePreview','PreviewClose',click=False)
    r.view(label)
    time.sleep(.7)
    r.press('UIForgePreview','PreviewClose')
    assert state(r,'after-'+label)['blacksmith']==initial['blacksmith']


def supply_ui(r,path):
    recipe=410401
    costs=paperwork(r,path,recipe,1,True)
    panel='UIBlacksmithConfirm'
    with r.video('diamond-shortage'):
        select_paper(r,recipe)
        r.press('UIBlacksmithMaterial','MaterialClick',76055)
        r.view('ingredient-source')
        r.press(panel,'SourceCancel')
        for name in ('SupplyCancel','SupplyConfirm'):
            pointer=r.press(panel,'ConfirmClick')
            verify_money(pointer,{76055:0,70008:0,recipe:0})
            r.press(panel,name,click=False)
            r.view('quote-'+name)
            time.sleep(.35)
            answer=r.press(panel,name)
        left,right=verify_money(answer,{76055:3,70008:-300,recipe:0})
        assert left==right
        r.view('replenished')
        left,right=verify_money(manufacture(r),{recipe:-1,**{k:-v for k,v in costs.items()}})
        assert right['shelf'][-1]['recipeId']==recipe and left['nextId']==right['shelf'][-1]['id']
        r.press(FORGE,'DetailClose')
        time.sleep(.7)
        # Use the next genuine normal formula after the paper has been consumed.
        r.press(FORGE,'RecipesClick')
        select(r,410001)
        r.press('UIBlacksmithMaterial','MaterialClick',76043)
        r.view('source-to-context-guide')
        jump=r.press(panel,'SourceGo')
        r.note('actual-map',r.wait(lambda:value if 'UIBattleEntry' in (value:=r.view())['widgets'] else None,
                                   'actual exploration destination',30))
        time.sleep(1.25)
        r.press('UIBattleEntry','CloseClick')
        wait_home(r,'UIBattleEntry')
        assert state(r,'after-jump')['blacksmith']==right
        assert {'sourceItemId':76043,'guideId':1000017} in jump['reports']


def task_archive(r,label,previous=None):
    payload='-' if previous is None else base64.b64encode(json.dumps(previous['archive']).encode()).decode()
    return r.note('detached-tasks-'+label,json.loads(r.call('EquipmentBoundaries','TaskArchive',payload)))


def batch_ui(r,path):
    recipe=520401
    costs=paperwork(r,path,recipe,3)
    start=task_archive(r,'activated') if r.arguments.mode=='round1' else None
    with r.video('batch-stock'):
        select_paper(r,recipe)
        r.press('UIBlacksmithConfirm','MaximumClick')
        assert state(r,'maximum')['batch']==3
        left,right=verify_money(manufacture(r),{recipe:-3,**{k:-v for k,v in costs.items()}})
        applied=task_archive(r,'committed',start) if start else None
        ids=list(range(left['nextId'],right['nextId']))
        assert len(ids)==3 and [row['id'] for row in right['shelf'][-3:]]==ids
        assert all(row['recipeId']==recipe and len(row['affixes'])==1 for row in right['shelf'][-3:])
        r.press(FORGE,'ResultClose',click=False)
        time.sleep(.9)
        r.view('three-results')
        r.press(FORGE,'ResultClose')
        time.sleep(.8)
        r.press(FORGE,'HeroClick')
        preview(r,'UIBlacksmithHero','WornInspect',125,'worn-preview')
        r.press('UIBlacksmithHero','DealClick',125)
        preview(r,'UIDealItem','DealIconClick',ids[0],'stock-preview')
        r.press(FORGE,'DealToggle')
        r.press(FORGE,'DealFilter')
        r.press('UIDealOption','DealPick')
        r.view('affix-chosen')
        r.press(FORGE,'DealCancelFilter')
        r.press(FORGE,'DealClose')
        r.press(FORGE,'ShelfClick')
        r.press(FORGE,'StockMode')
        r.view('expanded')
        r.press(FORGE,'StockMode')
        select(r,ids[0])
        for expected in (True,False):
            _,after=verify_money(r.press(FORGE,'DetailLock'),{})
            assert next(row for row in after['shelf'] if row['id']==ids[0])['locked']==expected
        _,after=verify_money(r.press(FORGE,'DetailBreak'),{76081:10,76094:2})
        assert not any(row['id']==ids[0] for row in after['shelf'])
        r.press(FORGE,'BatchOpen')
        for identity in ids[1:]:
            r.press('UIForgeStock','TogglePiece',identity)
        r.view('selected-pair')
        _,after=verify_money(r.press(FORGE,'BatchConfirm'),{76081:20,76094:4})
        assert after['shelf']==left['shelf']
        if r.parsed('ShopPointer',FORGE,'BatchClose',0,False):
            r.press(FORGE,'BatchClose')
        r.press(FORGE,'RecipesClick')
        r.view('suggestion-on-normal-tier')
        r.press(FORGE,'RecommendClick')
        r.press('UIBlacksmithConfirm','CancelClick',click=False)
        pending=state(r,'recommended-order')
        r.view('recommended-formula')
        time.sleep(.55)
        r.press('UIBlacksmithConfirm','CancelClick')
        r.press(FORGE,'CloseClick')
        assert pending['selection'] in table('HomeBuildingLevel')['60002016']['NormalFormula']
        assert pending['blacksmith']==after
    enter_again(r)
    assert state(r,'retained')['blacksmith']==after
    if not start:
        return
    restored=task_archive(r,'after-restart',applied)
    assert restored==applied and start['total']+3==restored['total']
    for record,expected in ((start,0),(restored,3)):
        rows=record['archive']['tasks']
        assert len(rows)==31 and all(row['forgeBaseline']==start['total'] and row['progress']==expected for row in rows)


def hero_ui(r,path):
    lib=next(row['PackId'] for row in source('equipmentaffixlib') if row['Lib']==511)
    affix=next(row['ID'] for row in source('equipmentaffixpack') if row['Pack']==lib)
    levels=table('BlacksmithEnhance')
    need=Counter()
    for level in range(9):
        costs=levels[str(52040100+level)]
        need.update(dict(zip(costs['NeedItems'],costs['NeedAmounts'],strict=True)))
    def adjust(data):
        data['explore']['unlockedAreas']=list(range(1,8))
        ledger=data['blacksmith']
        for key,recipe in [('armor',110011),('rings',110021)]:
            ledger[key]={'125':dict(id=ledger['nextId'],recipeId=recipe,level=0,locked=False,affixes=[])}
            ledger['nextId']+=1
        data['blacksmith']['equipped']['125'].update(recipeId=520401,level=0,locked=False,affixes=[affix])
        data['items'].update({str(k):v for k,v in need.items()})
    r.enter(fixture(r,path,'map7-three-slots-and-nine-upgrades',adjust))
    with r.video('hero-equipment'):
        r.press('UIHomeEntry',identity=402)
        r.press('UIHeroCard','SelectClick',125)
        r.press('UIHero','EquipmentClick')
        for slot in (2,3,1):
            r.press('UIHeroGear','SelectPiece',slot)
            r.view('slot-'+str(slot))
        r.press('UIHero','OpenStrength')
        r.press('UIHero','ConfirmStrength',click=False)
        r.view('strength-preview')
        for level in range(9):
            row=levels[str(52040100+level)]
            pointer=r.press('UIHero','ConfirmStrength')
            before,after=verify_money(pointer,{k:-v for k,v in zip(row['NeedItems'],row['NeedAmounts'],strict=True)})
            older,newer=[ledger['equipped']['125'] for ledger in (before,after)]
            assert older['id']==newer['id'] and newer['level']==level+1
            assert len(newer['affixes'])==1+sum(level+1>=key for key in (1,4,7))
            assert pointer['before']['healthPoints']['125']==pointer['committed']['healthPoints']['125']
            time.sleep(1.3)
        time.sleep(.5)
        r.view('strength-committed')
        for name in ('CloseStrength','SkillsClick','BackClick','CloseClick'):
            r.press('UIHero',name)
    enter_again(r)
    assert state(r,'retained')['blacksmith']==after


def listing_ui(r,path):
    def adjust(data):
        data['explore']['unlockedAreas']=list(range(1,7))
        ledger=data['blacksmith']
        # Declare a legitimate location transfer. No forged/sold or task receipt is fabricated.
        piece=ledger['shelf'].pop()
        ledger['listings']=[dict(item=piece,seller=125,price=table('BlacksmithRecipe')[str(piece['recipeId'])]['AuctionPrice'],
                                 expires=621355968000000000+time.time_ns()//100+431990000000)]
    r.enter(fixture(r,path,'map6-existing-shelf-to-unexpired-listing',adjust))
    with r.video('resale'):
        open_auction(r)
        r.press('UIShop','EquipmentClick')
        r.press('UIShopListing','InspectClick')
        r.view('auction-detail')
        time.sleep(.5)
        r.press('UIShop','DismissListing')
        pointer=r.press('UIShopListing','BuyClick')
        before,after=pointer['before'],pointer['committed']
        entry=before['blacksmith']['listings'][0]
        assert balance(before,70001)-balance(after,70001)==entry['price']==after['heroGold']-before['heroGold']
        assert not after['blacksmith']['listings'] and entry['item'] in after['blacksmith']['shelf']
        assert before['blacksmith']['sold']==after['blacksmith']['sold']
        r.view('auction-empty')
        r.press('UIShop','CloseClick')
    enter_again(r)
    assert state(r,'retained')['blacksmith']==after['blacksmith']


def attributes(r,path):
    r.enter(path)
    rows=r.note('projections',json.loads(r.call('EquipmentBoundaries','AttributeInputs')))
    r.note('checked',check_attributes(rows))




def boundaries(r,path):
    r.enter(path)
    errors={}
    for group in ['stock','enhance','resale','supply']:
        try:
            result=r.note(group,json.loads(r.call('EquipmentBoundaries','Inspect',group)))
            r.note(group+'-checks',check_boundary(group,result))
        except Exception:
            errors[group]=traceback.format_exc()
    r.note('boundary-errors',errors)
    assert not errors, errors.keys()


GROUPS={'natural':natural,'armor':lambda r,path:side_store(r,path,60016,110011),
        'ring':lambda r,path:side_store(r,path,60003,110021),'batch':batch_ui,'hero':hero_ui,
        'buyback':listing_ui,'supply':supply_ui,'boundaries':boundaries,'attributes':attributes}


def execute(r,path,mode,groups):
    selected=list(groups or GROUPS)
    results={g:dict(status='unverified') for g in selected}
    for group in selected:
        start=time.monotonic()
        r.group=group
        print(group,flush=True)
        try:
            GROUPS[group](r,path)
            results[group]=dict(status='executed',independentSignoff=False)
        except Exception as error:
            results[group]=dict(status='tool-failure-business-unverified' if r.capture_failure or
                                isinstance(error,(KeyError,AttributeError,TypeError,ImportError)) else 'requires-review',
                                error=traceback.format_exc())
            print(results[group]['error'][-700:],flush=True)
            try:
                r.view('failure-layout')
                state(r,'failure-state')
            except Exception:
                r.note('observation-error',traceback.format_exc())
        finally:
            results[group]['seconds']=time.monotonic()-start
            r.save('groups',results)
            r.note('console',r.cli('console','--type','error','--count','100'))
            r.login()
        if r.capture_failure:
            break
    assert all(row['status']=='executed' for row in results.values()), 'Review groups.json'


def main():
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('label')
    parser.add_argument('--build',action='store_true')
    parser.add_argument('--execute',type=int,choices=[1,2,3])
    parser.add_argument('--groups',nargs='+',choices=[*JOBS,*GROUPS])
    args=parser.parse_args()
    if not __debug__:
        raise RuntimeError('Enable assertions')
    if args.build:
        assert not args.execute
        compile_batch(args.label)
    runner.check_tool(args.label)
    original()
    if not args.execute:
        print('Offline only. No candidate freeze, acceptance run or verdict.')
        return
    assert (args.execute==1 and not args.groups) or (args.execute>1 and args.groups)
    assert len(set(args.groups or []))==len(args.groups or [])
    os.environ.setdefault('DOTNET_ROLL_FORWARD','Major')
    def native(groups):
        runner.Review=EquipmentReview
        runner.GROUPS=GROUPS
        runner.execute=execute
        sys.argv=[str(Path(__file__)),args.label,'round'+str(args.execute),'--execute']
        if args.groups:
            sys.argv += ['--groups',*groups]
        runner.main()
    run_round(args.execute,args.label,args.groups or [*JOBS,*GROUPS],GROUPS,native)


if __name__=='__main__':
    main()
