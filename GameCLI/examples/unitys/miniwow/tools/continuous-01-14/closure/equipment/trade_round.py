"""MW034/077. Existing inventory only, no save mutation or standalone runner."""
from copy import deepcopy
from focus import *


BUYER = 143
ORDERS = ((60016, 'armor', 15, 110111, 28), (60003, 'rings', 20, 110121, 31))


def exchange(left, right, order):
    shop, slot, item, recipe, replaced = order
    rule = config('BlacksmithRecipe')[str(recipe)]
    price = rule['Price']
    assert rule['BuildingID'] == shop and price == 185
    assert left['items'] == right['items'] and left['heroGold'] == right['heroGold']
    assert right['heroGoldById'] == {**left['heroGoldById'], str(BUYER): wallet(left, BUYER) - price}
    expected = deepcopy(left['blacksmith'])
    old = expected[slot][str(BUYER)]
    assert old['id'] == replaced and not old['locked']
    piece, = [p for p in expected['shelf'] if p['id'] == item]
    assert piece['recipeId'] == recipe and not piece['locked']
    expected['shelf'].remove(piece)
    expected[slot][str(BUYER)] = piece
    expected['sold'][str(recipe)] += 1
    assert expected['income'][str(shop)] == 0
    expected['income'][str(shop)] = price
    if len(right['blacksmith']['listings']) > len(expected['listings']):
        listing = right['blacksmith']['listings'][-1]
        assert listing['item'] == old and listing['seller'] == BUYER and listing['expires'] > 0
        assert listing['price'] == config('BlacksmithRecipe')[str(old['recipeId'])]['AuctionPrice']
        expected['listings'].append(listing)
    else:
        expected['shelf'].append(old)
    assert right['blacksmith'] == expected


class Trade(Focus):
    def representative(self):
        self.group = self.current_case = self.arguments.case
        self.enter(self.arguments.source)
        self.home()
        for order in ORDERS:
            with self.segment('trade-' + str(order[0])):
                self.trade(order)

    def trade(self, order):
        shop, slot, item, recipe, replaced = order
        self.open_store(shop)
        self.press(equip.FORGE, 'HeroClick')
        self.press('UIBlacksmithHero', 'DealClick', BUYER)
        self.press('UIDealItem', 'DealButton', item, click=False)
        probe = equip.PROBE
        self.call(probe, 'ConfigureOwner', 'runtime.village.purchase')
        before = self.money()
        assert before['blacksmith'][slot][str(BUYER)]['id'] == replaced
        assert not json.loads(self.call(probe, 'Snapshot'))['purchases']
        if slot == 'armor':
            self.press(equip.FORGE, 'DealClose')
            assert not json.loads(self.call(probe, 'Snapshot'))['purchases']
            assert assets(self.money()) == assets(before)
            self.mark('cancel-no-charge')
            self.press('UIBlacksmithHero', 'DealClick', BUYER)
            self.press('UIDealItem', 'DealButton', item, click=False)
        else:
            assert [p['id'] for p in before['blacksmith']['shelf']
                    if config('BlacksmithRecipe')[str(p['recipeId'])]['BuildingID'] == shop] == [item]
        time.sleep(1)
        trace = self.output / ('trade-' + str(shop) + '-counter.jsonl')
        self.call(probe, 'Start', str(trace))
        try:
            if slot == 'rings':
                Shops.double(self, 'UIDealItem', 'DealButton')
            else:
                self.press('UIDealItem', 'DealButton', item)
            self.press(equip.FORGE, 'CloseClick')

            def settled():
                snap = json.loads(self.call(probe, 'Snapshot'))
                return not snap['purchases'] and snap['economy']['blacksmith'][slot][str(BUYER)]['id'] == item

            self.wait(settled, 'counter payment and release', 110)
            self.home()
        finally:
            self.call(probe, 'Stop')
        frames = lines(trace)
        assert frames[-1]['samplerStopped'] and not any('samplerError' in f for f in frames)
        live = [f for f in frames if f.get('homePresent')]
        events = [(i, p) for i, f in enumerate(live) for p in f['purchases'] or []]
        assert all(p['heroId'] == BUYER and p['equipmentId'] == item for i, p in events)
        identity, = {p['purchaseId'] for i, p in events}
        first = next(i for i, p in events if p['committed'])
        assert identity and first > events[0][0]
        route = live[first - 1]['actualOwnerFields']['routes'][str(BUYER)]
        assert route['arrived'] and route['arrivedSeconds'] < .5
        exchange(live[first - 1]['economy'], live[first]['economy'], order)
        self.note('payment-' + slot, dict(purchase=identity, frame=live[first]['frame']))
        _, sold = self.mark('sold-' + slot)
        assert sold['blacksmith'] == live[first]['economy']['blacksmith']
        assert wallet(before, BUYER) - wallet(sold, BUYER) == 185
        self.open_store(shop)
        cash = self.money()
        assert cash['blacksmith']['income'][str(shop)] == 185
        Shops.double(self, equip.FORGE, 'CollectClick')
        self.wait(lambda: self.money()['blacksmith']['income'][str(shop)] == 0, 'income cleared', 15)
        self.press(equip.FORGE, 'CloseClick')
        self.home()
        _, done = self.mark('collected-' + slot)
        expected = deepcopy(cash['blacksmith'])
        expected['income'][str(shop)] = 0
        assert done['blacksmith'] == expected
        assert done['items'] == {**cash['items'], '70001': balance(cash, 70001) + 185}
        assert all(done[k] == cash[k] for k in ('heroGold', 'heroGoldById', 'receipts'))
