"""MW-075 cases. Input preparation is explicit; no task records or receipts are synthesized."""
from contextlib import contextmanager
from collections import Counter
from pathlib import Path
import json
import time
import traceback

from prepare import ROOT, sha

VILLAGE = 'home.homeentity.village'
TASKS = 'task.taskcollectionentity.chapterid'
DAY = 86400 * 10_000_000


def table(name):
    return json.loads((ROOT/'client/Assets/Data/Jsons/Excels'/f'{name}Config.bytes').read_bytes())['data']


def state(r, label=None):
    value = r.parsed('ShopState')
    if label:
        r.note(label, value)
    return value


def balance(value, item):
    return value['items'].get(str(item), 0)


def used(value, offer):
    return value['shopPurchases'].get(str(offer), 0)


def committed(before, after, offer, packs):
    row = table('ShopGoods')[str(offer)]
    deltas = Counter({row['ItemID']:row['Amount'] * packs})
    for currency, price in zip(row['CurrencyIDs'], row['Prices'], strict=True):
        deltas[currency] -= price * packs
    for item, change in deltas.items():
        assert balance(after,item) - balance(before,item) == change, (item,change,before,after)
    assert used(after,offer) - used(before,offer) == packs
    assert after['typeCounts'].get(str(row['ShopType']),0) - before['typeCounts'].get(str(row['ShopType']),0) == packs
    assert after['hornCount'] - before['hornCount'] == (packs if offer == 401 else 0)
    assert before['heroGold'] == after['heroGold'] and before['heroGoldById'] == after['heroGoldById']
    assert before['tax'] == after['tax']
    item=str(row['ItemID'])
    assert after['itemCounts'][item]-before['itemCounts'][item] == packs*row['Amount']


def purchase(r, pointer, offer, packs):
    before=pointer['before']
    after=pointer['committed']
    committed(before,after,offer,packs)
    row=table('ShopGoods')[str(offer)]
    observed={(v['condition'],v['param1'],v['value']) for v in pointer['reports']}
    assert ('CumulativeItemPurchaseCount',row['ItemID'],after['itemCounts'][str(row['ItemID'])]) in observed
    assert ('ShopTypeBuyCumulativeTimes',row['ShopType'],after['typeCounts'][str(row['ShopType'])]) in observed
    if offer==401:
        assert ('ItemPurchaseCount',83008,after['hornCount']) in observed
    assert pointer['flights'] > 0 and after['frame']==pointer['frame']
    # Do not hold back the ledger observation until the visual ends.
    landed=r.wait(lambda:s if not (s:=state(r))['flights'] else None, 'flight resource release', 8)
    assert landed['frame']>pointer['frame']
    r.note('landed-'+str(offer),landed)
    return after


def reconcile_dispatch(before, after, item):
    # Area 1 herb collection is an independent receipt even while a widget is open.
    events = [row for row in table("ExploreDispatchEvent").values()
              if row["RewardItemID"] == item and row["AreaID"] == 1]
    assert len(events) == 1
    event = events[0]
    key = str(event["EventType"])
    n = after["counts"].get(key,0) - before["counts"].get(key,0)
    assert n >= 0
    if n:
        assert set(before["dispatchAreas"] + after["dispatchAreas"]) == {1}
    expected = balance(before,item) + n * event["RewardAmount"]
    assert balance(after,item) == expected, (item,expected,balance(after,item))
    return dict(event=event["ID"], count=n, before=balance(before,item), after=expected)


def same_trade(before, after, include_items=True):
    keys = ['shopPurchases','materialTrades','shop','purchases','typeCounts','itemCounts','hornCount']
    if include_items:
        keys.append('items')
    for name in keys:
        assert before[name] == after[name], (name,before[name],after[name])


def enter_again(r):
    r.login()
    r.full_restart()
    r.load_observer()
    r.wait_read(lambda:r.observe()['input'], 'Home input after complete restart', 45)


def wait_home(r, widget):
    r.wait(lambda:widget not in r.view()['widgets'] and r.observe()['input'], 'released ' + widget, 25)


