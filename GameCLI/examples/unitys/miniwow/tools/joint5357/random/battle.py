"""Drive actual paid random encounters and compare their receipts to chapter progress."""
import argparse
from pathlib import Path
import sys
import time

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / 'orders'))
from play import Player, work
from proof import balance, chapter, read, table, source

MAP = 'UIBattleEntry'
OUTCOME = 'UIBattleRandomOutcome'
task_id = chapter['TaskId'][0]
task = table('Task')[str(task_id)]
original, = [row for row in source('tbtask') if row['TaskID'] == task_id]
area = task['Param1']
assert original['FinishConditionType'] == dict(value=task['SourceConditionType'], name='AssembleAreaQualityRandomBoss')
assert original['FinishConditionValues']['Param1'] == area == 20
assert original['FinishConditionValues']['Param2'] == task['Param2'] == 0
assert original['FinishValue'] == task['FinishValue'] == 3
assert original['JumpType'] == task['GuideID']


def events(v):
    return v['explore']['randomEvents']


def state(pair):
    t, v = pair
    assert t['chapterId'] == chapter['ID']
    row, = [r for r in t['tasks'] if r['id'] == task_id]
    count = sum(x['victories'] for x in events(v).values() if x['areaId'] == area)
    assert row['progress'] == min(count, task['FinishValue']), (row, count)
    assert row['status'] == int(count >= task['FinishValue']) + v['receipts'].count(task_id)
    return dict(area=v['explore']['currentAreaId'], task=row, wins=count, horn=balance(v, 83008),
                instances={k: [x['defId'], x['status']] for k, x in events(v).items()
                           if x['areaId'] == v['explore']['currentAreaId'] and x['status'] < 3})


def verify(before, paid, after, event):
    old, mid, new = before[1], paid[1], after[1]
    instance = events(mid)[event]
    definition = table('ExploreRandomEvent')[str(instance['defId'])]
    assert instance['areaId'] == definition['AreaID'] == old['explore']['currentAreaId']
    assert instance['status'] == 1 and instance['attemptId'] in instance['assemblies']
    attempt = instance['attemptId']
    if events(old)[event]['status'] == 0:
        cost = definition['CostItemID']
        assert balance(old, cost) - balance(mid, cost) == definition['CostAmount']
        assert attempt not in events(old)[event]['assemblies']
    assert state(before)['task'] == state(paid)['task']
    assert attempt not in mid['fightReceipts'] and new['fightReceipts'].count(attempt) == 1
    assert set(new['fightReceipts']) == set(mid['fightReceipts']) | {attempt}
    report = new['lastFight']
    assert report['attemptId'] == attempt and report['eventId'] == event
    assert report['defId'] == definition['ID'] and report['stageId'] == definition['BattleID']
    assert len(report['formation']) == 3
    assert events(new)[event]['status'] == (2 if report['won'] else 0)
    assert events(new)[event]['victories'] == instance['victories'] + int(report['won'])
    assert state(after)['wins'] - state(paid)['wins'] == int(report['won'] and instance['areaId'] == area)
    return dict(event=event, attempt=attempt, region=instance['areaId'], stage=report['stageId'],
                quality=definition['Quality'], won=report['won'], before=state(before), after=state(after))


