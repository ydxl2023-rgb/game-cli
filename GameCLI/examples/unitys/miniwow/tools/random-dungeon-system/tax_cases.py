"""Declared tax fixtures only. The outer protected Review owns Login and exact archive restoration."""
import hashlib
import json
import time
from collections import Counter


KEY = 'home.homeentity.village'
OBSERVER = 'TaxDeliveryObserver'
BLOCKED = {125, 129, 143, 138}
DAY = 864000000000


def fixture(path):
    raw = path.read_bytes()
    assert hashlib.sha256(raw).hexdigest() == '57e7d1eac0f0fbf719fef14bb8518408ec8366a4256cfdcf8158d6858304fb82'
    prefs = json.loads(raw)
    save = json.loads(prefs[KEY])
    now = 621355968000000000 + time.time_ns() // 100
    deadline = now + 600 * 10000000
    assert save['explore']['dispatches']['125']['phase'] == 3
    save['explore']['dispatches']['125'].update(startedTicks=now, endTicks=deadline)
    save['healthPoints'] = {'138': 0, '143': 500}
    for service, hero, product in [('hospital', 143, 77101), ('inn', 129, 77111)]:
        visit = dict(visitId='fixture-' + service, heroId=hero, phase=3, startTicks=now,
                     endTicks=deadline, productId=product, paidGold=1, recoveryPercent=30)
        save[service] = dict(visits={str(hero): visit})
    entries = save['tax']['entries']
    assert all(row['submitted'] for row in entries.values())
    previous = next(row for row in entries.values() if row['tax'] > 0)
    previous['submittedUtcTicks'] = now - DAY
    for hero in [127, 139, 133, 125, 129, 143, 138]:
        for index in range(8 if hero in (127, 139) else 1):
            attempt = f'fixture-{hero}-{index}'
            receipt = attempt + ':' + str(hero)
            # 127 and 139 carry only materials. A different hero deposits tax on the same run.
            gross = 100 if hero == 133 else 0
            tax = gross * 22 // 100
            if gross:
                save['heroGoldById'][str(hero)] += gross - tax
            entries[receipt] = dict(receiptId=receipt, attemptId=attempt, eventId='fixture-tax',
                heroId=hero, lane=20100101, slot=1 + index % 2, gross=gross, tax=tax,
                net=gross-tax, submitted=False, materials=[dict(itemId=76001 + index % 4, amount=1)])
    prefs[KEY] = json.dumps(save, ensure_ascii=False)
    return prefs, save


