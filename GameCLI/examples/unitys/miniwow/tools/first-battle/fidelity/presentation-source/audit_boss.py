"""Compare actual native Boss red/trailing layers and UI tween clocks with the inspected original source."""
from pathlib import Path
import argparse
import json

parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument('case', type=Path)
parser.add_argument('--output', type=Path, required=True)
args = parser.parse_args()
if args.output.exists():
    raise RuntimeError('Preserve earlier analysis output')
frames = json.loads((args.case / 'raw-actor-frames.json').read_text(encoding='utf8'))
previous = {}
observations = 0
transitions = set()
linear_checks = 0
clock_checks = {}
max_fill_error = 0
max_linear_error = 0
max_clock_error = 0
separated = 0
failures = []
unbound_hidden = 0
for frame in frames:
    current = {}
    for bar in frame.get('bossComponents', []):
        maximum = bar['maximum']
        if maximum <= 0:
            unbound_hidden += 1
            if bar['hudAlpha'] != 0 or any(room['boss'] for room in frame['rooms']):
                failures.append({'frame': frame['frame'], 'kind': 'live-boss-without-maximum', 'bar': bar})
            continue
        observations += 1
        current[bar['id']] = (bar, frame['uiTime'])
        expected_red = bar['currentHealth'] / maximum
        expected_trail = bar['displayedHealth'] / maximum
        error = max(abs(bar['red'] - expected_red), abs(bar['trail'] - expected_trail))
        max_fill_error = max(max_fill_error, error)
        if error > 2e-6 or bar['trailWidth'] != 365 * 1.5 or bar['trailHeight'] != 31 * 1.5:
            failures.append({'frame': frame['frame'], 'kind': 'immediate-fill-or-native-geometry', 'bar': bar})
        if bar['redWidth'] != 365 * 1.5 or bar['redHeight'] != 31 * 1.5:
            failures.append({'frame': frame['frame'], 'kind': 'red-native-geometry', 'bar': bar})
        if bar['trail'] > bar['red'] + .001:
            separated += 1
        if not bar['tweenActive'] or not (0 < bar['tweenElapsed'] < .5):
            continue
        transitions.add((bar['id'], bar['currentHealth']))
        linear_checks += 1
        expected = bar['startValue'] + (bar['endValue'] - bar['startValue']) * bar['tweenElapsed'] / .5
        linear_error = abs(expected - bar['displayedHealth'])
        max_linear_error = max(max_linear_error, linear_error)
        if linear_error > .0001 or bar['tweenDuration'] != .5 or bar['tweenSpeed'] != 1:
            failures.append({'frame': frame['frame'], 'kind': 'source-half-second-linear', 'bar': bar, 'expected': expected})
        old = previous.get(bar['id'])
        if old:
            prior, ui_time = old
            if prior['tweenActive'] and prior['currentHealth'] == bar['currentHealth'] and prior['startValue'] == bar['startValue']:
                clock_error = abs((bar['tweenElapsed'] - prior['tweenElapsed']) - (frame['uiTime'] - ui_time))
                max_clock_error = max(max_clock_error, clock_error)
                speed = str(frame['runtimeSpeed'])
                clock_checks[speed] = clock_checks.get(speed, 0) + 1
                if clock_error > .0001:
                    failures.append({'frame': frame['frame'], 'kind': 'source-ui-clock', 'error': clock_error, 'bar': bar})
    previous = current
result = {'scope': 'Actual immediate red fraction, native365x31geometry, .5Linear source tween and stable UI clock. '
                   'No original-video pixel identity or unobserved attribute payload is inferred.',
          'componentObservations': observations, 'actualTransitionValues': len(transitions),
          'unboundAlphaZeroObservationsBeforeAnyBossRoom': unbound_hidden,
          'separatedTrailAndRedObservations': separated, 'linearChecks': linear_checks,
          'uiClockChecksByBattleSpeed': clock_checks, 'maxFillError': max_fill_error,
          'maxLinearHealthError': max_linear_error, 'maxUiClockErrorSeconds': max_clock_error,
          'failureCount': len(failures), 'failures': failures[:30],
          'passedWithinScope': bool(observations and linear_checks and separated and clock_checks and not failures)}
args.output.write_text(json.dumps(result, indent=2), encoding='utf8')
print(json.dumps({key: value for key, value in result.items() if key != 'failures'}))
if not result['passedWithinScope']:
    raise SystemExit(1)
