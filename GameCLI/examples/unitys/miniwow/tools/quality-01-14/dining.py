"""Independent supplemental test on the same frozen core. Real production, service and counter only."""
import json, sys, time
from pathlib import Path
import last_cases
from last_cases import r, f, b, service_case
def diners(state):
    """Prefer newly assigned diners and retain only actual, affordable, unlocked buyers."""
    home = state['save']
    shop = home['blacksmith']
    if not any(item['id'] == 20 and item['recipeId'] == 110121 and not item['locked']
               for item in shop['shelf']):
        return []
    rows = []
    for key, visit in home['inn']['visits'].items():
        hero = int(key)
        if visit['phase'] not in (2, 3) or r.wallet(home, hero) < 185:
            continue
        if shop['rings'].get(key, {}).get('locked'):
            continue
        if visit['phase'] == 3 and visit['endTicks'] - state['stamp'] < 20_000_000:
            continue
        rows.append((visit['phase'], -visit['endTicks'], hero, visit['visitId']))
    return sorted(rows)



class Diner(service_case.Service):
    def exercise(self):
        with self.segment('direct-from-production'):
            self.walk_to(60018)
            _,start=self.mark('shortage')
            assert not start['hospital']['automatic'] and r.balance(start,77001)>0
            self.pointer('EnterClick',owner='UIHomeBuildingEntries')
            self.pointer('AutoClick',owner='UIHospital')
            self.pointer('CloseClick',owner='UIHospital')
            self.home()
            self.walk_to(60017)
            def ready():
                seats=self.progress(True)['save']['inn']['visits']
                return len([v for v in seats.values() if v['phase']==1 and v['waitReason']==3])>=6
            self.wait(ready,'six customers waiting for food after treatment',50)
            self.positions(1)
            _,hungry=self.mark('no-food')
            assert not hungry['inn']['automatic'] and r.balance(hungry,77011)>0
            self.pointer('HotelClick',owner='UIHomeBuildingEntries')
            self.pointer('AutoClick',owner='UIInn')
            self.pointer('CloseClick',owner='UIInn')
            self.home()
            self.walk_to(60003)
            self.press('UIHomeBuildingEntries','AccessoriesClick')
            self.press(r.equip.FORGE,'HeroClick')
            pair=self.select_diner()
            if pair:
                self.reserve(*pair)
            else:
                self.note('missed-window',dict(attempted=False))
                self.press(r.equip.FORGE,'CloseClick')
            self.home()
            self.positions(2)
            _,after=self.mark('after-service')
            self.check_stock(start,after)
            assert after['inn']['automatic'] and r.balance(after,77011)<r.balance(hungry,77011)
    def select_diner(self):
        deadline=time.monotonic()+12
        while time.monotonic()<deadline:
            snapshot=self.progress(True)
            for _,_,hero,visit in diners(snapshot):
                # press() uses the same scroll-wheel reveal as ordinary equipment selection.
                if hero==143 or self.parsed('ShopPointer','UIBlacksmithHero','DealClick',hero,False):
                    self.press('UIBlacksmithHero','DealClick',hero,timeout=3)
                    return hero,visit
            time.sleep(.12)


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
                row = state['save']['inn']['visits'].get(str(hero))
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
                self.note('missed-dining-window', dict(hero=hero, visit=visit, attempted=False))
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


cases={'inn':(Diner,'sign')}
if __name__=='__main__':
    label,action,*args=sys.argv[1:]
    assert __debug__ and label.isalnum()
    manifest=r.ROOT/(label+'.json')
    record=r.reviewed(label)
    record['batch']={p.name:r.digest(p) for p in map(Path,[__file__,last_cases.__file__,b.__file__,b.review.__file__,f.__file__,service_case.__file__])}
    if action=='seal':
        with manifest.open('x') as log:json.dump(record,log,indent=2)
        print(record['core'],r.digest(manifest))
    else:
        assert action in cases and args==[r.digest(manifest),'--execute'] and record==r.read(manifest)
        case,src=cases[action]
        mode='quality-'+label+'-'+action
        assert not (r.ROOT/mode).exists()
        r.execute(case,mode,label+'New',*r.original(src))
        run,=(r.ROOT/mode).iterdir()
        r.checked_restore(run)
        assert r.read(run/'actual-input.json')['sha256']==r.original(src)[1]



