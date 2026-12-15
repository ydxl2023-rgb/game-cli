"""Protected Miniwow forge and reward replay. Only --execute starts the editor session."""
import argparse
from contextlib import contextmanager, nullcontext
import json
import os
import shutil
import subprocess
from pathlib import Path
import sys
import time

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / 'tools/equipment-system/acceptance'))
import equipment_batch as eq


class Replay(eq.EquipmentReview):
    def parsed(self, member, *values):
        result = super().parsed(member, *values)
        if options.video and member == 'Navigation':
            # During capture the unobstructed pointer samples can change between two read-only raycasts.
            deadline = time.monotonic() + 12
            while result['input'] and result['route'] and not result['freePointers'] and time.monotonic() < deadline:
                time.sleep(.2)
                result = super().parsed(member, *values)
        return result

    def video(self, label, resize=False):
        if not options.video or label in ('forge-random-battle', 'delivery'):
            return nullcontext()
        return super().video(label, resize)

    @contextmanager
    def sample(self, name):
        label = options.label + '-' + name
        print(label, flush=True)
        if not options.video:
            self.call('VillagePerf', 'Start', label)
        try:
            yield
        finally:
            if not options.video:
                self.note(label, self.call('VillagePerf', 'Stop'))


def supply(data):
    # Only the copied archive is augmented. Keep all existing transactions and combat records.
    for item, count in [('76001', 36), ('76002', 15), ('70001', 201)]:
        data['items'][item] = data['items'].get(item, 0) + count
    data['heroGold'] += 2 * eq.table('BlacksmithRecipe')['110001']['Price']


def buy(r, item, previous, phase):
    # No per-frame reflection / file I/O from the legacy trade observer during timing.
    before = eq.state(r, 'before-order')
    r.press(eq.FORGE, 'HeroClick')
    r.press('UIBlacksmithHero', 'DealClick', 125)
    r.press('UIDealItem', 'DealButton', item['id'])
    r.press('UIBlacksmithConfirm', 'ConfirmClick', click=False)
    r.call(eq.PROBE, 'ConfigureOwner', 'runtime.village.purchase')

    def retired():
        time.sleep(.65)
        value = json.loads(r.call(eq.PROBE, 'Snapshot'))
        if value['purchases'] or not value['purchaseViews']:
            return None
        if any('125' in view['fields'][key] for view in value['purchaseViews'] for key in ('visuals', 'results')):
            return None
        return value if value['economy']['blacksmith']['equipped'].get('125') == item else None

    with r.sample(phase):
        pointer = r.note('confirm-counter', json.loads(r.call(eq.PROBE, 'ConfirmAndClose')))
        assert pointer['confirm']['accepted'] and pointer['close']['accepted']
        order = next(row for row in pointer['confirm']['after']['purchases'] if row['heroId'] == 125)
        assert not order['committed'] and order['equipmentId'] == item['id']
        assert order['replacedId'] == (previous['id'] if previous else 0)
        r.note('retired', r.wait(retired, 'real counter purchase and visual cleanup', 100))
    after = eq.state(r, 'after-order')
    price = eq.table('BlacksmithRecipe')['110001']['Price']
    assert before['heroGold'] - after['heroGold'] == price
    assert after['blacksmith']['revenue'] - before['blacksmith']['revenue'] == price
    assert item not in after['blacksmith']['shelf']
    if previous:
        assert after['blacksmith']['shelf'].count(previous) == 1


def rewards(r, item):
    with r.sample('battle'):
        event, report, terminal = r.battle('forge-random')
    hero = next(m for lane in report['formation'] for m in lane['members'] if m['ownedHeroId'] == 125)
    assert item['id'] in hero['equipmentIds']
    entries = [k for k, row in terminal['tax']['entries'].items() if row['attemptId'] == report['attemptId']
               and (row['tax'] or row['materials'])]
    assert entries

    def settled():
        time.sleep(.8)
        save = r.observe()['save']
        return save if all(save['tax']['entries'][key]['submitted'] for key in entries) else None

    with r.video('delivery'):
        if options.video:
            r.call('DeliveryFrames', 'Begin')
            try:
                time.sleep(12)
            finally:
                r.note('delivery-passive', json.loads(r.call('DeliveryFrames', 'Finish')))
        with r.sample('delivery'):
            r.note('returned', r.wait(settled, 'actual tax submission', 210))
        if report['won']:
            r.event('event-claim', event)
            r.wait(lambda: r.observe()['save']['explore']['randomEvents'][event]['status'] == 3,
                   'event reward claim')
            r.button('CloseClick')
    return report, entries


