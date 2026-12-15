"""MW-034 historical-only routes. One operator. Default execution never touches Unity."""
import argparse
import json
from pathlib import Path
import sys
import time
import uuid

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from verified_session import BASE, Session, digest, execute, read, verify
from history import RECRUITED, DRAW_HASH
from late import balance, config, current, dialogues, equip, verify_prefix, wallet

OLD = BASE/'MW054/20261214-105718-late'
SOURCES = {
    'armor-talk': (OLD/'0004-entered-natural-preferences.json',
                   'fe998ba504d962734a9c2e749c0e842a23f1649b9490de96be080807086f1822', 61082),
    'ring-talk': (OLD/'0082-building-60003001-natural-preferences.json',
                  '8a4f14723331e7104ce86c735855176d540f995377dcb2ebe4b1077bc7d8a582', 61088),
    'sales': (RECRUITED, DRAW_HASH, None)
}
STOCK = [(60016, 11, 110011, 'armor'), (60003, 12, 110021, 'rings')]
HERO = 139


def inventory(home, sale):
    shop, item, recipe, slot = sale
    row = config('BlacksmithRecipe')[str(recipe)]
    assert row['BuildingID'] == shop and row['Price'] == 113 and row['Quality'] == 0
    assert home['buildings'][str(shop)] >= row['Level']
    assert HERO in {home['heroId'], *home['recruit']['heroes']} and wallet(home, HERO) >= row['Price']
    smith = home['blacksmith']
    assert smith['income'].get(str(shop), 0) == 0
    pieces = [p for p in smith['shelf'] if p['id'] == item]
    assert len(pieces) == 1 and pieces[0]['recipeId'] == recipe and not pieces[0]['locked']
    return pieces[0]


def check(case):
    path, expected, task = SOURCES[case]
    assert digest(path) == expected
    tasks, home = verify_prefix(read(path))
    if task:
        row = config('RecruitStep')[str(task)]
        assert current(tasks, task)['status'] == 0 and current(tasks, row['RequiredTaskID'])['status'] == 2
        assert task not in home['receipts'] and task not in home['recruit']['completed']
        assert home['buildings'][str(row['BuildingID'])] >= row['RequiredBuildingLevel']
        assert len([r for r in dialogues if r['GroupID'] == row['DialogueGroupID']]) == 1
    else:
        for sale in STOCK:
            inventory(home, sale)
        assert wallet(home, HERO) >= 226
    print(case, tasks['chapterId'], expected, flush=True)
    return path, expected


def assets(home):
    return (home['blacksmith'], home['heroGold'], home['heroGoldById'], balance(home, 70001), home['receipts'])


