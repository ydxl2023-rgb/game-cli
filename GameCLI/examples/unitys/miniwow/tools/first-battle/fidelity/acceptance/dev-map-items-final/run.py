"""Record the final ordinary-quality map items using actual three-hero dispatches."""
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
sys.argv = [__file__, 'map']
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
        raise RuntimeError('Actual dispatches did not arrive')
    r.save('actual-world-arrivals', actual)
    baseline = r.observe('town-before-map')
    r.click('TaskClick')
    time.sleep(.3)
    assert r.call('MiniwowTaskGuideProbe', 'ClickGuide', 'Main/MainPage/ExploreBtn').lower() == 'true'
    time.sleep(1.5)
    r.shot('native-map-items')
    audit = json.loads(r.call('MiniwowBattleMapRewardSetup', 'RuntimeAudit'))
    r.save('native-map-items', audit)
    labels = [row for row in audit if row['name'].startswith('MapRewardTierText')]
    frames = [row for row in audit if row['name'].startswith('DropFrame')]
    assert len(labels) == 3 and all(row['active'] and row['text'] == '10级' for row in labels)
    assert len(frames) == 3 and all(row['sprite'].endswith('/common_bg_21.png') for row in frames)
    time.sleep(.7)
    assert audit == json.loads(r.call('MiniwowBattleMapRewardSetup', 'RuntimeAudit'))
    r.click('CloseClick', retry=True)
    assert r.observe()['gold'] == 19000
    console = r.cli('console', '--type', 'error', '--count', '12')
    r.save('console', console)
    assert console['totalCount'] == 0, console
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

with zipfile.ZipFile(HERE / 'original-frames.zip', 'w', zipfile.ZIP_STORED) as archive:
    for path in sorted(capture.iterdir()):
        archive.write(path, path.name)
shutil.copyfile(capture / 'frames.tsv', HERE / 'timestamps.tsv')
stamps = (capture / 'frames.tsv').read_text(encoding='utf8').splitlines()
summary = {'passed': True, 'frames': len(stamps), 'duration': float(stamps[-1].split('\t')[0]),
           'rawZipSha256': hashlib.sha256((HERE / 'original-frames.zip').read_bytes()).hexdigest()}
(HERE / 'summary.json').write_text(json.dumps(summary, indent=2), encoding='utf8')
print(json.dumps(summary))