def use_offer(r, offer, button='', click=True):
    return r.press('UIShopOffer' if offer >= 6001 else 'UIMarketOffer', button, offer, click)


def open_auction(r):
    r.walk_to(60019)
    r.press('UIHomeBuildingEntries','MerchantClick')
    r.press('UIShop','MaterialClick',click=False)
    layout = r.wait(lambda:v if (v:=r.view())['cards'] else None,'material cards ready',18)
    r.note('trade-default-layout',layout)
    if 6001 not in {card['id'] for card in layout['cards']}:
        r.press('UIShop','TierClick')
        r.press('UIShop','TierOptionClick')
        r.wait(lambda:any(card['id']==6001 for card in r.view()['cards']),'selected first tier',15)
    r.view('trade-layout')


def market(r):
    r.press('UIHomeEntry',identity=201)
    r.press('UIMarketShop','InfoClick',click=False)
    r.wait(lambda:r.view()['cards'],'asynchronously bound tab')
    return r.view('market-layout')


@contextmanager
def declared_gate(r):
    # The real prerequisite is separately checked with no substitution.
    # In this isolated branch reuse a claimed prerequisite, never forge 61431 or its reward.
    value = r.note('declared-gate-input', r.parsed('ShopGate',61431,60101))
    try:
        assert value['after'] == 60101
        yield
    finally:
        restored = r.note('declared-gate-restore',r.parsed('ShopGate',60101,61431))
        assert restored['after'] == 61431


def fixture(r, path, label, alter):
    prefs = json.loads(path.read_bytes())
    original = prefs[TASKS]
    data = json.loads(prefs[VILLAGE])
    alter(data)
    prefs[VILLAGE] = json.dumps(data,ensure_ascii=False)
    assert prefs[TASKS] == original
    target = r.output / (label + '-declared-fixture.json')
    r.save(target.stem,prefs)
    r.note('isolated-source',dict(source=sha(path), output=sha(target), changes=label, unchangedTaskPayload=True))
    return target


def select_natural(r, checkpoint):
    raw = json.loads(Path(r.protection['typed']).read_bytes())
    saved = json.loads(raw.get(VILLAGE) or '{}')
    tasks = json.loads(raw.get(TASKS) or '{}')
    current = dict(source='protected current user', level=saved.get('settlementLevel',0),
                   gold=balance(saved,70001) if saved.get('items') else 0,
                   hasHospital=saved.get('buildings',{}).get('60018',0) > 0,
                   priorTrade=any(t['id']==60101 and t['status']==2 for t in tasks.get('tasks',[])))
    # Prefer a current legal 413 input over the established shorter 033 route.
    preferred = current['level'] >= 7 and current['gold'] >= 12060 and current['priorTrade'] and current['hasHospital']
    chosen = Path(r.protection['typed']) if preferred else checkpoint
    r.note('input-selection',dict(current=current, selected=str(chosen), sha256=sha(chosen),
                                  natural=True, usedCurrent=preferred))
    return chosen