class Encounter(Player):
    def call(self, owner, member, *args):
        if owner == 'OrderPointer':
            owner = 'FinalBattlePointer'
        return super().call(owner, member, *args)

    def open_map(self, wrong):
        if not self.visible(MAP):
            if wrong:
                self.click('UIHomeEntry', 'OpenClick', 401)
            else:
                if not self.visible('UIChapterTaskRow'):
                    self.click('UIHome', 'TaskChapterPlate')
                self.click('UIChapterTaskRow', 'JumpClick', task_id)
        self.wait(lambda: self.visible(MAP, 'MapMotion_SearchBtn'), 'map ready', 45)
        time.sleep(.8)
        before = self.ledger('map')
        self.note('map-summary', state(before))
        assert (state(before)['area'] != area) == wrong
        assert state(before)['area'] in before[1]['explore']['viewedAreas']
        return before

    def choose(self, pair, explicit, status):
        village = pair[1]
        candidates = [e for e in events(village).values()
                      if e['areaId'] == village['explore']['currentAreaId'] and e['status'] in status
                      and (not explicit or explicit == e['eventId'])]
        if not candidates:
            raise RuntimeError(('No eligible encounter', status, state(pair)))
        return min(candidates, key=lambda x: (status.index(x['status']), x['defId'], abs(x['x']-360)))['eventId']

    def cell(self, event):
        self.click(MAP, 'RandomEventClick', cell=event)

    def claim(self, event):
        if not self.visible(MAP):
            self.click('UIHomeEntry', 'OpenClick', 401, timeout=45)
        self.cell(event)
        result = self.ledger('event-reward')
        assert events(result[1])[event]['status'] == 3
        self.note('event-claim', state(result))
        self.click(MAP, 'CloseClick')

    def act(self, options):
        self.call('System.Reflection.Assembly', 'LoadFrom', str(work / 'FinalBattlePointer.dll'))
        before = self.open_map(options.wrong)
        if options.action == 'map':
            return
        if options.action == 'search':
            assert not any(x['status'] == 1 for x in events(before[1]).values())
            self.click(MAP, 'MapMotion_SearchBtn')
            self.click(MAP, 'SearchBtn')
            after = self.ledger('searched')
            assert state(before)['task'] == state(after)['task']
            prior = before[1]['explore']['search']['purchases']
            fresh = after[1]['explore']['search']['purchases']
            key, = fresh.keys() - prior.keys()
            receipt = fresh[key]
            assert receipt['areaId'] == state(before)['area']
            item = receipt['ticketId']
            assert balance(before[1], item) - balance(after[1], item) == receipt['amount']
            self.note('search', receipt)
            self.click(MAP, 'CloseBtn')
            return
        if options.action == 'claim':
            self.claim(self.choose(before, options.event, [2]))
            return
        event = self.choose(before, options.event, [0] if options.action == 'cancel' else [1, 0])
        self.cell(event)
        if events(before[1])[event]['status'] == 0:
            if options.action == 'cancel':
                self.click(MAP, 'RandomEntranceClose')
                after = self.ledger('cancelled')
                assert state(after)['task'] == state(before)['task']
                assert events(after[1])[event] == events(before[1])[event]
                return
            self.click(MAP, 'RandomGatherClick')
        self.wait(lambda: self.visible('UIFight', 'DepartClick') or
                  any(x['name'] == 'DepartClick' and x['enabled'] for x in self.inspect()['controls']),
                  'actual assembled team', 115)
        paid = self.ledger('paid')
        instance = events(paid[1])[event]
        self.note('gathered', state(paid))
        assert instance['status'] == 1 and state(paid)['task'] == state(before)['task']
        self.click('', 'DepartClick', timeout=110, attemptId=instance['attemptId'], eventId=event)
        self.click('', 'ContinueClick', timeout=100)
        deadline = time.monotonic() + 550
        while not self.visible(OUTCOME, 'CloseClick'):
            if time.monotonic() > deadline:
                raise TimeoutError('Random battle outcome')
            time.sleep(1.6)
        after = self.ledger('settled')
        receipt = verify(before, paid, after, event)
        self.note('battle-receipt', receipt)
        self.snap('outcome')
        self.click(OUTCOME, 'CloseClick', u=.5, v=.09)
        time.sleep(2)
        if receipt['won'] and not options.leave_reward:
            self.claim(event)
        assert state(self.ledger('returned'))['task'] == state(after)['task']

    def run_case(self, options):
        with self.record() as self.recorder:
            try:
                self.act(options)
            finally:
                self.snap('end')
                self.ledger('end')


if __name__ == '__main__':
    parser = argparse.ArgumentParser()
    parser.add_argument('mode')
    parser.add_argument('action', choices=['show', 'map', 'cancel', 'search', 'battle', 'claim'])
    parser.add_argument('--event')
    parser.add_argument('--wrong', action='store_true', help='use a different currently selected region for negative checks')
    parser.add_argument('--leave-reward', action='store_true')
    options = parser.parse_args()
    if options.action == 'show':
        print(state(read(options.mode)))
    else:
        Encounter(options.mode).run_case(options)
