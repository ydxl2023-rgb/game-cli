"""Actual weak/retry and retired-number callbacks, with protected saves and direct game-area video."""
from pathlib import Path
import hashlib
import importlib.util
import json
import shutil
import subprocess
import sys
import time
sys.path.insert(0, str(Path(__file__).resolve().parents[3] / 'editor-background'))
from window_recording import start_capture, finish_capture, capture_summary, new_capture_case, write_json

HERE = Path(__file__).resolve().parent.parent / 'acceptance/dev-native-numbers-boundaries'
HERE = new_capture_case(HERE)
HERE.mkdir(exist_ok=False)
sys.argv = [__file__, 'numbers-boundaries']
spec = importlib.util.spec_from_file_location('protected', HERE.parent / 'independent-final2/run.py')
r = importlib.util.module_from_spec(spec)
spec.loader.exec_module(r)
r.HERE = HERE


def shot(name):
    native_name = 'numbers-' + str(time.monotonic_ns())
    r.independent('Capture', native_name)
    source = r.CLIENT / 'Library/MW024' / (native_name + '.png')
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
    r.probe('Prepare', False)
    recording = start_capture(r.cli, HERE / 'capture-video')
    capture = recording.folder
    (HERE / 'source.txt').write_text(str(capture), encoding='utf8')
    r.call('MiniwowBattleNumberProbe', 'Begin')
    r.call('MiniwowTaskProbe', 'EnterGame')
    time.sleep(3)
    baseline = r.observe('town-baseline')
    previous = None
    for attempt in range(2):
        r.select()
        r.depart()
        time.sleep(1.5)
        r.call('MiniwowBattleNumberProbe', 'Showcase')
        time.sleep(.4)
        shot('weak-' + str(attempt) + '-components')
        r.save('speed-before-' + str(attempt), json.loads(r.call('MiniwowBattleNumberProbe', 'Snapshot')))
        r.click('ContinueClick', retry=True)
        r.save('speed-after-' + str(attempt), json.loads(r.call('MiniwowBattleNumberProbe', 'Snapshot')))
        result = r.settle(previous)
        report = json.loads(r.probe('Report'))['battle']
        r.save('weak-' + str(attempt) + '-result', result)
        r.save('weak-' + str(attempt) + '-report', report)
        health = [lane['encounters'][-1]['rounds'][-1]['actions'][-1]['heroHp'] for lane in report['formation']]
        assert result['wins'] == 1 and result['gold'] == 19000 and not result['passed'] and not result['claimed']
        assert health == [0, 0, 44], health
        previous = result['attempt']
        time.sleep(.8)
        shot('weak-' + str(attempt) + '-settled')
        r.click('ContinueClick', retry=True)
        r.town(baseline)
        clean = json.loads(r.call('MiniwowBattleNumberProbe', 'Snapshot'))
        r.save('weak-' + str(attempt) + '-returned-numbers', clean)
        assert clean['items'] == [] and clean['presenters'] == []
        print(json.dumps({'weakAttempt': attempt + 1, 'hp': health, 'gold': result['gold']}), flush=True)
    r.select()
    r.depart()
    time.sleep(1.8)
    deadline = time.monotonic() + 10
    while time.monotonic() < deadline:
        state = json.loads(r.call('MiniwowBattleNumberProbe', 'Snapshot'))
        if any(item['active'] for item in state['items']):
            break
        time.sleep(.05)
    else:
        raise RuntimeError('No actual active number at retirement boundary')
    closed = json.loads(r.call('MiniwowBattleNumberProbe', 'RememberAndClose'))
    r.save('active-and-pending-closed', closed)
    r.town(baseline)
    r.select()
    fresh = r.depart()
    time.sleep(2)
    late = json.loads(r.call('MiniwowBattleNumberProbe', 'LateNumbers'))
    r.save('retired-completion-twice', late)
    assert late['oldObjectsAbsent']
    actual = r.observe('new-attempt-after-retired-completion')
    assert actual['active'] == fresh['active'] and actual['attempt'] == previous and actual['rooms'] == 3
    shot('new-attempt-without-old-number-objects')
    r.independent('Close')
    r.town(baseline)
    clean = json.loads(r.call('MiniwowBattleNumberProbe', 'Snapshot'))
    assert clean['items'] == [] and clean['presenters'] == []
    r.save('final-cleanup', clean)
    console = r.cli('console', '--type', 'error', '--count', '12')
    r.save('console', console)
    assert console['totalCount'] == 0, console
    print(json.dumps({'retiredCallbacks': 'passed', 'pendingCleanup': 'passed', 'consoleErrors': 0}), flush=True)
finally:
    try:
        try:
            audit = json.loads(r.call('MiniwowBattleNumberProbe', 'End', 'dev-native-numbers-boundaries'))
            shutil.copyfile(r.CLIENT / audit['path'], HERE / 'raw-number-frames.json')
        finally:
            if capture:
                finish_capture(recording, HERE / 'raw-manifest.json')
    finally:
        r.restore(checkpoint)
        subprocess.run([sys.executable, str(r.ROOT / 'tools/first-battle/fidelity/exact/native_prefs_guard.py'),
                        'verify', str(r.CLIENT / 'Library/MW024Guard/native-d4b-final4-20261201.json'),
                        str(r.ROOT / 'tools/first-battle/fidelity/exact/guard/native-d4b-final4-20261201.json'),
                        '--expected-sha', '53322bb25d81684f2500ad55692834724f3941ca84f58793d1dc601923cc0635'], check=True)
if capture:
    summary = capture_summary(HERE / 'raw-manifest.json')
    write_json(HERE / 'summary.json', summary)
    print(json.dumps(summary), flush=True)