def material(r,path,smoke=False):
    r.enter(path)
    initial = state(r,'migration')
    assert initial['shop']['originTicks'] > 0
    assert isinstance(initial['nextQuota'],int) and initial['nextQuota'] > 2**53
    assert initial['nextMarket'] > 2**53
    with r.video('preflight-trade' if smoke else 'natural-trade'):
        open_auction(r)
        use_offer(r,6001)
        r.press('UIShopPurchase','PlusClick')
        chosen = r.view('trade-modal')
        assert (chosen['selectedId'],chosen['quantity']) == (6001,2)
        before = state(r,'trade-before')
        pointer=r.press('UIShopPurchase','ConfirmClick')
        purchase(r,pointer,6001,2)
        after = state(r,'trade-after')
        same_trade(pointer['committed'],after,False)
        r.note('landing-reconciliation',reconcile_dispatch(pointer['committed'],after,77001))
        assert len(after['materialTrades']) == len(before['materialTrades']) + 1
        receipt = after['materialTrades'][-1]
        assert receipt['offerId']==6001 and receipt['packs']==2 and receipt['amount']==2 and receipt['cost']==60
        assert receipt['utcTicks'] > 2**53
        r.wait(lambda:'UIShopPurchase' not in r.view()['widgets'], 'purchase window dismissed')
        r.view('after-transaction')
        if r.arguments.mode == 'round1':
            assert r.note('repeated-confirm',r.parsed('ShopReplay'))['result'] != 'Success'
            same_trade(after,state(r,'after-duplicate'),False)
            r.press('UIShop','LogClick')
            r.press('UIShop','LogClose',click=False)
            r.view('daily-report')
            r.press('UIShop','LogClose')
            use_offer(r,6006)
            r.press('UIShopPurchase','AddTen')
            assert r.view('quick-ten')['quantity'] == 11
            r.press('UIShopPurchase','ResetQuantity')
            assert r.view('reset')['quantity'] == 1
            cancel=r.press('UIShopPurchase','CancelClick')
            same_trade(cancel['before'],cancel['committed'])
            same_trade(after,state(r,'cancelled'),False)
        elif not smoke:
            use_offer(r,6006)
            purchase(r,r.press('UIShopPurchase','ConfirmClick'),6006,1)
            r.view('fish-receipt')
        r.press('UIShop','CloseClick')
        wait_home(r,'UIShop')
        if not smoke:
            r.walk_to(60018)
            r.press('UIHomeBuildingEntries','EnterClick')
            r.press('UIHospitalItem',identity=77101,click=False)
            start = state(r,'hospital-before')
            craft=r.press('UIHospitalItem',identity=77101)
            start=craft['before']
            done = r.wait(lambda:s if (s:=state(r))['crafts'].get('77101',0) >
                          start['crafts'].get('77101',0) else None, 'hospital production',20)
            r.note('hospital-after',done)
            assert balance(start,77001)-balance(craft['committed'],77001) == table('VillageSetting')['1']['MaterialCost']
            assert done['crafts']['77101'] == start['crafts'].get('77101',0)+1
            assert balance(craft['committed'],77101)==balance(start,77101)+1
            time.sleep(3.1)
            r.press('UIHospital','CloseClick')
            wait_home(r,'UIHospital')
        terminal = state(r,'before-restart')
        r.return_login('material route')
    enter_again(r)
    loaded = state(r,'restarted')
    same_trade(terminal,loaded,False)
    assert balance(terminal,70001) == balance(loaded,70001)
    r.note('restart-reconciliation',reconcile_dispatch(terminal,loaded,77001))
    if not smoke:
        assert terminal['crafts']==loaded['crafts']
        assert balance(terminal,77101)==balance(loaded,77101)
        r.note('fish-reconciliation',reconcile_dispatch(terminal,loaded,77011))
    if smoke:
        # Branch probes only. No other trade, clock advance or qualification credit.
        clock=r.note('int64-unchanged-clock',r.parsed('ShopClock',str(loaded['ticks'])))
        assert clock['now']==loaded['ticks'] and not clock['changed']
        market(r)
        r.press('UIMarketShop','CloseClick')
        wait_home(r,'UIMarketShop')
        with declared_gate(r):
            market(r)
            r.press('UIMarketShop','MarketTab')
            r.press('UIMarketShop','RefreshClick')
            r.press('UIMarketShop','RefreshCancel')
            r.press('UIMarketShop','CloseClick')
            wait_home(r,'UIMarketShop')
        same_trade(loaded,state(r,'branch-cancel'),False)


