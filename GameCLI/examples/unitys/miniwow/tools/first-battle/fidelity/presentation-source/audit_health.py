"""Compare actual native health observations with inspected original component and scene geometry."""
from pathlib import Path
import argparse
import json

parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument('case', type=Path)
parser.add_argument('--output', type=Path, required=True)
args = parser.parse_args()
if args.output.exists():
    raise RuntimeError('Preserve prior analysis; choose a new output path')
source = json.loads((Path(__file__).parent / 'layout.json').read_text(encoding='utf8'))
frames = json.loads((args.case / 'raw-actor-frames.json').read_text(encoding='utf8'))
observations = 0
boss_rooms = 0
weak_openings = set()
projection_checks = 0
max_fill_error = 0
max_projection_error = 0
max_aspect_error = 0
previous = {}
failures = []
for frame in frames:
    rooms = {room['id']: room for room in frame['rooms']}
    current = {}
    components = frame.get('healthComponents', [])
    for component in components:
        if not component['attached']:
            continue
        observations += 1
        maximum = component['maximum']
        expected = min(1, max(0, component['displayedHealth'] / maximum)) if maximum > 0 else 0
        fill_error = max(abs(component['fill'] - expected), abs(component['shieldFill'] - expected))
        max_fill_error = max(max_fill_error, fill_error)
        max_aspect_error = max(max_aspect_error,
                               abs(component['cameraAspect'] - source['camera']['fullCameraWorldWidth'] / 5.1))
        if fill_error > 2e-6 or abs(component['width'] - 59 * 1.5) > 1e-5 or abs(component['height'] - 13 * 1.5) > 1e-5:
            failures.append({'frame': frame['frame'], 'kind': 'native-fill-or-geometry', 'component': component})
        if component['rootPivot'] != [.5, 0] or component['shieldIcon']:
            failures.append({'frame': frame['frame'], 'kind': 'root-pivot-or-initial-shield', 'component': component})
        if component['morale'] and component['displayedHealth'] in (15, 40) and maximum == 100:
            weak_openings.add(component['displayedHealth'])
        if 'surfaceCorners' not in component:
            continue
        current[component['id']] = component
        old = previous.get(component['id'])
        # This observer executes before LateUpdate; compare stationary source mounts only,
        # and retain moving frames rather than silently accepting their earlier rendered position.
        if not old or old['rootWorldPosition'] != component['rootWorldPosition']:
            continue
        if old['modelRoot'] != component['modelRoot']:
            continue
        corners = component['surfaceCorners']
        mount = component['rootWorldPosition']
        point = component['textPoint']
        width = source['camera']['fullCameraWorldWidth']
        x = (mount[0] + point[0] * component['rootRightX'] - component['cameraX']) / width + .5
        y = (mount[1] + point[1] - .2 - component['cameraY']) / 5.1 + .5
        expected_position = [corners[0][0] + x * (corners[3][0] - corners[0][0]),
                             corners[0][1] + y * (corners[1][1] - corners[0][1])]
        error = max(abs(actual - expected) for actual, expected in zip(component['position'], expected_position))
        max_projection_error = max(max_projection_error, error)
        projection_checks += 1
        if error > .03:
            failures.append({'frame': frame['frame'], 'kind': 'source-mount-projection',
                             'actual': component['position'], 'expected': expected_position,
                             'component': component['id']})
    for room in rooms.values():
        if room['boss'] and not room['closed']:
            boss_rooms += 1
            unexpected = [component for component in components if component['room'] == room['id']
                          and component['attached'] and not component['morale']]
            if unexpected:
                failures.append({'frame': frame['frame'], 'kind': 'boss-small-attribute-component', 'items': unexpected})
    previous = current
result = {'scope': 'Actual native fill, original geometry/pivot, stationary Text mount projection and Boss exclusion; '
                   'does not assert unavailable morale state, timing or complete video identity',
          'frames': len(frames), 'componentObservations': observations, 'bossRoomObservations': boss_rooms,
          'weakNormalizedOpeningsObserved': sorted(weak_openings), 'stationaryProjectionChecks': projection_checks,
          'maxFillError': max_fill_error, 'maxProjectionErrorCanvasUnits': max_projection_error,
          'maxSourceCameraAspectError': max_aspect_error,
          'failures': failures[:50], 'failureCount': len(failures),
          'passedWithinScope': bool(observations and boss_rooms and not failures and max_aspect_error < 2e-6)}
args.output.write_text(json.dumps(result, indent=2), encoding='utf8')
print(json.dumps({key: value for key, value in result.items() if key != 'failures'}))
if not result['passedWithinScope']:
    raise SystemExit(1)
