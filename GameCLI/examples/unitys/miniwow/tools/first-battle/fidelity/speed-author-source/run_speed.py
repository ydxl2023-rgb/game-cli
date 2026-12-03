"""Exercise synchronous real speed clicks across six source phases after native full regeneration."""
from pathlib import Path
import hashlib
import importlib.util
import json
import shutil
import subprocess
import sys
import time
import zipfile

SPEED = 1
assert SPEED in (1, 2)
suffix = '-mixed-speed-author18'
HERE = Path(__file__).resolve().parent.parent / 'acceptance' / 'dev-native-speed-author18'
HERE.mkdir(exist_ok=True)
sys.argv = [__file__, 'mixed-speed-author18']
spec = importlib.util.spec_from_file_location('protected', HERE.parent / 'independent-final2/run.py')
r = importlib.util.module_from_spec(spec)
spec.loader.exec_module(r)
r.HERE = HERE


def shot(name):
    key = 'entrance-' + str(SPEED) + '-' + str(time.monotonic_ns())
    r.independent('Capture', key)
    source = r.CLIENT / 'Library/MW024' / (key + '.png')
    deadline = time.monotonic() + 8
    while not source.exists() and time.monotonic() < deadline:
        time.sleep(.05)
    shutil.copyfile(source, HERE / (name + '-native1080.png'))


capture = None
r.start_play()
r.call('MiniwowHomeProbe', 'SetResolution', 1080, 2400)
checkpoint = json.loads(r.probe('Backup'))
r.save('backup', checkpoint)
try:
    r.call('MiniwowExploreDispatchProbe', 'Prepare')
    capture = r.CLIENT / r.call('MiniwowBattleVisualCapture', 'Begin')
    (HERE / 'source.txt').write_text(str(capture), encoding='utf8')
    r.call('MiniwowBattleHitReactionProbe', 'Begin')
    r.call('MiniwowTaskProbe', 'EnterGame')
    time.sleep(2)
    deadline = time.monotonic() + 65
    while time.monotonic() < deadline:
        actual = json.loads(r.call('MiniwowExploreDispatchProbe', 'Snapshot'))
        if len(actual['actual']) == 3:
            break
        time.sleep(.4)
    else:
        raise RuntimeError('Actual three owned dispatches did not arrive')
    r.save('actual-dispatches', actual)
    baseline = r.observe('town-baseline')
    r.click('TaskClick')
    time.sleep(.3)
    assert r.call('MiniwowTaskGuideProbe', 'ClickGuide', 'Main/MainPage/ExploreBtn').lower() == 'true'
    time.sleep(1.5)
    r.click('StageClick', retry=True)
    time.sleep(.5)
    r.click('SelectClick', retry=True)
    time.sleep(.4)
    r.click('GatherClick', retry=True)
    r.wait_depart()
    time.sleep(1)
    shot('actual-gather')
    r.depart()
    for phase in ('entry', 'action', 'clear', 'jump', 'birth', 'exit'):
        deadline = time.monotonic() + 100
        while time.monotonic() < deadline:
            frame = json.loads(r.call('MiniwowBattleHitReactionProbe', 'Snapshot'))
            matched = False
            for room in frame.get('rooms', []):
                actors = [actor for actor in frame['actors'] if actor['room'] == room['id']]
                hero = next(actor for actor in actors if '/hero_' in actor['model'])
                entry = room['entranceSequence']
                complete = room['roomSequence']
                if phase == 'entry' and entry and 1.1 < entry['elapsed'] < 1.8:
                    matched = True
                if phase == 'action' and any((actor['track'] or '').startswith('attack') for actor in actors):
                    matched = True
                if phase == 'clear' and complete and complete['elapsed'] < .4:
                    matched = True
                if phase == 'jump' and hero['track'] == 'jump':
                    matched = True
                if phase == 'birth' and any('/moster_3_chailangren/' in actor['model'] and
                                            (actor['track'] == 'birth' or actor['mixingFrom'] == 'birth')
                                            for actor in actors):
                    matched = True
                if phase == 'exit' and complete and room['outcomeReady'] and hero['track'] == 'run':
                    matched = True
            if matched:
                break
            time.sleep(.025)
        else:
            raise RuntimeError('Actual speed phase not observed: ' + phase)
        r.save(phase + '-before-control', frame)
        changed = json.loads(r.call('MiniwowBattleSpeedProbe', 'ClickAndRead'))
        r.save(phase + '-same-frame-control', changed)
        before = changed['before']
        after = changed['after']
        assert changed['clicked'] and before['frame'] == after['frame']
        assert after['runtimeSpeed'] == 3 - before['runtimeSpeed']
        for old_room, new_room in zip(before['rooms'], after['rooms']):
            assert old_room['id'] == new_room['id']
            for key in ('entranceSpeed', 'completionSpeed'):
                if new_room[key] is not None:
                    assert new_room[key] == after['runtimeSpeed']
            for category, clock in (('actors', 'trackTime'), ('effects', 'elapsed')):
                assert [item['id'] for item in old_room[category]] == [item['id'] for item in new_room[category]]
                assert all(item['speed'] == after['runtimeSpeed'] for item in new_room[category])
                assert [item[clock] for item in old_room[category]] == [item[clock] for item in new_room[category]]
        print(json.dumps({'phase': phase, 'sameFrame': after['frame'],
                          'speed': after['runtimeSpeed'], 'allOwnersSynchronous': True}), flush=True)
    r.save('actual-speed', r.observe())
    result = r.settle()
    r.save('result', result)
    report = json.loads(r.probe('Report'))['battle']
    r.save('report', report)
    hp = [lane['encounters'][-1]['rounds'][-1]['actions'][-1]['heroHp'] for lane in report['formation']]
    assert result['wins'] == 3 and result['gold'] == 19000 and not result['claimed']
    assert hp == [65, 58, 44], hp
    time.sleep(1.2)
    shot('actual-settlement')
    r.click('ContinueClick', retry=True)
    assert r.town(baseline)['gold'] == 19000
    r.save('returned-unclaimed', r.observe())
    shot('actual-return')
    r.click('TaskClick', retry=True)
    time.sleep(.4)
    assert r.observe()['gold'] == 19400
    r.probe('RepeatClaim')
    assert r.observe()['gold'] == 19400
    r.save('claimed-repeat', r.observe())
    console = r.cli('console', '--type', 'error', '--count', '12')
    r.save('console', console)
    assert console['totalCount'] == 0, console
    print(json.dumps({'speedMode': 'mixed-real-control-1-2', 'wins': 3, 'hp': hp, 'manualGold': 19400, 'consoleErrors': 0}), flush=True)
