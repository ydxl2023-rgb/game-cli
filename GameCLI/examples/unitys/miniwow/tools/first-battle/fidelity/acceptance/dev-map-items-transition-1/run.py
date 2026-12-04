"""Record current native map items, sequential portal transition and the complete strong first-stage route."""
from pathlib import Path
import hashlib
import importlib.util
import json
import shutil
import subprocess
import sys
import time
import zipfile

HERE = Path(__file__).resolve().parent
sys.argv = [__file__, 'items']
spec = importlib.util.spec_from_file_location('route_helpers', HERE.parent / 'independent-final2/run.py')
r = importlib.util.module_from_spec(spec)
spec.loader.exec_module(r)
r.HERE = HERE
capture = None
r.start_play()
checkpoint = json.loads(r.probe('Backup'))
r.save('backup', checkpoint)
try:
    r.call('MiniwowExploreDispatchProbe', 'Prepare')
    capture = r.CLIENT / r.call('MiniwowBattleVisualCapture', 'Begin')
    (HERE / 'source.txt').write_text(str(capture), encoding='utf8')
    r.call('MiniwowTaskProbe', 'EnterGame')
    time.sleep(2)
    deadline = time.monotonic() + 65
    while time.monotonic() < deadline:
        actual = json.loads(r.call('MiniwowExploreDispatchProbe', 'Snapshot'))
        if len(actual['actual']) == 3:
            break
        time.sleep(.4)
    else:
        raise RuntimeError('Three native world dispatches never arrived')
    r.save('actual-dispatches', actual)
    baseline = r.observe('town-before-map')
    r.click('TaskClick')
    time.sleep(.3)
    assert r.call('MiniwowTaskGuideProbe', 'ClickGuide', 'Main/MainPage/ExploreBtn').lower() == 'true'
    time.sleep(1.5)
    r.shot('map-items')
    audit = json.loads(r.call('MiniwowBattleMapRewardSetup', 'RuntimeAudit'))
    r.save('native-map-items', audit)
    labels = [row for row in audit if row['name'].startswith('MapRewardTierText')]
    assert len(labels) == 3 and all(row['active'] and row['text'] == '10级' for row in labels)
    time.sleep(.7)
    assert audit == json.loads(r.call('MiniwowBattleMapRewardSetup', 'RuntimeAudit')), 'Async icon sync changed geometry'
    r.click('StageClick', retry=True)
    time.sleep(.5)
    r.click('SelectClick', retry=True)
    time.sleep(.4)
    r.click('GatherClick', retry=True)
    r.wait_depart()
    time.sleep(1.5)
    r.inspect('gather-three-native-heroes')
    r.shot('gather')
    r.depart()
    time.sleep(1.3)
    r.shot('battle-after-fade')
    result = r.settle()
    r.save('battle-result', result)
    assert result['wins'] == 3 and result['gold'] == 19000 and not result['claimed']
    report = json.loads(r.probe('Report'))['battle']
    r.save('battle-report', report)
    hp = [lane['encounters'][-1]['rounds'][-1]['actions'][-1]['heroHp'] for lane in report['formation']]
    assert hp == [65, 58, 44], hp
    time.sleep(1.2)
    r.shot('settlement')
    r.click('ContinueClick', retry=True)
    assert r.town(baseline)['gold'] == 19000
    r.shot('return-before-claim')
    r.click('TaskClick', retry=True)
    time.sleep(.4)
    assert r.observe()['gold'] == 19400
    r.probe('RepeatClaim')
    assert r.observe()['gold'] == 19400
    r.save('manual-claim', r.observe())
    console = r.cli('console', '--type', 'error', '--count', '12')
    r.save('console', console)
    assert console['totalCount'] == 0, console
    print(json.dumps({'route': 'passed', 'wins': 3, 'hp': hp, 'manualGold': 19400}), flush=True)
finally:
    try:
        if capture:
            r.end_capture()
    finally:
        r.restore(checkpoint)
        subprocess.run([sys.executable, str(r.ROOT / 'tools/first-battle/fidelity/exact/native_prefs_guard.py'),
                        'verify', str(r.CLIENT / 'Library/MW024Guard/native-d4b-final4-20261201.json'),
                        str(r.ROOT / 'tools/first-battle/fidelity/exact/guard/native-d4b-final4-20261201.json'),
                        '--expected-sha', '53322bb25d81684f2500ad55692834724f3941ca84f58793d1dc601923cc0635'],
                       check=True)

if capture:
    target = HERE / 'original-frames.zip'
    with zipfile.ZipFile(target, 'w', zipfile.ZIP_STORED) as archive:
        for path in sorted(capture.iterdir()):
            archive.write(path, path.name)
    shutil.copyfile(capture / 'frames.tsv', HERE / 'timestamps.tsv')
    stamps = (capture / 'frames.tsv').read_text().splitlines()
    result = {'frames': len(stamps), 'duration': float(stamps[-1].split('\t')[0]),
              'rawZipSha256': hashlib.sha256(target.read_bytes()).hexdigest()}
    (HERE / 'summary.json').write_text(json.dumps(result, indent=2), encoding='utf8')
    print(json.dumps(result), flush=True)