def gold(r,path):
    r.enter(path)
    with r.video('gold-natural'):
        market(r)
        r.press('UIMarketShop','InfoClick')
        r.press('UIMarketShop','InfoClose',click=False)
        r.view('gold-help')
        r.press('UIMarketShop','InfoClose')
        before = state(r,'gold-before')
        level = before['settlementLevel']
        listings = table('HomeSettlement')[str(level)]['Goods']
        rows = table('ShopGoods')
        group = 5 if level >= 7 else 1
        offer = max((rows[str(i)] for i in listings if rows[str(i)]['Group']==group
                     and rows[str(i)]['RequiredLevel']<=level),key=lambda x:x['RequiredLevel'])
        use_offer(r,offer['ID'],'BuyClick')
        purchase(r,r.press('UIShopPurchase','ConfirmClick'),offer['ID'],1)
        after = state(r,'gold-after')
        assert used(after,offer['ID']) == used(before,offer['ID']) + 1
        r.view('gold-sold-out')
        r.press('UIMarketShop','CloseClick')
        wait_home(r,'UIMarketShop')
        if offer['ID']==413:
            r.button('MapClick')
            r.button('MapMotion_SearchBtn')
            r.button('SearchBtn')
            paid = r.note('paid-search', r.observe()['save'])
            assert balance(paid,83009)==balance(after,83009)-1
            r.button('CloseBtn')
        else:
            r.note('ticket-scope',{'naturalLevel':level,'selected':offer['ID'],'natural413':False})
    enter_again(r)
    same_trade(after,state(r,'gold-restarted'),False)


def viewport(r,height,inset):
    r.call('MiniwowHomeProbe','SetResolution',1080,height)
    r.wait(lambda:r.view()['height']==height,'native height '+str(height),20)
    r.note('insets-'+str(height),json.loads(r.call('EquipmentReviewObserver','ApplySafeArea',inset)))
    data=r.view('geometry-'+str(height))
    assert data['width']==1080 and data['height']==height
    return data


def bazaar(r,path):
    r.enter(path)
    baseline = state(r,'market-initial')
    assert not baseline['marketAvailable']
    market(r)
    r.note('gated-tab', r.parsed('ShopPointer','UIMarketShop','MarketTab',0,False))
    r.press('UIMarketShop','CloseClick')
    wait_home(r,'UIMarketShop')
    with declared_gate(r):
        assert state(r,'declared-access')['marketAvailable']
        try:
            viewport(r,2400,True)
            with r.video('market-2400-safe'):
                market(r)
                viewport(r,2400,True)
                r.press('UIMarketShop','MarketTab')
                use_offer(r,401,'BuyClick',False)
                r.view('market-before-refresh')
                r.press('UIMarketShop','RefreshClick')
                cancel=r.press('UIMarketShop','RefreshCancel')
                same_trade(cancel['before'],cancel['committed'])
                same_trade(baseline,state(r,'cancelled-refresh'),False)
                purchase(r,use_offer(r,401,'BuyClick'),401,1)
                first=state(r,'free-horn')
                assert used(first,401) == used(baseline,401) + 1
                r.press('UIMarketShop','RefreshClick')
                r.press('UIMarketShop','RefreshConfirm',click=False)
                r.view('only-second-free-pending')
                r.press('UIMarketShop','RefreshConfirm')
                renewed=state(r,'manual-refresh')
                assert renewed['refreshCount']==0 and renewed['shopPurchases']==first['shopPurchases']
                assert renewed['shop']['generation'] > first['shop']['generation']
                assert balance(renewed,83008)==balance(first,83008)
                purchase(r,use_offer(r,402,'BuyClick'),402,1)
                second=state(r,'free-diamond')
                assert used(second,402) == used(renewed,402) + 1
                use_offer(r,405,'BuyClick')
                purchase(r,r.press('UIShopPurchase','ConfirmClick'),405,1)
                whistle=state(r,'whistle')
                assert used(whistle,405) == used(second,405) + 1
                r.view('market-post-purchase')
            for h in (2160,2340):
                data=viewport(r,h,False)
                assert any(p['name']=='UIMarketShop' for p in data['pages'])
            r.press('UIMarketShop','CloseClick')
            wait_home(r,'UIMarketShop')
        finally:
            viewport(r,1920,False)
    enter_again(r)
    loaded=state(r,'market-restarted')
    same_trade(whistle,loaded,False)
    assert loaded['refreshCount']==0
    assert loaded['shop']['originTicks']==baseline['shop']['originTicks']