class Shops(Session):
    def double(self, owner, name):
        # The frozen observer raycasts again after the first click. A closed target is not a second delivery.
        ready = self.press(owner, name, click=False)
        assert ready['owns'] and ready['owner'] == owner and ready['name'] == name
        assert self.media.active and time.monotonic() < self.arguments.deadline
        self.media.check()
        token = uuid.uuid4().hex
        self.journal('native', token=token, member='DoubleTap', owner='Chapter076Observer',
                     args=[name], parent=self.parent, target=owner)
        raw = self.call('Chapter076Observer', 'DoubleTap', name)
        self.journal('native', token=token, reply=raw)
        pair = self.note('double-'+name, json.loads(raw))
        assert len(pair) == 2 and pair[0] and pair[0]['accepted']
        for pointer in pair:
            if pointer:
                assert pointer['name'] == name and pointer['frame'] == pair[0]['frame']
                assert all(abs(pointer[k]-pair[0][k]) < 1 for k in ('x', 'y'))
                self.media.event('native-double', token=token, **pointer)
        self.note('actual-dispatches', dict(name=name, count=sum(bool(p and p['accepted']) for p in pair)))

    def line(self, task, row):
        if not any(t['name'] == 'Dialogue' for t in self.observe()['texts']):
            self.home()
            self.jump(task)
            entry = {60016:'ArmorClick', 60003:'AccessoriesClick'}[row['BuildingID']]
            self.press('UIHomeBuildingEntries', entry, timeout=65)
        source, = [r for r in dialogues if r['GroupID'] == row['DialogueGroupID']]
        def shown():
            state = self.observe()
            if any(t['name'] == 'Dialogue' and t['text'] == source['Content'] for t in state['texts']):
                return state
        state = self.note('line', self.wait(shown, 'complete original dialogue', 45))
        assert current(state, task)['status'] == 'Active'
        assert task not in state['save']['recruit']['completed'] and task not in state['save']['receipts']

    def conversation(self, task):
        row = config('RecruitStep')[str(task)]
        with self.segment('interrupt-'+str(task)):
            self.line(task, row)
            _, before = self.mark('before-interrupt')
        self.login()
        self.full_restart()
        self.load_observer()
        with self.segment('return-'+str(task)):
            tasks, home = self.mark('after-interrupt')
            assert current(tasks, task)['status'] == 0 and home['receipts'] == before['receipts']
            assert home['recruit']['completed'] == before['recruit']['completed']
            self.line(task, row)
            self.double('UIRecruit', 'ContinueClick')
            self.wait(lambda: current(self.observe(), task)['status'] == 'Completed', 'actual confirmation', 25)
            self.home()
            _, pending = self.mark('pending')
            assert pending['recruit']['completed'].count(task) == 1 and pending['receipts'] == before['receipts']
            assert pending['buildingUpgradeReceipts'] == before['buildingUpgradeReceipts']
        self.claim(task)
        self.restart_check('talk-paid')
        _, saved = self.mark('talk-restored')
        assert saved['receipts'].count(task) == saved['recruit']['completed'].count(task) == 1

    def order(self, sale, interrupt):
        shop, item, recipe, slot = sale
        before = self.money()
        piece = inventory(before, sale)
        self.open_store(shop)
        arrived=self.money()
        gain=0
        for service in ('hospital','inn'):
            records=set(before[service]['collectionReceipts'])
            now=set(arrived[service]['collectionReceipts'])
            n=len(now-records)
            assert records<=now and n in (0,1)
            if service=='hospital':
                assert arrived['hospitalCollections']-before['hospitalCollections']==n
            if n:
                assert before[service+'Revenue']>0 and arrived[service+'Revenue']==0
                gain+=before[service+'Revenue']
        assert balance(arrived,70001)==balance(before,70001)+gain
        assert inventory(arrived,sale)==piece and wallet(arrived,HERO)==wallet(before,HERO)
        self.note('store-arrival',dict(collection=gain,shop=shop))
        before=arrived
        self.press(equip.FORGE, 'HeroClick')
        self.press('UIBlacksmithHero', 'DealClick', HERO)
        self.press('UIDealItem', 'DealButton', item)
        self.press('UIBlacksmithConfirm', 'ConfirmClick', click=False)
        probe = equip.PROBE
        self.call(probe, 'ConfigureOwner', 'runtime.village.purchase')
        trace = self.output/(self.group+'-counter.jsonl')
        self.call(probe, 'Start', str(trace))
        try:
            if interrupt:
                order = self.note('initial-order', json.loads(self.call(probe, 'ConfirmAndClose')))
                assert order['confirm']['accepted'] and order['close']['accepted']
                self.login()
            else:
                self.double('UIBlacksmithConfirm', 'ConfirmClick')
                self.press(equip.FORGE, 'CloseClick')
                def settled():
                    snap = json.loads(self.call(probe, 'Snapshot'))
                    if snap['purchases'] == [] and snap['economy']['blacksmith'][slot].get(str(HERO)) == piece:
                        return snap
                self.note('settled', self.wait(settled, 'actual hero purchase cleanup', 110))
                self.home()
        finally:
            self.call(probe, 'Stop')
        frames = [json.loads(line) for line in trace.read_text(encoding='utf-8-sig').splitlines() if line]
        assert frames[-1]['samplerStopped'] and not any('samplerError' in f for f in frames)
        live = [f for f in frames if f.get('homePresent')]
        orders = [(n, p) for n, f in enumerate(live) for p in f['purchases'] or []
                  if p['heroId'] == HERO and p['equipmentId'] == item]
        ids = {p['purchaseId'] for _, p in orders}
        assert len(ids) == 1 and all(ids)
        paid = [n for n, p in orders if p['committed']]
        if interrupt:
            self.note('retired', dict(purchase=sorted(ids), committed=bool(paid)))
            return before, ids, paid
        assert paid and paid[0] > 0
        previous, committed = live[paid[0]-1], live[paid[0]]
        route = previous['actualOwnerFields']['routes'][str(HERO)]
        assert route['arrived'] and route['arrivedSeconds'] < .5
        self.check_paid(sale, previous['economy'], committed['economy'])
        self.note('payment-frame', dict(purchase=sorted(ids), frame=committed['frame']))
        return before, ids, paid

    def check_paid(self, sale, a, b):
        shop, item, recipe, slot = sale
        piece = inventory(a, sale) if 'buildings' in a else next(p for p in a['blacksmith']['shelf'] if p['id'] == item)
        left, right = a['blacksmith'], b['blacksmith']
        assert wallet(a, HERO)-wallet(b, HERO) == 113 and balance(a, 70001) == balance(b, 70001)
        assert right[slot][str(HERO)] == piece and all(p['id'] != item for p in right['shelf'])
        assert right['sold'][str(recipe)] == left['sold'].get(str(recipe), 0)+1
        assert right['income'][str(shop)]-left['income'].get(str(shop), 0) == 113
        if str(HERO) in left[slot]:
            assert left[slot][str(HERO)] in right['shelf']

    def stores(self):
        for sale in STOCK:
            shop = sale[0]
            with self.video('reserve-'+str(shop)):
                self.group = self.current_case = 'reserve-'+str(shop)
                before, original, paid = self.order(sale, True)
            self.full_restart()
            self.load_observer()
            self.home()
            with self.segment('recover-'+str(shop)):
                _, restored = self.mark('recovered-'+str(shop))
                self.call(equip.PROBE, 'ConfigureOwner', 'runtime.village.purchase')
                assert json.loads(self.call(equip.PROBE, 'Snapshot'))['purchases'] == []
                if not paid:
                    assert assets(before) == assets(restored)
                    _, new, _ = self.order(sale, False)
                    assert original.isdisjoint(new)
                else:
                    self.note('no-retry-already-paid', dict(shop=shop))
                _, sold = self.mark('sold-'+str(shop))
                self.check_paid(sale, before, sold)
                self.open_store(shop)
                old = self.money()
                assert old['blacksmith']['income'][str(shop)] == 113
                self.double(equip.FORGE, 'CollectClick')
                self.wait(lambda: self.money()['blacksmith']['income'].get(str(shop), 0) == 0, 'income cleared', 15)
                self.press(equip.FORGE, 'CloseClick')
                self.home()
                _, collected = self.mark('collected-'+str(shop))
                assert balance(collected, 70001)-balance(old, 70001) == 113
                assert wallet(collected, HERO) == wallet(old, HERO)
                assert collected['blacksmith']['income'].get(str(shop), 0) == 0
        self.restart_check('both-collected')
        assert assets(self.money()) == assets(collected)

    def representative(self):
        self.save('shop-route', dict(sha256=digest(Path(__file__)), historicalOnly=True))
        self.enter(self.arguments.source)
        self.home()
        task = SOURCES[self.arguments.case.removeprefix('shops-')][2]
        if task:
            self.conversation(task)
        else:
            self.stores()


if __name__ == '__main__':
    parser = argparse.ArgumentParser()
    parser.add_argument('case', choices=list(SOURCES), nargs='?')
    parser.add_argument('--observer', default='productANew')
    parser.add_argument('--execute', action='store_true')
    args = parser.parse_args()
    if not __debug__ or (args.execute and not args.case):
        parser.error('Assertions required. Execute exactly one historical branch.')
    verify('T3')
    label = args.observer
    for case in ([args.case] if args.case else SOURCES):
        path, expected = check(case)
        if args.execute:
            execute(Shops, 'shops-'+case, label, path, expected)
