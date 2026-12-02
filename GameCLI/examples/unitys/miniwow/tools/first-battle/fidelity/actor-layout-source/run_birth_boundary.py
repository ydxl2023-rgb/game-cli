"""Close actual hidden and visible Boss births and reenter through real gathering each time."""
from pathlib import Path
import hashlib
import importlib.util
import json
import shutil
import subprocess
import sys
import time
import zipfile

HERE = Path(__file__).resolve().parent.parent / 'acceptance/dev-native-entrance-birth-boundary'
HERE.mkdir(exist_ok=True)
sys.argv = [__file__, 'birth-boundary']
spec = importlib.util.spec_from_file_location('protected', HERE.parent / 'independent-final2/run.py')
r = importlib.util.module_from_spec(spec)
spec.loader.exec_module(r)
r.HERE = HERE
capture = None
r.start_play()
r.call('MiniwowHomeProbe', 'SetResolution', 1080, 2400)
checkpoint = json.loads(r.probe('Backup'))
r.save('backup', checkpoint)
try:
    r.probe('Prepare', True)
    capture = r.CLIENT / r.call('MiniwowBattleVisualCapture', 'Begin')
    (HERE / 'source.txt').write_text(str(capture), encoding='utf8')
    r.call('MiniwowBattleHitReactionProbe', 'Begin')
    r.call('MiniwowTaskProbe', 'EnterGame')
    time.sleep(3)
    baseline = r.observe('town-baseline')
    r.select()
    current = r.depart()
    for phase in ('hidden', 'birth'):
        deadline = time.monotonic() + 110
        while time.monotonic() < deadline:
            frame = json.loads(r.call('MiniwowBattleHitReactionProbe', 'Snapshot'))
            bosses = [actor for actor in frame.get('actors', []) if '/moster_3_chailangren/' in actor['model']]
            if any((not actor['renderer'] and actor['track'] != 'death') if phase == 'hidden'
                   else actor['renderer'] and actor['track'] == 'birth' for actor in bosses):
                break
            time.sleep(.1)
        else:
            raise RuntimeError('Actual Boss phase was not observed: ' + phase)
        r.save(phase + '-before-close', frame)
        old_actor_ids = {actor['id'] for actor in frame['actors']}
        old_room_ids = {room['id'] for room in frame['rooms']}
        r.independent('Close')
        r.town(baseline)
        r.select()
        fresh = r.depart()
        assert fresh['active'] != current['active']
        time.sleep(2)
        after = json.loads(r.call('MiniwowBattleHitReactionProbe', 'Snapshot'))
        assert not any(actor['id'] in old_actor_ids for actor in after['actors'])
        assert not any(room['id'] in old_room_ids for room in after['rooms'])
        actual = r.observe()
        assert actual['current'] and actual['rooms'] == 3 and actual['active'] == fresh['active']
        assert actual['attempt'] is None and actual['gold'] == 19000 and not actual['claimed']
        assert after['deathEffects'] == []
        r.save(phase + '-fresh-after-old-wait', after)
        r.save(phase + '-new-attempt-retained', actual)
        current = fresh
        print(json.dumps({'phaseClosed': phase, 'oldObjectsAbsent': True, 'newAttemptRetained': True}), flush=True)
    r.independent('Close')
    final = r.town(baseline)
    r.save('final-town', final)
    console = r.cli('console', '--type', 'error', '--count', '12')
    r.save('console', console)
    assert console['totalCount'] == 0, console
finally:
    try:
        try:
            audit = json.loads(r.call('MiniwowBattleHitReactionProbe', 'End', 'birth-boundary'))
            shutil.copyfile(r.CLIENT / audit['path'], HERE / 'raw-actor-frames.json')
        finally:
            if capture:
                r.end_capture()
    finally:
        r.restore(checkpoint)
        subprocess.run([sys.executable, str(r.ROOT / 'tools/first-battle/fidelity/exact/native_prefs_guard.py'),
                        'verify', str(r.CLIENT / 'Library/MW024Guard/native-d4b-final4-20261201.json'),
                        str(r.ROOT / 'tools/first-battle/fidelity/exact/guard/native-d4b-final4-20261201.json'),
                        '--expected-sha', '53322bb25d81684f2500ad55692834724f3941ca84f58793d1dc601923cc0635'], check=True)
with zipfile.ZipFile(HERE / 'original-frames.zip', 'w', zipfile.ZIP_STORED) as archive:
    for path in sorted(capture.iterdir()):
        archive.write(path, path.name)
shutil.copyfile(capture / 'frames.tsv', HERE / 'timestamps.tsv')
stamps = (capture / 'frames.tsv').read_text('utf8').splitlines()
summary = {'frames': len(stamps), 'duration': float(stamps[-1].split('\t')[0]),
           'rawZipSha256': hashlib.sha256((HERE / 'original-frames.zip').read_bytes()).hexdigest()}
(HERE / 'summary.json').write_text(json.dumps(summary, indent=2), encoding='utf8')
print(json.dumps(summary), flush=True)
