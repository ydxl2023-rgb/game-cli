"""Close actual pending clear, jump, exit and birth sequences; retain real reentry and raw frames."""
from pathlib import Path
import hashlib
import importlib.util
import json
import shutil
import subprocess
import sys
import time
import zipfile

HERE = Path(__file__).resolve().parent.parent / 'acceptance/dev-native-room-flow-final17-boundaries'
HERE.mkdir(exist_ok=False)
sys.argv = [__file__, 'room-boundaries']
spec = importlib.util.spec_from_file_location('protected', HERE.parent / 'independent-final2/run.py')
r = importlib.util.module_from_spec(spec)
spec.loader.exec_module(r)
r.HERE = HERE


def matches(frame, phase):
    for room in frame.get('rooms', []):
        actors = [a for a in frame['actors'] if a['room'] == room['id']]
        hero = next((a for a in actors if '/hero_' in a['model']), None)
        sequence = room.get('roomSequence')
        if phase == 'clear' and sequence and sequence['elapsed'] < .4:
            return True
        if phase == 'jump' and hero and hero['track'] == 'jump':
            return True
        if phase == 'exit' and sequence and room['outcomeReady'] and hero and hero['track'] == 'run':
            return True
        bosses = [a for a in actors if '/moster_3_chailangren/' in a['model']]
        if phase == 'hidden' and any(not a['renderer'] for a in bosses):
            return True
        if phase == 'birth' and any(a['renderer'] and
                                   (a['track'] == 'birth' or a['mixingFrom'] == 'birth') for a in bosses):
            return True
    return False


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
    for phase in ('clear', 'jump', 'exit', 'hidden', 'birth'):
        r.select()
        current = r.depart()
        r.click('ContinueClick', retry=True)
        deadline = time.monotonic() + 100
        while time.monotonic() < deadline:
            frame = json.loads(r.call('MiniwowBattleHitReactionProbe', 'Snapshot'))
            if matches(frame, phase):
                break
            time.sleep(.025)
        else:
            raise RuntimeError('Actual source phase not observed: ' + phase)
        r.save(phase + '-before-close', frame)
        old_room_ids = {room['id'] for room in frame['rooms']}
        closed = json.loads(r.call('MiniwowBattleRoomFlowProbe', 'RememberAndClose'))
        r.save(phase + '-synchronous-close', closed)
        assert any(t['active'] for t in closed['before']['oldTweens'])
        assert all(not t['active'] for t in closed['after']['oldTweens']), closed
        assert all(room['closed'] for room in closed['after']['oldRooms']), closed
        r.town(baseline)
        retired = json.loads(r.call('MiniwowBattleRoomFlowProbe', 'RetiredState'))
        r.save(phase + '-retired-native-state', retired)
        assert all(not t['active'] for t in retired['oldTweens']), retired
        r.select()
        fresh = r.depart()
        assert fresh['active'] != current['active']
        late = json.loads(r.call('MiniwowBattleRoomFlowProbe', 'LateNotifications'))
        r.save(phase + '-old-notifications-twice', late)
        time.sleep(1.5)
        after = json.loads(r.call('MiniwowBattleHitReactionProbe', 'Snapshot'))
        actual = r.observe(phase + '-fresh-after-wait')
        assert not old_room_ids.intersection(room['id'] for room in after['rooms'])
        assert actual['active'] == fresh['active'] and actual['current'] and actual['rooms'] == 3
        assert actual['attempt'] is None and not actual['receipts'] and not actual['passed']
        assert actual['gold'] == 19000 and not actual['claimed']
        r.save(phase + '-fresh-actors', after)
        r.independent('Close')
        r.town(baseline)
        print(json.dumps({'phase': phase, 'synchronousKill': True, 'freshAttemptRetained': True}), flush=True)
    r.save('final-town', r.observe())
    console = r.cli('console', '--type', 'error', '--count', '12')
    r.save('console', console)
    assert console['totalCount'] == 0, console
finally:
    try:
        try:
            audit = json.loads(r.call('MiniwowBattleHitReactionProbe', 'End', 'final17-room-boundaries'))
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
stamps = (capture / 'frames.tsv').read_text(encoding='utf8').splitlines()
summary = {'frames': len(stamps), 'duration': float(stamps[-1].split('\t')[0]),
           'rawZipSha256': hashlib.sha256((HERE / 'original-frames.zip').read_bytes()).hexdigest()}
(HERE / 'summary.json').write_text(json.dumps(summary, indent=2), encoding='utf8')
print(json.dumps(summary), flush=True)
