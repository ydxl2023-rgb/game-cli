"""Only the editor owner runs this script, with an already protected isolated profile."""
import argparse
from collections import Counter
import json
from pathlib import Path
import sys
import time

ROOT = Path(__file__).resolve().parents[3]
sys.path.insert(0, str(ROOT / 'tools/joint5357/orders'))
from play import Player
from proof import table, source
import window_run

WORK = ROOT / 'client/Library/GameCLI/Side81'
window_run.work = WORK
SLOTS = ('equipped', 'armor', 'rings')
KINDS = dict(shop='ShopTypeBuyCumulativeTimes', relic='RelicDrawTimes', enhance='EquipmentEnhancementCount')
SIDE = {r['TaskId'] for r in source('tbtaskunlock') if r['TaskType']['name'] == 'SideTask'}
ROWS = {r['FinishConditionType']['name']: r for r in source('tbtask') if r['TaskID'] in SIDE}
GUIDES = {r['ID']: r for r in source('tbguidetask')}
GOLD = ROWS[KINDS['shop']]['FinishConditionValues']['Param1']


def tasks(state):
    return {row['id']: row for row in state[0]['tasks'] if row['id'] in SIDE}


def tracked(state):
    pool = list(tasks(state).values())[::-1]
    return next((r for s in (1, 0) for r in pool if r['status'] == s), None)


def check_progress(before, after, row, amount):
    expected = {k: dict(v) for k, v in tasks(before).items()}
    current = expected[row['TaskID']]
    if current['status'] == 0:
        current['progress'] = min(row['FinishValue'], current['progress'] + amount)
        current['status'] = int(current['progress'] == row['FinishValue'])
    assert expected == tasks(after), (expected, tasks(after))


def money(pre, post, delta):
    for item, amount in delta.items():
        old, new = (v['items'].get(str(item), 0) for v in (pre, post))
        assert new - old == amount, (item, old, new, amount)


def offers(village):
    level = village['settlementLevel']
    goods = table('HomeSettlement')[str(level)]['Goods']
    grouped = {}
    for key in goods:
        row = table('ShopGoods')[str(key)]
        if row['ShopType'] == GOLD and row['RequiredLevel'] <= level:
            group = row['Group']
            if group not in grouped or grouped[group]['RequiredLevel'] < row['RequiredLevel']:
                grouped[group] = row
    return sorted(grouped.values(), key=lambda r: (r['Order'], r['ID']))


def guide_steps(row):
    key = row['JumpType']
    seen = set()
    while key > 0 and key in GUIDES:
        assert key not in seen
        seen.add(key)
        step = GUIDES[key]
        if step['Action'] == 'GuideFinger':
            yield step['ActionParam'][0]
        elif step['Action'] == 'Wait':
            yield float(step['ActionParam'][0])
        else:
            assert step['Action'] == 'ShowMain'
        key = step['NextID']


def audit_shop(pre, post, offer, success):
    a, b = pre['shop'], post['shop']
    if not success:
        assert a == b and pre['shopPurchases'] == post['shopPurchases']
        money(pre, post, {i: 0 for i in [offer['ItemID'], *offer['CurrencyIDs']]})
        return {}
    receipt = b['receipts'][-1]
    assert b['receipts'][:-1] == a['receipts']
    assert receipt['offerId'] == offer['ID'] and receipt['shopType'] == offer['ShopType']
    assert receipt['packs'] == 1 and receipt['itemId'] == offer['ItemID'] and receipt['amount'] == offer['Amount']
    charges = Counter()
    for item, price in zip(offer['CurrencyIDs'], offer['Prices'], strict=True):
        charges[str(item)] += price
    assert receipt['payments'] == charges
    delta = Counter({str(offer['ItemID']): offer['Amount']})
    delta.subtract(charges)
    money(pre, post, delta)
    field, key = ('goldUsage', offer['Group']) if offer['ShopType'] == GOLD else ('marketUsage', offer['ID'])
    assert b[field][str(key)] == a[field].get(str(key), 0) + 1 <= offer['Limit']
    key = str(offer['ID'])
    assert post['shopPurchases'][key] == pre['shopPurchases'].get(key, 0) + 1
    return receipt


def audit_relic(pre, post):
    old, new = pre.get('relicDraw') or {}, post['relicDraw']
    receipt = new['pending']
    pool = table('RelicPool')[str(receipt['poolId'])]
    assert len(receipt['results']) == 10 and receipt['cost'] == 10 * pool['Price']
    assert new['revision'] == old.get('revision', 0) + 1
    assert new['totalDraws'] == old.get('totalDraws', 0) + len(receipt['results'])
    delta = Counter({pool['TicketID']: -receipt['cost']})
    obtained = set(old.get('owned', {}))
    for result in receipt['results']:
        if result['relicId']:
            key = str(result['relicId'])
            assert key not in obtained
            obtained.add(key)
        else:
            delta[result['itemId']] += result['amount']
    assert obtained == set(new['owned'])
    money(pre, post, delta)
    return receipt


