"""Isolated, unmodified C3 inputs for the first two fixed victories. No chapter claim."""
import argparse
from collections import Counter
import csv
import json
from pathlib import Path
import time

from starter import BASE, ROOT, Session, digest, execute, observer, publish, read, roundtrip, verify
from late import config, current

CASES = {
    60111: ('20261215-033419/interrupted-natural-preferences.json',
            'fd7f233efeb9c6ee1d745e917d6274d63d8d7a0aaa20ad255394f14808d9e2b0', 1, 17, 101001),
    60329: ('20261215-035405/60327-claimed-natural-preferences.json',
            '4585f8e36851d7b619887d7c76ea7e619e09344a16efbdeac345aa8b9ae2185f', 3, 26, 101002),
}


def claims(tasks):
    return Counter(t['id'] for t in tasks['tasks'] if t['status'] == 2)


def original(i, tasks, home):
    _, _, chapter, count, stage = CASES[i]
    assert tasks['chapterId'] == chapter and home['heroId'] == 125
    assert current(tasks, i)['status'] == current(tasks, i)['progress'] == 0
    assert len(claims(tasks)) == count and claims(tasks) == Counter(home['receipts'] + [60001,60002,60003,60004])
    assert len(home['receipts']) == count - 4 and not home['explore']['randomEvents']
    assert home['passedStages'] == ([] if i == 60111 else [101001])
    assert len(home['fightReceipts']) == len(home['passedStages'])
    definition = config('Task')[str(i)]
    assert definition['TaskConditionType'] == 58 and definition['Param1'] == stage


def check_source(i):
    path, sha, _, _, stage = CASES[i]
    source = BASE/'MW078/natural'/path
    index = ROOT/'tools/mainline-chapters-11-14/results/checkpoints.csv'
    with index.open(encoding='utf-8-sig', newline='') as stream:
        previous = None
        for row in csv.DictReader(stream):
            if previous:
                assert previous == row['原档']
            previous = row['快照']
            assert digest(BASE/previous) == row['SHA256']
            if BASE/previous == source:
                assert row['SHA256'] == sha
                break
        else:
            raise ValueError('Missing C3 input chain')
    original(i, *roundtrip(read(source)))
    return source, sha, stage


def verify_result(i, before, attempt, after):
    report = after['lastFight']
    stage = CASES[i][-1]
    assert attempt and attempt not in before['fightReceipts']
    assert report['won'] and report['attemptId'] == attempt and report['stageId'] == stage
    assert not report['eventId'] and report['mode'] == 0
    assert Counter(after['fightReceipts']) == Counter(before['fightReceipts'] + [attempt])
    assert Counter(after['passedStages']) == Counter(before['passedStages'] + [stage])
    assert Counter(after['receipts']) == Counter(before['receipts'])
    for reward in report['grantedRewards']:
        key = str(reward['itemId'])
        assert after['items'][key] - before['items'].get(key, 0) == sum(
            r['amount'] for r in report['grantedRewards'] if str(r['itemId']) == key)


