"""Declared domain boundaries on the protected candidate. No replacement for native playback."""
from collections import Counter
import json
import traceback

from search_cases import config, VILLAGE


def items(rows):
    result = Counter()
    for row in rows:
        assert row['amount'] > 0
        result[row['itemId']] += row['amount']
    return result


def validate(case):
    wins, old = case['wins'], case['old']
    assert case['won'] == (wins >= 2)
    assert (case.get('materialDrops') is None) == old
    entries = {e['heroId']: e for e in case['entries']}
    assert len(entries) == len(case['entries'])
    roster = [hero for lane in case['roster'] for hero in lane['heroes']]
    assigned = {hero: Counter() for hero in roster}
    if wins >= 2 and not old:
        for i, material in enumerate([76002, 76003, 76004]):
            assigned[roster[i % len(roster)]][material] += 1
    assert len(case['teamResults']) == 3
    expected = set()
    for lane in case['roster']:
        heroes = lane['heroes']
        won = lane['number'] <= wins
        if won and not old:
            # First kill is repeated, second elite survives, sixth monster is normal.
            for i, material in enumerate([76001, 76002, 76003, 76001]):
                assigned[heroes[i % len(heroes)]][material] += 1
        gross = 55 if won and not case['zero'] else 0
        tax = 0
        for i, hero in enumerate(heroes):
            if not won and not assigned[hero]:
                continue
            expected.add(hero)
            receipt = entries[hero]
            share = gross // len(heroes) + int(i < gross % len(heroes))
            fee = share * 20 // 100
            tax += fee
            assert (receipt['lane'], receipt['slot']) == (lane['id'], i+1)
            assert (receipt['gross'], receipt['net'], receipt['tax']) == (share, share-fee, fee)
            assert items(receipt['materials']) == assigned[hero]
            assert receipt['submitted'] == (fee == 0 and not assigned[hero])
        team = next(row for row in case['teamResults'] if row['laneNumber'] == lane['number'])
        assert (team['grossGold'], team['netGold'], team['taxGold']) == (gross, gross-tax, tax)
        assert items(team['dropItems']) == sum((assigned[h] for h in heroes), Counter())
    assert set(entries) == expected


def run(r, path):
    prefs = json.loads(path.read_bytes())
    state = json.loads(prefs[VILLAGE])
    name = 'mw072-paid-boundary'
    area = config('ExploreArea')['1']
    state['explore']['randomEvents'][name] = dict(eventId=name, areaId=1, defId=2,
        status=0, x=area['RandomX'][0], y=area['RandomY'][0], assemblies=[], victories=0)
    state['items']['83008'] = 2
    prefs[VILLAGE] = json.dumps(state, ensure_ascii=False)
    r.save('boundary-input', prefs)
    r.save('boundary-scope', dict(natural=False, event=name, horns=2,
        paid='Real selection, resolver, deployment swap, assembly, restart and cancellation, no playback.',
        fixtures='Detached seven-hero ledger only. Duplicate elite kill, surviving elite, normal kill, '
                 'declared four-item pool and three bonus draws. No live settlement or task mutation.'))
    failures = []

    def call(method):
        result = json.loads(r.call('BattleBoundaries', method))
        r.save('boundary-' + method, result)
        return result

    def fail(label):
        failures.append(dict(case=label, error=traceback.format_exc()))
        r.save('boundary-failures', failures)

    try:
        r.enter(r.output / 'boundary-input.json')
        try:
            results = call('TerminalCases')
            assert len(results) == 6
            for i, case in enumerate(results):
                try:
                    validate(case)
                except Exception:
                    fail('terminal-' + str(i))
        except Exception:
            fail('terminal fixture')
        try:
            pre = call('Qualification')
            assert pre['reason'] == 'Locked' and pre['before'] == pre['after']
            assert not any(row['BattleID'] == pre['stage'] and row['ConsumerAvailable']
                           for row in config('ExploreRandomEvent').values())
        except Exception:
            fail('unsupported')
        try:
            r.wait_read(lambda: json.loads(r.call('BattleBoundaries', 'Qualification'))['qualification']
                        == 'Unchanged', 'eligible frozen deployment', 35)
            payment = call('Pay')
            assert 'failure' not in payment, payment
            try:
                assert payment['updated'] and payment['assemblies'] == 1
                assert payment['before'] - payment['cost'] == payment['paid'] == payment['after']
                original, moved = payment['initial'], payment['proposed']
                assert moved == payment['persisted']
                assert original['attemptId'] == moved['attemptId']
                assert original['materialDrops'] == moved['materialDrops']
                assert original['lanes'][0]['heroes'][0] != moved['lanes'][0]['heroes'][0]
                assert [lane['waves'] for lane in original['lanes']] == [lane['waves'] for lane in moved['lanes']]
                source = config('ExploreRandomEvent')['2']
                drops = moved['materialDrops']
                assert len(drops['bonusItems']) == source['BonusDraws']
                assert len(drops['eliteItems']) == 3
                assert all(item in source['MaterialItemIDs'] for group in
                           [drops['bonusItems'], *drops['eliteItems'].values()] for item in group)
            except Exception:
                fail('payment and swap')
            r.state_at('boundary-paid-save')
            r.login()
            r.full_restart()
            r.load_observer()
            r.wait_read(lambda: r.observe()['input'], 'Home after real paid restart', 45)
            resumed = r.state_at('boundary-restarted')
            cancel = call('Cancel')
            r.state_at('boundary-cancelled')
            assert resumed['explore']['randomEvents'][name]['status'] == 1
            assert cancel['persisted'] == payment['persisted']
            assert cancel['original'] == 'Assembled' and cancel['status'] == 'Available'
            assert cancel['cancelled'] and cancel['after'] == cancel['before']
            assert not any(cancel[k] for k in ('duplicate', 'stale', 'repeated', 'receipt', 'incomes', 'victories'))
        except Exception:
            fail('paid restart and cancellation')
    finally:
        r.login()
    assert not failures, failures
