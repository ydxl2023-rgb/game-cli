"""Record actual source Boss entrance at the selected speed with protected save restoration."""
from pathlib import Path
import hashlib
import importlib.util
import json
import shutil
import subprocess
import sys
import time
import zipfile

SPEED = int(sys.argv[1])
assert SPEED in (1, 2)
suffix = sys.argv[2] if len(sys.argv) > 2 else ''
HERE = Path(__file__).resolve().parent.parent / 'acceptance' / ('dev-native-entrance-' + str(SPEED) + 'x' + suffix)
HERE.mkdir(exist_ok=True)
sys.argv = [__file__, 'entrance-' + str(SPEED) + 'x']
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
    time.sleep(3)
    shot('actual-first-room')
    if SPEED == 2:
        r.click('ContinueClick', retry=True)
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
    print(json.dumps({'speed': SPEED, 'wins': 3, 'hp': hp, 'manualGold': 19400, 'consoleErrors': 0}), flush=True)
finally:
    try:
        try:
            audit = json.loads(r.call('MiniwowBattleHitReactionProbe', 'End', 'entrance-' + str(SPEED) + 'x'))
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