def clock(r,path):
    r.enter(path)
    with declared_gate(r):
        market(r)
        r.press('UIMarketShop','MarketTab')
        use_offer(r,401,'BuyClick')
        r.press('UIMarketShop','RefreshClick')
        r.press('UIMarketShop','RefreshConfirm')
        start=state(r,'start')
        assert start['refreshCount']==0
        use_offer(r,403,'BuyClick')
        r.press('UIShopPurchase','ConfirmClick',click=False)
        initial=state(r,'quote')
        def advance(ticks,label):
            assert type(ticks) is int and ticks>2**53
            clock=r.note(label+'-clock',r.parsed('ShopClock',str(ticks)))
            assert clock['now']==ticks
            return state(r,label+'-state')
        next_market=start['nextMarket']
        first=advance(next_market-1,'before-first')
        changed=advance(next_market,'at-first')
        assert changed['shop']['generation'] > first['shop']['generation']
        stale=r.press('UIShopPurchase','ConfirmClick')
        same_trade(stale['before'],stale['committed'])
        expired=state(r,'after-stale')
        assert expired['shopPurchases']==initial['shopPurchases']
        assert balance(expired,83008)==balance(initial,83008) and balance(expired,70008)==balance(initial,70008)
        for i in (1,2):
            next_market+=DAY//3
            changed=advance(next_market,'stage-'+str(i))
            assert changed['shop']['marketTicks']==next_market
        deadline=start['nextQuota']
        assert deadline > next_market-1
        assert advance(deadline-1,'quota-before')['refreshCount']==0
        topped=advance(deadline,'quota-at')
        assert topped['refreshCount']==1 and topped['nextQuota']==deadline+DAY
        later=advance(deadline+5*DAY,'offline')
        assert later['refreshCount']==1 and later['nextQuota']==deadline+6*DAY
        reverted=advance(start['ticks'],'rollback')
        same_trade(later,reverted,False)
        assert later['refreshCount']==reverted['refreshCount']
        assert reverted['shopPurchases']==start['shopPurchases']
    enter_again(r)
    saved=state(r,'restarted')
    assert saved['shop']['originTicks']==start['shop']['originTicks']
    assert saved['nextQuota']==later['nextQuota'] and saved['nextMarket']==later['nextMarket']


def levels(r,path):
    def mutate(d):
        d['settlementLevel']=6
        d['items']['70001']=200000
        e=d['explore']
        e['unlockedAreas']=list(range(1,7))
        e['viewedAreas']=list(range(1,7))
        data=table('ExploreLevel')
        for i in range(2,7):
            e['areaLevels'][str(i)]=min(v['ID'] for v in data.values() if v['AreaID']==i)
    r.enter(fixture(r,path,'level6-area6-gold200000',mutate))
    with r.video('tiers-and-locks'):
        market(r)
        assert 413 in state(r,'eligibility-six')['locked']
        r.wait(lambda:any(c['id']==413 for c in r.view()['cards']),'actual 413 lock')
        layout=r.view('six-locked')
        assert any(c['id']==413 for c in layout['cards'])
        r.press('UIMarketShop','CloseClick')
        wait_home(r,'UIMarketShop')
        open_auction(r)
        for i in range(2,7):
            r.press('UIShop','TierClick')
            r.press('UIShop','TierOption'+str(i))
            expected={g['ID'] for g in table('ShopGoods').values() if g['ShopType']==6 and g['Tier']==i}
            r.wait(lambda:expected=={c['id'] for c in r.view()['cards']},'actual tier '+str(i),10)
            r.view('tier-'+str(i))
        use_offer(r,6016)
        r.press('UIShopPurchase','AddHundred')
        assert r.view('tier6-hundred')['quantity']==100
        before=state(r,'before-tier6')
        purchase(r,r.press('UIShopPurchase','ConfirmClick'),6016,100)
        assert used(state(r,'after-tier6'),6016) == used(before,6016) + 100
        r.press('UIShop','CloseClick')