def run(r, path, mode, groups):
    r.group = 'forge'
    source = eq.original()
    staged = eq.fixture(r, source, 'three-forges-two-purchases', supply)
    raw = json.loads(eq.READ(staged)['home.homeentity.village'])
    r.enter(staged)
    with r.video('forge-route'):
        with r.sample('explore'):
            time.sleep(8)
            initial = r.wait(lambda: s if (s := eq.state(r))['counts'].get('2', 0) > raw['explore']['counts']['2']
                             else None, 'Area 1 production receipt', 120)
        r.note('explore-receipt', initial)
        assert eq.balance(initial, 76001) - eq.balance(raw, 76001) == initial['counts']['2'] - raw['explore']['counts']['2']
        with r.sample('open'):
            eq.open_forge(r, 60002)
        with r.sample('forge'):
            pieces = [eq.produce(r, 110001) for _ in range(3)]
        assert len({piece['id'] for piece in pieces}) == 3
        buy(r, pieces[0], initial['blacksmith']['equipped'].get('125'), 'equip')
        eq.open_forge(r, 60002)
        buy(r, pieces[1], pieces[0], 'replace')
    if options.battle:
        with r.video('battle-return'):
            report, entries = rewards(r, pieces[1])
    with r.video('collection'):
        ledger = eq.collect(r, 60002)
    closed = eq.state(r, 'before-restart')
    eq.enter_again(r)
    r.note('restarted-accounting', eq.reconcile(closed, eq.state(r, 'resumed')))
    saved = r.note('restarted', r.observe()['save'])
    assert saved['blacksmith'] == ledger and ledger['equipped']['125'] == pieces[1]
    if options.battle:
        assert saved['lastFight']['attemptId'] == report['attemptId']
        assert all(saved['tax']['entries'][key]['submitted'] for key in entries)
        if report['won']:
            assert saved['explore']['randomEvents'][report['eventId']]['status'] == 3
    r.note('console', r.cli('console', '--type', 'error', '--count', '100'))


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('label')
    for flag in ('build', 'execute', 'video', 'battle'):
        parser.add_argument('--' + flag, action='store_true')
    options = parser.parse_args()
    if not options.label.replace('-', '').replace('_', '').isalnum():
        parser.error('Choose a unique alphanumeric label')
    if not __debug__:
        raise RuntimeError('Enable assertions before replay')
    os.environ.setdefault('DOTNET_ROLL_FORWARD', 'Major')
    if options.build:
        if options.video:
            # Stage the passive observer alongside the existing external test sources.
            original = eq.HERE
            stage = eq.runner.CACHE/(options.label+'-presentation')
            stage.mkdir(parents=True)
            for name in ('ForgeFrames.cs','EquipmentRows.cs','EquipmentBoundaries.cs'):
                shutil.copyfile(original/name,stage/name)
            with (stage/'ForgeFrames.cs').open('a',encoding='utf8') as stream:
                stream.write('\n'+Path(__file__).with_name('DeliveryFrames.cs').read_text(encoding='utf8'))
            eq.HERE = stage
            try:
                eq.compile_batch(options.label)
            finally:
                eq.HERE = original
        else:
            eq.compile_batch(options.label)
    eq.runner.check_tool(options.label)
    eq.original()
    if options.execute:
        assert not (ROOT / 'client/Library/MWPerf/isolated').exists(), 'Disable the separate perf-key mode first'
        cli = ROOT / 'client/Library/UnityCLI/UnityCLI.exe'
        status = json.loads(subprocess.check_output(
            [str(cli), '--project', str(ROOT / 'client'), '--format', 'json', 'run', 'status']))
        assert status['ok'] and not any(status['data'][key] for key in
                                        ('isPlaying', 'isPlayingOrWillChangePlaymode', 'isPaused'))
        eq.runner.Review = Replay
        eq.runner.execute = run
        eq.runner.RUNS = ROOT / 'client/Library/MWPerf/runs'
        sys.argv = [sys.argv[0], options.label, 'preflight', '--execute']
        eq.runner.main()
