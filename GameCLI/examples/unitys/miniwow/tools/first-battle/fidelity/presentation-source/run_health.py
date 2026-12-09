"""Record actual weak opening HP, retry, native health retirement and immediate owner reentry."""
from pathlib import Path
import hashlib
import importlib.util
import json
import shutil
import subprocess
import sys
import time
import zipfile

suffix = sys.argv[1] if len(sys.argv) > 1 else ''
HERE = Path(__file__).resolve().parent.parent / ('acceptance/dev-native-health19-weak-boundaries' + suffix)
HERE.mkdir(exist_ok=False)
sys.argv = [__file__, 'health19']
spec = importlib.util.spec_from_file_location('protected', HERE.parent / 'independent-final2/run.py')
r = importlib.util.module_from_spec(spec)
spec.loader.exec_module(r)
r.HERE = HERE


def guard():
    subprocess.run([sys.executable, str(r.ROOT / 'tools/first-battle/fidelity/exact/native_prefs_guard.py'),
                    'verify', str(r.CLIENT / 'Library/MW024Guard/native-d4b-final4-20261201.json'),
                    str(r.ROOT / 'tools/first-battle/fidelity/exact/guard/native-d4b-final4-20261201.json'),
                    '--expected-sha', '53322bb25d81684f2500ad55692834724f3941ca84f58793d1dc601923cc0635'], check=True)


def snapshot():
    return json.loads(r.call('MiniwowBattleHitReactionProbe', 'Snapshot'))


def shot(name):
    key = 'health19-' + str(time.monotonic_ns())
    r.independent('Capture', key)
    source = r.CLIENT / 'Library/MW024' / (key + '.png')
    deadline = time.monotonic() + 8
    while not source.exists() and time.monotonic() < deadline:
        time.sleep(.05)
    shutil.copyfile(source, HERE / (name + '-native1080.png'))


def opening():
    deadline = time.monotonic() + 3
    while time.monotonic() < deadline:
        frame = snapshot()
        actors = {actor['modelRoot']: actor for actor in frame['actors']}
        heroes = [component for component in frame['healthComponents']
                  if '/hero_' in actors.get(component['modelRoot'], {}).get('model', '')]
        if len(heroes) == 3:
            assert all(component['maximum'] == 100 for component in heroes), heroes
            assert sorted(component['displayedHealth'] for component in heroes) == [15, 40, 100], heroes
            assert all(abs(component['fill'] - component['displayedHealth'] / 100) < 1e-6
                       for component in heroes), heroes
            return frame
        time.sleep(.05)
    raise RuntimeError('Three actual weak opening native components were not observed before combat')