finally:
    try:
        try:
            audit = json.loads(r.call('MiniwowBattleHitReactionProbe', 'End', 'mixed-speed-author18'))
            shutil.copyfile(r.CLIENT / audit['path'], HERE / 'raw-actor-frames.json')
        finally:
            if capture:
                r.end_capture()
    finally:
        r.restore(checkpoint)
        subprocess.run([sys.executable, str(r.ROOT / 'tools/first-battle/fidelity/exact/native_prefs_guard.py'),
                        'verify', str(r.CLIENT / 'Library/MW024Guard/native-d4b-final4-20261201.json'),
                        str(r.ROOT / 'tools/first-battle/fidelity/exact/guard/native-d4b-final4-20261201.json'),
                        '--expected-sha', '53322bb25d81684f2500ad55692834724f3941ca84f58793d1dc601923cc0635'],
                       check=True)

with zipfile.ZipFile(HERE / 'original-frames.zip', 'w', zipfile.ZIP_STORED) as archive:
    for path in sorted(capture.iterdir()):
        archive.write(path, path.name)
shutil.copyfile(capture / 'frames.tsv', HERE / 'timestamps.tsv')
stamps = (capture / 'frames.tsv').read_text('utf8').splitlines()
summary = {'frames': len(stamps), 'duration': float(stamps[-1].split('\t')[0]),
           'renderSize': [1080, 2400], 'captureSize': [720, 1600],
           'rawZipSha256': hashlib.sha256((HERE / 'original-frames.zip').read_bytes()).hexdigest()}
(HERE / 'summary.json').write_text(json.dumps(summary, indent=2), encoding='utf8')
print(json.dumps(summary), flush=True)