def ticket(r,path):
    def mutate(d):
        d['settlementLevel']=7
    r.enter(fixture(r,path,'declared-village-seven-only',mutate))
    with r.video('declared-413-search'):
        market(r)
        initial=state(r,'unlocked-seven')
        assert 413 not in initial['locked'] and 413 in initial['goldOffers']
        use_offer(r,413,'BuyClick')
        purchase(r,r.press('UIShopPurchase','ConfirmClick'),413,1)
        r.press('UIMarketShop','CloseClick')
        wait_home(r,'UIMarketShop')
        r.button('MapClick')
        r.button('MapMotion_SearchBtn')
        r.button('SearchBtn',False)
        before=r.note('before-paid-search',r.observe()['save'])
        r.button('SearchBtn')
        after=r.note('after-paid-search',r.observe()['save'])
        assert balance(before,83009)==2 and balance(after,83009)==1
        assert len(after['explore']['search']['purchases'])==len(before['explore']['search']['purchases'])+1
        r.button('CloseBtn')
    enter_again(r)
    assert balance(state(r,'paid-search-restart'),83009)==1


def whistle(r,path):
    r.enter(path)
    with declared_gate(r):
        with r.video('declared-whistle-recruit'):
            market(r)
            r.press('UIMarketShop','MarketTab')
            use_offer(r,405,'BuyClick')
            paid=purchase(r,r.press('UIShopPurchase','ConfirmClick'),405,1)
            r.press('UIMarketShop','CloseClick')
            wait_home(r,'UIMarketShop')
            r.walk_to(60004)
            r.press('UIHomeRecruitEntry','HornClick')
            r.press('UIRecruitCall','DrawClick',click=False)
            previous=r.note('pre-call',r.observe()['save']['recruit'])
            click=r.press('UIRecruitCall','DrawClick')
            actual=r.note('paid-call',r.observe()['save']['recruit'])
            assert actual['regularCount']==previous['regularCount']+1
            assert balance(click['before'],81001)==balance(paid,81001)
            assert balance(click['before'],81001)-balance(click['committed'],81001)==1
            token=actual['pendingCallReceipt']
            if any(entry.get('callReceipt')==token and token for entry in actual['pendingRewards']):
                r.press('UIHeroReward','CloseClick',timeout=45)
            r.press('UIRecruitCall','ResultCloseClick',timeout=45)
            r.wait(lambda:not r.observe()['save']['recruit']['pendingCall'],'reward acknowledged',20)
    enter_again(r)
    assert balance(state(r,'whistle-restart'),81001)==balance(paid,81001)-1


def real_window(r,path):
    # Use a declared migration phase, then let the actual Home session clock cross
    # the allowance boundary. No manual AdvanceShop, capture decode or hashing in the interval.
    r.enter(path)
    with declared_gate(r):
        market(r)
        r.press('UIMarketShop','MarketTab')
        r.press('UIMarketShop','RefreshClick')
        r.press('UIMarketShop','RefreshConfirm')
        assert state(r,'spent-allowance')['refreshCount']==0
        r.press('UIMarketShop','CloseClick')
        wait_home(r,'UIMarketShop')
    r.login()
    current=json.loads(r.call('MiniwowChapterProbe','CapturePreferences'))
    prior=json.loads(current[VILLAGE])
    assert prior['shop']['quotaCycle']==0
    deadline=621355968000000000 + time.time_ns()//100 + 30*10_000_000
    prior['shop']['originTicks']=deadline-DAY
    current[VILLAGE]=json.dumps(prior,ensure_ascii=False)
    r.save('real-window-declared-origin',current)
    r.enter(r.output/'real-window-declared-origin.json')
    before=state(r,'closed-before')
    assert before['ticks']<deadline and before['refreshCount']==0 and before['nextQuota']==deadline
    recovered=r.wait(lambda:s if (s:=state(r))['refreshCount']==1 else None,'real quota recovery',35)
    r.note('closed-after',recovered)
    assert recovered['nextQuota']==deadline+DAY and recovered['ticks']>=deadline
    assert recovered['shopPurchases']==before['shopPurchases']


def copy_text(key):
    return table('Language')[str(table('CommonText')[str(key)]['Context'])].replace('\\n','\n')