class Header(Session):
    def mark(self, name):
        raw = json.loads(self.call('MiniwowChapterProbe', 'CapturePreferences'))
        tasks, home = roundtrip(raw)
        self.serial += 1
        path = self.checkpoints/f'{self.serial:05}.json'
        publish(path, raw)
        assert read(path) == raw
        previous = self.previous[1]
        balances = {k: home['items'].get(k, 0)-previous['items'].get(k, 0)
                    for k in set(home['items']) | set(previous['items'])}
        record = dict(path=str(path), label=name, parent=self.parent, sha256=digest(path),
                      chapter=tasks['chapterId'], claimed=list(claims(tasks).elements()),
                      receipts=home['receipts'], source=str(self.arguments.source),
                      observer=digest(self.arguments.observer), historical=True,
                      newReceipts=list((Counter(home['receipts'])-Counter(previous['receipts'])).elements()),
                      fights=home['fightReceipts'], balances={k:v for k,v in balances.items() if v})
        self.journal('transactions', **record)
        self.note('checkpoint', record)
        self.parent, self.previous = record['sha256'], (tasks, home)
        first, initial = roundtrip(read(self.arguments.source))
        assert tasks['chapterId'] == first['chapterId'] and claims(tasks) == claims(first)
        assert Counter(home['receipts']) == Counter(initial['receipts'])
        return tasks, home

    def deploy(self):
        self.pointer('OpenClick', owner='UIHomeEntry', identity=402)
        self.pointer('DeployClick')
        self.pointer('FastClick')
        self.pointer('CloseClick', owner='UIBattleDeployment', click=False)
        data = self.note('actual-deployment', self.parsed('Deployment'))
        heroes = [slot['ownedHeroId'] for slot in data['savedDeployment']['slots']]
        assert len(heroes) == len(set(heroes)) == 6
        self.pointer('CloseClick', owner='UIBattleDeployment')

    def representative(self):
        i, = [n for n, case in CASES.items() if self.arguments.source == BASE/'MW078/natural'/case[0]]
        stage = CASES[i][-1]
        self.group = f'header-{i}'
        self.note('driver', dict(sha256=digest(Path(__file__)), historical=True, task=i))
        self.enter(self.arguments.source)
        original(i, *self.previous)
        with self.video(f'header/{i}'):
            if i == 60329:
                self.deploy()
            self.pointer('TaskClick', click=False)
            state = self.note('active-task', self.progress())
            assert state['tracked'] == i and state['status'] == 'Active'
            self.pointer('TaskClick')
            self.note('guide', self.wait(lambda: s if (s := self.progress())['fingers'] else None,
                                         'active guided map control', 20))
            self.button('MapClick')
            self.pointer('Level/ExploreMapPage/BossLayer/101001/Button')
            index = config('ExploreArea')['1']['BossIDs'].index(stage)
            self.pointer('Level/BossListPage/List/'+str(index))

            def selected():
                page = json.loads(self.call('Chapter076Observer','Page'))
                if not page['masks'] and any(s['stageId'] == stage and s['Selected'] for s in page['stage']):
                    return page

            self.note('guided-stage', self.wait(selected, 'selected stage', 25))
            original(i, *self.mark('before-gather'))
            self.pointer('GatherClick')
            camp = self.note('camp', self.wait(lambda: s if (s := self.route())['stageId'] == stage
                             and (s['departure'] or {}).get('hitOwnsCenter') else None, 'fixed gathering', 115))
            attempt = camp['attemptId']
            assert attempt and not camp['eventId']
            departure = self.note('depart', self.parsed('ClickDeparture'))
            assert departure['accepted'] and departure['attemptId'] == attempt
            before = self.previous[1]
            self.wait(lambda: self.route()['ready'], 'battle playback', 100)
            self.pointer('ContinueClick')
            result = self.note('settlement-appeared', self.wait(
                lambda: s if (s := self.route())['finished'] else None, 'fixed settlement', 150))
            assert result['attemptId'] == attempt
            # Preserve the original 2.5-second transition and at least one second of unobscured title.
            time.sleep(3.5)
            self.media.check()
            pending = self.note('settlement-held', self.observe())
            assert pending['tracked'] == i and pending['status'] == 'Completed'
            verify_result(i, before, attempt, pending['save'])
            self.mark('settlement-held')
            self.pointer('finalReturnButton')
            self.wait(lambda: not self.route()['active'] and self.progress()['input'], 'town return', 70)
            tasks, final = self.mark('historical-terminal')
            assert current(tasks,i)['status'] == 1
            verify_result(i, before, attempt, final)


if __name__ == '__main__':
    parser = argparse.ArgumentParser()
    parser.add_argument('task', type=int, choices=CASES)
    parser.add_argument('--observer', required=True)
    parser.add_argument('--execute', action='store_true')
    args = parser.parse_args()
    if not __debug__:
        raise RuntimeError('Assertions required')
    source, sha, stage = check_source(args.task)
    baseline = observer(verify('T3'))
    candidate = observer(args.observer)
    assert Counter(candidate['sources'].values()) == Counter(baseline['sources'].values())
    assert digest(Path(candidate['dll'])) == candidate['sha256']
    print('Verified historical input', args.task, stage, sha, flush=True)
    if args.execute:
        execute(Header, f'header-{args.task}', args.observer, source, sha)