def check(before, delivered, collected, restarted, samples, report, order):
    rows = delivered['tax']['entries']
    tests = {}
    deposits = [row for key, row in rows.items() if key.startswith('fixture-') and row['submitted']]
    tests['submitted'] = len(deposits) == 17 and all(row['submittedUtcTicks'] > 0 for row in deposits)
    tests['blocked'] = {row['heroId'] for row in rows.values() if not row['submitted']} == BLOCKED
    tests['ownership'] = (delivered['explore']['dispatches']['125']['phase'] == 3
        and delivered['inn']['visits']['129']['phase'] == delivered['hospital']['visits']['143']['phase'] == 3
        and delivered['healthPoints']['138'] == 0 and '138' in delivered['graveyard']['visits'])
    for hero in (127, 139):
        times = [rows[f'fixture-{hero}-{index}:{hero}']['submittedUtcTicks'] for index in range(8)]
        tests[f'queue-{hero}'] = all(0 < a < b for a, b in zip(times, times[1:]))
    tests['timing'] = any(frame['submitted'] for frame in samples) and all(
        frame['submitted'] == (frame['elapsed'] >= .5) and
        (not frame['submitted'] or frame['arrived'] and frame['distance'] <= .2 + 1e-5
         and frame['elapsed'] <= .5 + frame['delta'] + .001) for frame in samples)
    tests['walk'] = any(not frame['arrived'] and frame['distance'] > .2 for frame in samples)
    tests['icons'] = any(frame['icons'] and frame['key'].startswith(('fixture-127-', 'fixture-139-'))
                         for frame in samples)
    tests['reservation'] = bool(order and order['result'] == 0 and order['selected']
        and order['orders'] and any(frame['reservation'] == order['orders'][0]['purchaseId']
            and frame['buyerEquipment'] == 8 for frame in samples)
        and delivered['blacksmith']['equipped']['139']['id'] == 1
        and before['heroGoldById']['139'] - delivered['heroGoldById']['139'] == 113)
    tests['wallet'] = all(before['heroGoldById'][hero] == delivered['heroGoldById'][hero]
                          for hero in ('127', '133'))
    count = Counter(item['itemId'] for row in deposits for item in row['materials'])
    tests['materials'] = count == {76001: 5, 76002: 4, 76003: 4, 76004: 4} and all(
        saved['items'].get(str(item), 0) - before['items'].get(str(item), 0) == amount
        for saved in (delivered, collected, restarted) for item, amount in count.items())
    tests['balance'] = delivered['tax']['balance'] == 22 and collected['tax']['balance'] == 0
    tests['claim'] = (collected['tax']['collections'] == before['tax']['collections'] + 1
        and collected['items']['70001'] - delivered['items']['70001'] == 22
        and sum(collected['tax']['collectionReceipts'].values()) == sum(
            row['tax'] for row in rows.values() if row['submitted']))
    tests['restart'] = collected['tax'] == restarted['tax']
    day = lambda ticks: (ticks + DAY // 3) // DAY
    due = sum(row['tax'] for row in rows.values() if row['submitted']
              and day(row['submittedUtcTicks']) == day(report['now']))
    tests['daily'] = report['total'] == str(due) and any('历史' in text for text in report['rows'])
    return tests


def run(r, path):
    prefs, before = fixture(path)
    r.save('tax-declared-input', prefs)
    r.save('tax-scope', dict(natural=False, synthetic='bags, paid visits, death, dispatch clock, historical date',
           reservation='Original shelf instance 1 selected by 139 via the real Sell API',
           camera='Player placement only at 60020. No hero placement or route substitution.'))
    r.call('MiniwowPrebattleProbe', 'RestoreUser', str(r.output / 'tax-declared-input.json'))
    try:
        r.full_restart()
        r.load_observer()
        try:
            order = json.loads(r.call(OBSERVER, 'Start'))
            r.save('tax-reservation', order)
            with r.video('tax-carriers'):
                r.wait_read(lambda: r.observe()['input'], 'Home input for declared carriers')
                try:
                    r.save('tax-camera', json.loads(r.call('MiniwowFacilityProbe', 'PlaceAtResident', 60020)))

                    def ready():
                        save = r.observe()['save']
                        return save if all(row['submitted'] or row['heroId'] in BLOCKED
                            for row in save['tax']['entries'].values()) else None

                    r.wait_read(ready, 'tax bags delivered by available carriers', 90)
                    if order and order['result'] == 0:
                        r.wait_read(lambda: r.observe()['save']['blacksmith']['equipped']['139']['id'] == 1,
                                    'reserved buyer finishes after last delivery', 45)
                    delivered = r.record('tax-delivered')['save']
                    r.button('TaxClick')
                    r.button('ReportClick')
                    report = r.wait_read(lambda: data if (data := json.loads(r.call(OBSERVER, 'Report')))
                        and data['rows'] and data['total'] else None, 'native daily rows', 20)
                    r.save('tax-daily', report)
                    r.capture('tax-report')
                    r.button('CloseClick')
                    r.button('ReceiveButton')
                    r.wait_read(lambda: r.observe()['save']['tax']['balance'] == 0, 'manual tax receipt', 15)
                    collected = r.record('tax-collected')['save']
                finally:
                    r.call('MiniwowFacilityProbe', 'RestorePlayer')
        finally:
            samples = json.loads(r.call(OBSERVER, 'Stop'))
            r.save('tax-live-samples', samples)
        r.return_login('tax-claimed')
        r.full_restart()
        r.load_observer()
        restarted = r.record('tax-restarted')['save']
        tests = check(before, delivered, collected, restarted, samples, report, order)
        r.save('tax-result', tests)
        assert all(tests.values()), tests
        return tests
    finally:
        if r.call('MiniwowPrebattleProbe', 'IsLoginReady').lower() != 'true':
            r.return_login('tax-case')