def help_pages(r,path):
    r.enter(path)
    with declared_gate(r), r.video('information-both-tabs'):
        market(r)
        for tab in ('18','4'):
            if tab=='4':
                r.press('UIMarketShop','MarketTab')
                use_offer(r,401,'BuyClick',False)
            for attempt in range(2):
                r.press('UIMarketShop','InfoClick')
                r.press('UIMarketShop','InfoClose',click=False)
                page=r.note('help-'+tab+'-'+str(attempt),r.parsed('ShopHelp',False))
                assert page['text']==copy_text(table('ShopShow')[tab]['InfoTextID'])
                assert page['visible']>0 and page['height']>0 and abs(page['offset'])<1
                if not attempt:
                    r.parsed('ShopHelp',True)
                    end=r.note('wheel-'+tab,r.parsed('ShopHelp',False))
                    assert abs(end['offset']-max(0,page['height']-page['window']))<1
                r.press('UIMarketShop','InfoClose')
        r.press('UIMarketShop','CloseClick')
        wait_home(r,'UIMarketShop')


def rejection(r,path):
    r.enter(path)
    with declared_gate(r), r.video('refresh-refusals'):
        market(r)
        r.press('UIMarketShop','MarketTab')
        use_offer(r,401,'BuyClick',False)
        r.press('UIMarketShop','RefreshClick')
        r.press('UIMarketShop','RefreshConfirm',click=False)
        initial=state(r,'warning')
        r.note('cross',r.parsed('ShopClock',str(initial['nextMarket'])))
        def denied(button,key):
            ptr=r.press('UIMarketShop',button)
            same_trade(ptr['before'],ptr['committed'])
            assert any(t['name']=='Feedback' and t['text']==copy_text(key)
                       for p in r.view('refusal-'+button)['pages'] for t in p['labels'])
            return ptr['committed']
        stale=denied('RefreshConfirm',92130999)
        assert stale['shop']['generation']>initial['shop']['generation'] and stale['refreshCount']==1
        r.press('UIMarketShop','RefreshClick')
        r.press('UIMarketShop','RefreshConfirm',click=False)
        def no_feedback(label):
            assert not any(t['name']=='Feedback' for p in r.view(label)['pages'] for t in p['labels'])
        no_feedback('renewed-warning')
        renewed=r.press('UIMarketShop','RefreshConfirm')['committed']
        assert renewed['refreshCount']==0 and renewed['shop']['generation']==stale['shop']['generation']+1
        no_feedback('success')
        time.sleep(1.2)
        no_feedback('success-visible')
        exhausted=denied('RefreshClick',92130998)
        same_trade(renewed,exhausted,False)
        assert exhausted['refreshCount']==0 and balance(renewed,70008)==balance(exhausted,70008)
        r.press('UIMarketShop','CloseClick')
        wait_home(r,'UIMarketShop')


GROUPS={'information':help_pages,'refusal':rejection,'material':material,'gold':gold,'bazaar':bazaar,'clock':clock,'levels':levels,
        'ticket':ticket,'whistle':whistle,'real-window':real_window}


def execute(r,path,mode,groups):
    natural=select_natural(r,path)
    selected=['preflight'] if mode=='preflight' else list(groups or GROUPS)
    results={}
    for name in selected:
        r.group=name
        start=time.monotonic()
        print(name,flush=True)
        results[name]=dict(status='interrupted')
        try:
            if name=='preflight':
                material(r,natural,True)
            else:
                GROUPS[name](r,natural if name in ('material','gold') else path)
            results[name]=dict(status='executed',independentSignoff=False)
        except Exception as e:
            category='tool-failure-business-unverified' if r.capture_failure or isinstance(e,(AttributeError,KeyError,TypeError,ImportError)) else 'requires-review'
            results[name]=dict(status=category,error=traceback.format_exc())
            print(results[name]['error'][-800:],flush=True)
            try:
                r.view('failure-layout')
                state(r,'failure-state')
            except Exception:
                r.note('observation-error',traceback.format_exc())
        finally:
            results[name]['seconds']=time.monotonic()-start
            r.save('groups',results)
            r.note('console',r.cli('console','--type','error','--count','100'))
            r.login()
        if r.capture_failure:
            for pending in selected[selected.index(name)+1:]:
                results[pending]=dict(status='tool-failure-business-unverified',cause='shared-capture')
            r.save('groups',results)
            break
    assert all(v['status']=='executed' for v in results.values()), 'See groups.json for all completed and blocked cases'

