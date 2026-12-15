"""Protected sign case. Register (Service, 'sign') in the sealed driver, never run standalone."""
import json
import time

from review import r


def patients(state):
    """Prefer newly assigned patients and retain only actual, affordable, unlocked buyers."""
    home = state['save']
    shop = home['blacksmith']
    if not any(item['id'] == 20 and item['recipeId'] == 110121 and not item['locked']
               for item in shop['shelf']):
        return []
    rows = []
    for key, visit in home['hospital']['visits'].items():
        hero = int(key)
        if visit['phase'] not in (2, 3) or r.wallet(home, hero) < 185:
            continue
        if shop['rings'].get(key, {}).get('locked'):
            continue
        if visit['phase'] == 3 and visit['endTicks'] - state['stamp'] < 20_000_000:
            continue
        rows.append((visit['phase'], -visit['endTicks'], hero, visit['visitId']))
    return sorted(rows)


class Service(r.Cases):
    def exercise(self):
        with self.segment('real-hospital-stock'):
            self.walk_to(60018)
            self.positions(1.8)
            _, initial = self.mark('before-auto')
            h = initial['hospital']
            if (h['automatic'] or initial['buildings'].get('60018') != 1
                    or not r.balance(initial, 77001)
                    or not any(x['phase'] == 1 and x['waitReason'] == 3 for x in h['visits'].values())):
                self.note('no-shortage-window', dict(attempted=False))
                return
            self.pointer('EnterClick', owner='UIHomeBuildingEntries')
            self.pointer('AutoClick', owner='UIHospital')
            self.panel('UIHospital', .65)
            self.home()
            self.positions(3.1)
            _, stocked = self.mark('after-auto')
            self.check_stock(initial, stocked)
        with self.segment('patient-counter'):
            self.open_store(60003)
            self.press(r.equip.FORGE, 'HeroClick')
            selected = self.select_patient()
            if selected:
                self.reserve(*selected)
            else:
                self.note('no-active-buyer', dict(attempted=False))
                self.press(r.equip.FORGE, 'CloseClick')
            self.home()
            self.positions(1.5)
            _, end = self.mark('service-return')
            self.check_stock(initial, end)
            self.note('service-totals', dict(
                treatments=end['hospital']['treatments'] - h['treatments'],
                depletedBefore=sum(x['waitReason'] == 3 for x in h['visits'].values()),
                depletedAfter=sum(x['waitReason'] == 3 for x in end['hospital']['visits'].values())))

    def check_stock(self, before, now):
        hospital = now['hospital']
        assert hospital['automatic']
        batches = hospital['crafts'].get('77101', 0) - before['hospital']['crafts'].get('77101', 0)
        assert batches >= 0 and r.balance(before, 77001) - r.balance(now, 77001) == batches
        self.note('hospital-batches', dict(batches=batches, medicine=r.balance(now, 77101)))

    def select_patient(self):
        """Probe actual visible controls only, without refreshing or changing the pool."""
        deadline = time.monotonic() + 10
        while time.monotonic() < deadline:
            state = self.progress(True)
            for _, _, hero, visit in patients(state):
                if self.parsed('ShopPointer', 'UIBlacksmithHero', 'DealClick', hero, False):
                    self.press('UIBlacksmithHero', 'DealClick', hero, timeout=3)
                    return hero, visit
            time.sleep(.22)
        return None

    def reserve(self, hero, visit):
        probe = r.equip.PROBE
        self.call(probe, 'ConfigureOwner', 'runtime.village.purchase')
        assert not json.loads(self.call(probe, 'Snapshot'))['purchases']
        trace = self.output / 'patient-counter.jsonl'
        self.call(probe, 'Start', str(trace))
        sent = False
        try:
            end = time.monotonic() + 4
            while time.monotonic() < end:
                state = self.progress(True)
                row = state['save']['hospital']['visits'].get(str(hero))
                if not row or row['visitId'] != visit or row['phase'] not in (2, 3):
                    break
                if row['phase'] == 2:
                    time.sleep(.18)
                    continue
                if row['endTicks'] - state['stamp'] < 12_000_000:
                    break
                if not self.parsed('ShopPointer', 'UIDealItem', 'DealButton', 20, False):
                    time.sleep(.15)
                    continue
                # One normal dispatch. The timestamp from the next read bounds the actual service window.
                self.press('UIDealItem', 'DealButton', 20, timeout=2)
                sent = True
                after = self.progress(True)
                self.note('patient-dispatch', dict(hero=hero, visit=visit, start=state['stamp'],
                    observed=after['stamp'], deadline=row['endTicks'],
                    sameWindow=after['stamp'] < row['endTicks']))
                time.sleep(2.1)
                break
            if not sent:
                self.note('missed-healing-window', dict(hero=hero, visit=visit, attempted=False))
                self.press(r.equip.FORGE, 'DealClose')
            self.press(r.equip.FORGE, 'CloseClick')
            if sent:
                limit = time.monotonic() + 24
                while time.monotonic() < limit:
                    if not json.loads(self.call(probe, 'Snapshot'))['purchases']:
                        break
                    time.sleep(.35)
        finally:
            self.call(probe, 'Stop')
        if sent:
            self.check_payment(trace, hero, visit)

    def check_payment(self, trace, hero, visit):
        samples = r.lines(trace)
        assert samples[-1]['samplerStopped'] and not any('samplerError' in f for f in samples)
        live = [f for f in samples if f.get('homePresent')]
        orders = [(i, p) for i, f in enumerate(live) for p in f['purchases'] or []]
        assert orders and len({p['purchaseId'] for _, p in orders}) == 1
        assert all(p['heroId'] == hero and p['equipmentId'] == 20 for _, p in orders)
        commits = [i for i, p in orders if p['committed']]
        if not commits or live[-1]['purchases']:
            self.note('unsettled-without-retry', dict(hero=hero, visit=visit, committed=bool(commits)))
            return
        i = commits[0]
        assert i > orders[0][0] and live[i - 1]['actualOwnerFields']['routes'][str(hero)]['arrived']
        left, right = live[i - 1]['economy'], live[i]['economy']
        assert r.wallet(left, hero) - r.wallet(right, hero) == 185
        smith = left['blacksmith']
        for current in (right['blacksmith'], live[-1]['economy']['blacksmith']):
            assert current['rings'][str(hero)]['id'] == 20
            assert not any(x['id'] == 20 for x in current['shelf'])
            assert current['income'].get('60003', 0) == smith['income'].get('60003', 0) + 185
            assert current['sold']['110121'] == smith['sold'].get('110121', 0) + 1
        self.note('patient-counter-paid', dict(hero=hero, visit=visit,
            purchase=orders[0][1]['purchaseId'], frame=live[i]['frame']))
