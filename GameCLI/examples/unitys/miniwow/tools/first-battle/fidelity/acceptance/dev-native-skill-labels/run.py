"""Record the complete current delivery at1080x2400, retaining native PNGs and720 review frames."""
from pathlib import Path
import hashlib
import importlib.util
import json
import shutil
import subprocess
import sys
import time
import zipfile

from PIL import Image

HERE = Path(__file__).resolve().parent
sys.argv = [__file__, 'skill-labels']
spec = importlib.util.spec_from_file_location('route_helpers', HERE.parent / 'independent-final2/run.py')
r = importlib.util.module_from_spec(spec)
spec.loader.exec_module(r)
r.HERE = HERE
derived = []


def shot(label):
    name = 'native1080-' + str(time.monotonic_ns())
    r.independent('Capture', name)
    source = r.CLIENT / 'Library/MW024' / (name + '.png')
    deadline = time.monotonic() + 8
    while not source.exists() and time.monotonic() < deadline:
        time.sleep(.1)
    native = HERE / (label + '-native1080.png')
    shutil.copyfile(source, native)
    with Image.open(native) as image:
        image.load()
        assert image.size == (1080, 2400), image.size
        image.resize((720, 1600), Image.Resampling.BILINEAR).save(HERE / (label + '-review720.png'))
    derived.append({'native': native.name, 'sourceSize': [1080, 2400], 'reviewSize': [720, 1600],
                    'reviewFilter': 'Pillow bilinear', 'nativeSha256': hashlib.sha256(native.read_bytes()).hexdigest()})
    (HERE / 'derived-images.json').write_text(json.dumps(derived, indent=2), encoding='utf8')


capture = None
r.start_play()
r.call('MiniwowHomeProbe', 'SetResolution', 1080, 2400)
time.sleep(.3)
checkpoint = json.loads(r.probe('Backup'))
r.save('backup', checkpoint)
try:
    r.call('MiniwowExploreDispatchProbe', 'Prepare')
    capture = r.CLIENT / r.call('MiniwowBattleVisualCapture', 'Begin')
    (HERE / 'source.txt').write_text(str(capture), encoding='utf8')
    r.call('MiniwowBattleNumberProbe', 'Begin')
    r.call('MiniwowBattleNumberProbe', 'CaptureTitles', 'dev-native-skill-labels')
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
        raise RuntimeError('Three actual world dispatches never arrived')
    r.save('actual-dispatches', actual)
    baseline = r.observe('town-before-map')
    r.click('TaskClick')
    time.sleep(.3)
    assert r.call('MiniwowTaskGuideProbe', 'ClickGuide', 'Main/MainPage/ExploreBtn').lower() == 'true'
    time.sleep(1.5)
    shot('map')
    r.save('native-map-items', json.loads(r.call('MiniwowBattleMapRewardSetup', 'RuntimeAudit')))
    r.click('StageClick', retry=True)
    time.sleep(.5)
    r.click('SelectClick', retry=True)
    time.sleep(.4)
    shot('stage')
    r.click('GatherClick', retry=True)
    r.wait_depart()
    time.sleep(1.5)
    data = json.loads(r.call('MiniwowBattleDeploymentProbe', 'Inspect'))
    assert data['render'] == {'width': 1080, 'height': 2400}, data['render']
    party = [actor for actor in data['world'] if actor['renderer']
             and any(key in actor['source'] for key in ('20025', '20029', '20033'))]
    assert len(party) == 3 and all('NativeGathering' in actor['path'].split('/') for actor in party)
    r.save('native-gather', data)
    shot('gather')
    r.depart()
    time.sleep(1.3)
    shot('battle-after-fade')
    time.sleep(.55)
    shot('actual-damage')
    r.click('ContinueClick', retry=True)
    r.save('actual-speed-change', r.observe())
    r.save('actual-numbers', json.loads(r.call('MiniwowBattleNumberProbe', 'Snapshot')))
    r.call('MiniwowBattleNumberProbe', 'Showcase')
    time.sleep(.35)
    shot('synthetic-number-components')
    r.save('synthetic-number-components', json.loads(r.call('MiniwowBattleNumberProbe', 'Snapshot')))
    result = r.settle()
    r.save('battle-result', result)
    assert result['wins'] == 3 and result['gold'] == 19000 and not result['claimed']
    report = json.loads(r.probe('Report'))['battle']
    r.save('battle-report', report)
    hp = [lane['encounters'][-1]['rounds'][-1]['actions'][-1]['heroHp'] for lane in report['formation']]
    assert hp == [65, 58, 44], hp
    time.sleep(1.2)
    shot('settlement')
    r.click('ContinueClick', retry=True)
    assert r.town(baseline)['gold'] == 19000
    shot('return-before-claim')
    r.click('TaskClick', retry=True)
    time.sleep(.4)
    assert r.observe()['gold'] == 19400
    r.probe('RepeatClaim')
    assert r.observe()['gold'] == 19400
    r.save('manual-claim', r.observe())
    r.save('after-return-numbers', json.loads(r.call('MiniwowBattleNumberProbe', 'Snapshot')))
    console = r.cli('console', '--type', 'error', '--count', '12')
    r.save('console', console)
    assert console['totalCount'] == 0, console
    print(json.dumps({'route': 'passed', 'render': [1080, 2400], 'capture': [720, 1600],
                      'wins': 3, 'hp': hp, 'manualGold': 19400}), flush=True)
finally:
    try:
        try:
            hit_audit = json.loads(r.call('MiniwowBattleHitReactionProbe', 'End', 'dev-native-skill-labels'))
            shutil.copyfile(r.CLIENT / hit_audit['path'], HERE / 'raw-hit-frames.json')
            audit = json.loads(r.call('MiniwowBattleNumberProbe', 'End', 'dev-native-skill-labels-finally'))
            shutil.copyfile(r.CLIENT / audit['path'], HERE / 'finally-number-frames.json')
        except RuntimeError:
            pass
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
stamps = (capture / 'frames.tsv').read_text(encoding='utf8').splitlines()
result = {'frames': len(stamps), 'duration': float(stamps[-1].split('\t')[0]),
          'renderSize': [1080, 2400], 'captureSize': [720, 1600],
          'rawZipSha256': hashlib.sha256((HERE / 'original-frames.zip').read_bytes()).hexdigest()}
(HERE / 'summary.json').write_text(json.dumps(result, indent=2), encoding='utf8')
print(json.dumps(result), flush=True)
