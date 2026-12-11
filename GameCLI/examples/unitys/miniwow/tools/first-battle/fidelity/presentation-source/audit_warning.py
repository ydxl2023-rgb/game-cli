"""Compare actual warning tracks and slot poses with the unchanged original binary at those exact clip times."""
from pathlib import Path
import argparse
import json
import struct

parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument('case', type=Path)
parser.add_argument('--poses', type=Path, required=True)
parser.add_argument('--output', type=Path, required=True)
args = parser.parse_args()
if args.output.exists():
    raise RuntimeError('Preserve earlier comparison output')
frames = json.loads((args.case / 'raw-actor-frames.json').read_text(encoding='utf8'))
original = json.loads(args.poses.read_text(encoding='utf8'))
poses = {struct.pack('<f', pose['time']): {slot['name']: slot for slot in pose['slots']} for pose in original['poses']}
births = {}
slot_checks = 0
observations = 0
max_rgba_error = 0
max_scale_error = 0
failures = []
for frame in frames:
    for passage in frame['passages']:
        for graphic in passage.get('warningGraphics', []):
            if not graphic['active']:
                continue
            observations += 1
            births.setdefault(graphic['id'], {'lane': graphic['lane'], 'firstTrackTime': graphic['trackTime']})
            scale_error = max(abs(value * graphic['meshScale'] - 234) for value in graphic['localScale'])
            max_scale_error = max(max_scale_error, scale_error)
            if scale_error > .0001 or graphic['localPosition'] != [0, 0, 0] or graphic['graphSize'] != [0, 0]:
                failures.append({'frame': frame['frame'], 'kind': 'source-wrapper-conversion', 'graphic': graphic})
            if graphic['speed'] != 1 or graphic['loop'] or not graphic['unscaled']:
                failures.append({'frame': frame['frame'], 'kind': 'source-ui-clock-or-loop', 'graphic': graphic})
            pose = poses[struct.pack('<f', graphic['animationTime'])]
            for slot in graphic['slots']:
                expected = pose[slot['name']]
                error = max(abs(a - b) for a, b in zip(slot['rgba'], expected['rgba']))
                max_rgba_error = max(max_rgba_error, error)
                slot_checks += 1
                if slot['attachment'] != expected['attachment'] or error > 2e-6:
                    failures.append({'frame': frame['frame'], 'kind': 'original-slot-pose',
                                     'slot': slot, 'expected': expected, 'clipTime': graphic['animationTime']})
if len(births) != 3 or any(item['firstTrackTime'] != 0 for item in births.values()):
    failures.append({'kind': 'native-first-pose-without-seek', 'births': births})
result = {'scope': 'Original binary slot attachment/RGBA poses at actual clip times, native zero-time births and '
                   'source-derived scale/independent UI playback. Does not prove original native engine body or video pixel identity.',
          'originalBinarySha256': original['binarySha256'], 'actualGraphicObservations': observations,
          'actualBirths': list(births.values()), 'originalSlotPoseChecks': slot_checks,
          'maxSlotRgbaError': max_rgba_error, 'maxEffectiveCanvasScaleError': max_scale_error,
          'failureCount': len(failures), 'failures': failures[:40],
          'passedWithinScope': bool(observations and slot_checks and not failures)}
args.output.write_text(json.dumps(result, indent=2), encoding='utf8')
print(json.dumps({key: value for key, value in result.items() if key != 'failures'}))
if not result['passedWithinScope']:
    raise SystemExit(1)