guard()
capture = None
r.start_play()
r.call('MiniwowHomeProbe', 'SetResolution', 1080, 2400)
checkpoint = json.loads(r.probe('Backup'))
r.save('backup', checkpoint)
try:
    r.probe('Prepare', False)
    capture = r.CLIENT / r.call('MiniwowBattleVisualCapture', 'Begin')
    (HERE / 'source.txt').write_text(str(capture), encoding='utf8')
    r.call('MiniwowBattleHitReactionProbe', 'Begin')
    r.call('MiniwowTaskProbe', 'EnterGame')
    time.sleep(3)
    baseline = r.observe('town-baseline')
    previous = None
    for attempt in range(2):
        r.select()
        r.depart()
        r.save('weak-' + str(attempt) + '-opening', opening())
        time.sleep(2)
        shot('weak-' + str(attempt) + '-native-components')
        r.click('ContinueClick', retry=True)
        result = r.settle(previous)
        report = json.loads(r.probe('Report'))['battle']
        r.save('weak-' + str(attempt) + '-result', result)
        r.save('weak-' + str(attempt) + '-report', report)
        hp = [lane['encounters'][-1]['rounds'][-1]['actions'][-1]['heroHp'] for lane in report['formation']]
        assert result['wins'] == 1 and hp == [0, 0, 44], (result, hp)
        assert result['gold'] == 19000 and not result['passed'] and not result['claimed']
        previous = result['attempt']
        r.click('ContinueClick', retry=True)
        r.town(baseline)
        assert snapshot()['healthComponents'] == []
        print(json.dumps({'weakAttempt': attempt + 1, 'hp': hp, 'gold': result['gold']}), flush=True)

    r.select()
    old = r.depart()
    r.click('ContinueClick', retry=True)
    deadline = time.monotonic() + 50
    while time.monotonic() < deadline:
        before = snapshot()
        # Actual source death fade on an already depleted actor, with a real native tween pending.
        if any(item['displayedHealth'] == 0 and .05 < item['alpha'] < .95
               for item in before['healthComponents']):
            break
        time.sleep(.02)
    else:
        raise RuntimeError('An actual native health death fade was not observed')
    r.save('actual-native-death-fade-before-close', before)
    old_ids = {room['id'] for room in before['rooms']}
    closed = json.loads(r.call('MiniwowBattleRoomFlowProbe', 'RememberAndClose'))
    r.save('synchronous-native-close', closed)
    assert all(not tween['active'] for tween in closed['after']['oldTweens']), closed
    assert all(not item['active'] and not item['attached'] and not item['hasModelRoot']
               for item in closed['after']['health']), closed
    r.town(baseline)
    r.select()
    fresh = r.depart()
    assert fresh['active'] != old['active']
    r.call('MiniwowBattleRoomFlowProbe', 'LateNotifications')
    time.sleep(2)
    frame = snapshot()
    actual = r.observe('fresh-after-old-notifications-twice')
    r.save('fresh-native-components', frame)
    assert not old_ids.intersection(room['id'] for room in frame['rooms'])
    assert actual['active'] == fresh['active'] and actual['current'] and actual['rooms'] == 3
    assert actual['attempt'] == previous and len(actual['receipts']) == 2
    assert actual['gold'] == 19000 and not actual['passed'] and not actual['claimed']
    r.independent('Close')
    r.town(baseline)
    assert snapshot()['healthComponents'] == []
    # The source Boss progress continues on UI time even during its delayed reveal.
    r.select()
    old = r.depart()
    r.click('ContinueClick', retry=True)
    deadline = time.monotonic() + 50
    while time.monotonic() < deadline:
        before = snapshot()
        if any(item['tweenActive'] and .05 < item['tweenElapsed'] < .45
               for item in before.get('bossComponents', [])):
            break
        time.sleep(.02)
    else:
        raise RuntimeError('An actual native Boss progress tween was not observed')
    r.save('actual-native-boss-progress-before-close', before)
    old_ids = {room['id'] for room in before['rooms']}
    closed = json.loads(r.call('MiniwowBattleRoomFlowProbe', 'RememberAndClose'))
    r.save('boss-progress-synchronous-native-close', closed)
    assert all(not tween['active'] for tween in closed['after']['oldTweens']), closed
    r.town(baseline)
    r.select()
    fresh = r.depart()
    assert fresh['active'] != old['active']
    r.call('MiniwowBattleRoomFlowProbe', 'LateNotifications')
    time.sleep(2)
    frame = snapshot()
    actual = r.observe('boss-close-fresh-after-old-notifications-twice')
    r.save('boss-close-fresh-native-components', frame)
    assert not old_ids.intersection(room['id'] for room in frame['rooms'])
    assert actual['active'] == fresh['active'] and actual['current'] and actual['rooms'] == 3
    assert actual['attempt'] == previous and len(actual['receipts']) == 2
    assert actual['gold'] == 19000 and not actual['passed'] and not actual['claimed']
    r.independent('Close')
    r.town(baseline)
    assert snapshot()['healthComponents'] == [] and snapshot().get('bossComponents', []) == []
    console = r.cli('console', '--type', 'error', '--count', '12')
    r.save('console', console)
    assert console['totalCount'] == 0, console
finally:
    try:
        try:
            audit = json.loads(r.call('MiniwowBattleHitReactionProbe', 'End', 'health19-weak'))
            shutil.copyfile(r.CLIENT / audit['path'], HERE / 'raw-actor-frames.json')
        finally:
            if capture:
                r.end_capture()
    finally:
        r.restore(checkpoint)
        guard()

with zipfile.ZipFile(HERE / 'original-frames.zip', 'w', zipfile.ZIP_STORED) as archive:
    for path in sorted(capture.iterdir()):
        archive.write(path, path.name)
shutil.copyfile(capture / 'frames.tsv', HERE / 'timestamps.tsv')
stamps = (capture / 'frames.tsv').read_text(encoding='utf8').splitlines()
summary = {'frames': len(stamps), 'duration': float(stamps[-1].split('\t')[0]),
           'rawZipSha256': hashlib.sha256((HERE / 'original-frames.zip').read_bytes()).hexdigest()}
(HERE / 'summary.json').write_text(json.dumps(summary, indent=2), encoding='utf8')
print(json.dumps(summary), flush=True)
