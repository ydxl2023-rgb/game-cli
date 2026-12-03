"""Verify real ordinary small bars and Boss-only large HUDs on the current1080 render profile."""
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
sys.argv = [__file__, 'boss']
spec = importlib.util.spec_from_file_location('route_helpers', HERE.parent / 'independent-final2/run.py')
r = importlib.util.module_from_spec(spec)
spec.loader.exec_module(r)
r.HERE = HERE
capture = None
records = []
seen = set()
r.start_play()
r.call('MiniwowHomeProbe', 'SetResolution', 1080, 2400)
time.sleep(.3)
checkpoint = json.loads(r.probe('Backup'))
r.save('backup', checkpoint)
try:
    r.probe('Prepare', True)
    r.call('MiniwowTaskProbe', 'EnterGame')
    time.sleep(2)
    r.select()
    r.wait_depart()
    capture = r.CLIENT / r.call('MiniwowBattleVisualCapture', 'Begin')
    (HERE / 'source.txt').write_text(str(capture), encoding='utf8')
    r.depart()
    time.sleep(1.2)
    ordinary = json.loads(r.independent('BossBars'))
    r.save('ordinary-small-bars', ordinary)
    assert len(ordinary) == 3 and all(not row['bossPresent'] and row['enemySmallBarInstances'] > 0 for row in ordinary)
    deadline = time.monotonic() + 80
    while time.monotonic() < deadline:
        data = json.loads(r.independent('BossBars'))
        records.append({'time': time.time(), 'rooms': data})
        (HERE / 'actual-bars.json').write_text(json.dumps(records, indent=2), encoding='utf8')
        for row in data:
            if row['bossPresent'] and row['bossHudActive'] and row['bossHealth'] > 0:
                assert row['enemySmallBarInstances'] == 0 and row['activeEnemySmallBars'] == 0, row
                assert row['heroSmallBarActive'], row
                seen.add(row['lane'])
        if len(seen) == 3:
            r.independent('Capture', 'native1080-boss-only-large-' + str(time.monotonic_ns()))
            time.sleep(.2)
            break
        time.sleep(.18)
    else:
        raise RuntimeError('Did not observe all three actual Boss HUDs')
    console = r.cli('console', '--type', 'error', '--count', '10')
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
result = {'passed': True, 'scope': 'actual Boss HUD and small-bar presence, not a completed fight',
          'lanes': sorted(seen), 'frames': len(stamps), 'duration': float(stamps[-1].split('\t')[0]),
          'rawZipSha256': hashlib.sha256((HERE / 'original-frames.zip').read_bytes()).hexdigest()}
(HERE / 'summary.json').write_text(json.dumps(result, indent=2), encoding='utf8')
print(json.dumps(result))