class Business(Player):
    def snap(self, label):
        super().snap(label)
        self.ownership(label)

    def ownership(self, label):
        probe = WORK / 'SideOwnershipCheck.dll'
        if probe.is_file():
            self.inspect()
            self.call('System.Reflection.Assembly', 'LoadFrom', str(probe))
            self.save('owners-' + label, json.loads(self.call('SideOwnershipCheck', 'Snapshot')))

    def call(self, owner, member, *args):
        return super().call('SideBusinessPointer' if owner == 'OrderPointer' else owner, member, *args)

    def guide(self, state, row):
        assert tracked(state)['id'] == row['TaskID'] and tracked(state)['status'] == 0
        self.click('UIHomeSideTask', 'SideTaskClick')
        for step in guide_steps(row):
            if isinstance(step, float):
                time.sleep(step)
            else:
                self.click('', step)

    def shop(self, opt, row, initial):
        if not opt.guide and not self.visible('UIMarketShop'):
            self.click('UIHomeEntry', 'OpenClick', 201, settle=1.2)
        wrong = opt.action == 'wrong'
        if wrong:
            self.click('UIMarketShop', 'MarketTab')
        before = self.ledger('before')
        pre = before[1]
        if wrong:
            offer = table('ShopGoods')[str(opt.offer)]
            assert offer['ShopType'] != GOLD
        else:
            offer = next(r for r in offers(pre) if not opt.offer or r['ID'] == opt.offer)
        self.note('quote', offer)
        success = opt.action in ('shop', 'wrong')
        if opt.action == 'short':
            assert any(pre['items'].get(str(i), 0) < amount
                       for i, amount in zip(offer['CurrencyIDs'], offer['Prices'], strict=True))
        if opt.guide:
            self.guide(initial, row)
        else:
            self.click('UIMarketOffer', 'BuyClick', offer['ID'])
            if offer['Prices']:
                self.snap('quote-confirm')
                self.click('UIShopPurchase', 'CancelClick' if opt.action == 'cancel' else 'ConfirmClick', settle=.8)
        after = self.ledger('after')
        receipt = audit_shop(pre, after[1], offer, success)
        check_progress(before, after, row, int(success and not wrong))
        self.note('order', receipt)
        self.ownership('shop')
        if opt.close:
            if self.visible('UIShopPurchase', 'CancelClick'):
                self.click('UIShopPurchase', 'CancelClick')
            self.click('UIMarketShop', 'CloseClick')

    def relic(self, opt, row, initial):
        if not opt.guide and not self.visible('UIRelicDraw'):
            self.click('UIHomeEntry', 'OpenClick', 403)
            self.click('UIStatue', 'Relic', settle=1.5)
        before = self.ledger('before')
        previous = before[1].get('relicDraw') or {}
        if opt.action == 'resume':
            assert previous.get('pending')
            after = before
        else:
            assert not previous.get('pending')
            if opt.guide:
                self.guide(initial, row)
            else:
                self.click('UIRelicDraw', 'tenExploreBtn')
            self.wait(lambda: self.visible('UIRelicDraw', 'Blocker'), 'committed draw', 45)
            after = self.ledger('after')
            receipt = audit_relic(before[1], after[1])
            check_progress(before, after, row, len(receipt['results']))
            self.note('batch', receipt)
        self.ownership('relic')
        if opt.pending:
            return
        for _ in range(12):
            self.click('UIRelicDraw', 'Blocker', u=.08, v=.08, settle=.95)
            if not any(b['owner'] == 'UIRelicDraw' and b['name'] == 'Blocker' for b in self.inspect()['controls']):
                break
        end = self.ledger('ack')
        assert not end[1]['relicDraw'].get('pending') and tasks(after) == tasks(end)
        assert after[1]['relicDraw']['totalDraws'] == end[1]['relicDraw']['totalDraws']
        if opt.close:
            self.click('UIRelicDraw', 'ExitClick')
            self.click('UIStatue', 'Dismiss')

    def enhance(self, opt, row, initial):
        def piece(state):
            return state[1]['blacksmith'][SLOTS[opt.slot - 1]][str(opt.hero)]
        old = piece(initial)
        key = old['recipeId'] * 100 + old['level']
        costs = table('BlacksmithEnhance')[str(key)]
        assert str(key + 1) in table('BlacksmithEnhance')
        bill = dict(zip(costs['NeedItems'], costs['NeedAmounts'], strict=True))
        success = opt.action == 'enhance'
        assert success == all(initial[1]['items'].get(str(k), 0) >= v for k, v in bill.items())
        if opt.guide:
            before = initial
            self.guide(initial, row)
        else:
            if not self.visible('UIHero'):
                self.click('UIHomeEntry', 'OpenClick', 402)
            if not self.visible('UIHero', 'ConfirmStrength'):
                self.click('UIHeroCard', 'SelectClick', opt.hero)
                self.click('UIHero', 'EquipmentClick')
                self.click('UIHeroGear', 'SelectPiece', opt.slot)
                self.click('UIHero', 'OpenStrength')
            self.snap('equipment')
            before = self.ledger('before')
            assert piece(before) == old
            self.click('UIHero', 'ConfirmStrength')
        after = self.ledger('after')
        new = piece(after)
        assert new['id'] == old['id'] and new['level'] == old['level'] + int(success)
        if not success:
            assert new == old
        money(before[1], after[1], {i: -amount if success else 0 for i, amount in bill.items()})
        check_progress(before, after, row, int(success))
        self.note('equipment-order', dict(before=old, after=new, costs=bill, success=success))
        self.ownership('hero')
        if opt.close:
            for name in ('CloseStrength', 'SkillsClick', 'BackClick', 'CloseClick'):
                self.click('UIHero', name)

    def execute(self, opt):
        kind = dict(cancel='shop', wrong='shop', short='shop', resume='relic', lack='enhance').get(opt.action, opt.action)
        with self.record() as self.recorder:
            self.call('System.Reflection.Assembly', 'LoadFrom', str(WORK / 'SideBusinessPointer.dll'))
            try:
                if opt.height:
                    self.call('MiniwowHomeProbe','SetResolution',1080,opt.height)
                    time.sleep(.9)
                    if opt.safe:
                        self.save('safe-'+str(opt.height),json.loads(self.call('RelicSafePreview','Apply',True)))
                        time.sleep(.85)
                    self.snap('bounds-'+str(opt.height))
                initial = self.ledger('start')
                self.note('sides', tasks(initial))
                if kind == 'claim':
                    reward = tracked(initial)
                    assert reward and reward['status'] == 1 and reward['id'] == opt.task
                    self.click('UIHomeSideTask', 'SideTaskClick', settle=1)
                    after = self.ledger('claimed')
                    assert tasks(after)[opt.task]['status'] == 2
                    assert opt.task not in initial[1]['receipts'] and opt.task in after[1]['receipts']
                    row = next(x for x in ROWS.values() if x['TaskID'] == opt.task)
                    money(initial[1], after[1], {r['Id']:r['Num'] for r in row['Reward']})
                    if opt.close and self.visible('UIChapterReward', 'CloseClick'):
                        self.click('UIChapterReward', 'CloseClick', u=.1, v=.045)
                elif kind != 'inspect':
                    row = ROWS[KINDS[kind]]
                    if opt.action not in ('resume', 'lack', 'short', 'cancel'):
                        assert tasks(initial)[row['TaskID']]['status'] == 0
                    getattr(self, kind)(opt, row, initial)
            finally:
                self.snap('end')
                self.note('result', tasks(self.ledger('end')))
                if opt.safe:
                    self.call('RelicSafePreview','Apply',False)


if __name__ == '__main__':
    parser = argparse.ArgumentParser()
    parser.add_argument('mode')
    parser.add_argument('action', choices=['inspect','shop','wrong','cancel','short','enhance','lack','relic','resume','claim'])
    parser.add_argument('--guide', action='store_true')
    parser.add_argument('--offer', type=int)
    parser.add_argument('--hero', type=int)
    parser.add_argument('--slot', type=int, choices=(1,2,3), default=1)
    parser.add_argument('--task', type=int)
    parser.add_argument('--pending', action='store_true')
    parser.add_argument('--close', action='store_true')
    parser.add_argument('--height',type=int,choices=(1920,2160,2340,2400))
    parser.add_argument('--safe',action='store_true')
    args = parser.parse_args()
    if args.guide and (args.action not in KINDS or args.offer):
        parser.error('Guides choose the target themselves')
    if args.action == 'wrong' and not args.offer:
        parser.error('Use --offer to choose a real market item')
    if args.action in ('enhance','lack') and not args.hero:
        parser.error('Supply the actual equipped hero with --hero')
    if args.pending and (args.action != 'relic' or args.close):
        parser.error('Use --pending only for a fresh draw without --close')
    Business(args.mode).execute(args)
