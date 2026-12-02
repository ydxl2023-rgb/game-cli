"""Compare actual native room/UI observations against decoded original phase contracts."""
from pathlib import Path
import json
import sys

case = Path(sys.argv[1]).resolve()
source = json.loads((Path(__file__).parent / 'source.json').read_text(encoding='utf8'))
frames = json.loads((case / 'raw-actor-frames.json').read_text(encoding='utf8'))
jumps = {h['model']: h['jumpSeconds'] for h in source['heroes']}
errors = {key: [] for key in ('heroEntranceX', 'roomX', 'parallaxX', 'heroExitX',
                             'completionDuration', 'shadeAlpha', 'sealAlpha', 'bossAlpha')}
events = []
start_events = []
teardown_samples = []
seen = set()
progress_samples = 0
progress_residuals = []
allow_old_progress = "--allow-old-progress-residual" in sys.argv
jump_samples = {}
room_order = {}


def quad_out(value):
    value = min(1, max(0, value))
    return 1 - (1 - value) ** 2


for frame in frames:
    for room in frame['rooms']:
        if room['closed']:
            assert room['entranceSequence'] is None and room['roomSequence'] is None
            teardown_samples.append({'frame': frame['frame'], 'room': room['id'],
                                     'passages': len(frame['passages'])})
            continue
        assert frame['passages'], {'frame': frame['frame'], 'room': room}
        rid = room['id']
        index = round((room['x'] - 1000) / 120)
        room_order[rid] = index
        hero = next(a for a in frame['actors'] if a['room'] == rid and '/hero_' in a['model'])
        model = hero['model'].split('/')[-2]
        jump_length = jumps[model]
        encounter = room['encounter']
        entrance = room['entranceSequence']
        complete = room['roomSequence']
        passage = frame['passages'][0]
        if room['boss'] and (rid, 'boss-start') not in seen:
            seen.add((rid, 'boss-start'))
            assert passage['warning'][index]
            assert abs(passage['bossStartUi'][index] - frame['uiTime']) < 1e-5
            start_events.append({'room': rid, 'event': 'boss-start', 'frame': frame['frame'],
                                 'uiTime': frame['uiTime'], 'actualStartUi': passage['bossStartUi'][index]})
        if entrance:
            time = entrance['elapsed']
            expected_duration = 3 if encounter == 0 else 2.1 if room['boss'] else 2
            assert abs(entrance['duration'] - expected_duration) < 1e-6
            if encounter == 0:
                expected_x = -2.1 - 5 + 5 * min(1, time / 2)
                errors['heroEntranceX'].append(abs(hero['localPosition'][0] - expected_x))
            else:
                travel = min(1, time / 1.5)
                expected_x = -index * 2.3 - 5 * (encounter - 1 + travel)
                errors['roomX'].append(abs(room['roomX'] - expected_x))
                for group in (1, 2):
                    expected = group * (encounter - 1 + travel)
                    errors['parallaxX'].append(abs(room['parallaxX'][group] - expected))
        if complete:
            # Complete strong source report: final action kills the last enemy in every encounter.
            death_wait = source['sourcePhases']['afterStatusDeathWait']
            clear = source['sourcePhases']['bossClearWait' if room['boss'] else 'normalClearWait']
            clear_end = death_wait + clear + jump_length + sum(source['sourcePhases']['flyCoinWait'])
            final = encounter == 2
            total = clear_end + (source['sourcePhases']['targetWinExitTotal'] if final else 0)
            errors['completionDuration'].append(abs(complete['duration'] - total))
            time = complete['elapsed']
            if final:
                move_start = clear_end + source['sourcePhases']['targetMoveStart']
                expected_x = -2.1 + 12 * min(1, max(0, (time - move_start) / 3))
                errors['heroExitX'].append(abs(hero['localPosition'][0] - expected_x))
                assert room['outcomeReady'] == (time >= move_start - 1e-6)
            assert not room['finished']
            if hero['track'] == 'jump' or hero['mixingFrom'] == 'jump':
                key = (model, encounter)
                jump_samples[key] = jump_samples.get(key, 0) + 1
                assert time >= death_wait + clear - 1e-5
                assert time <= death_wait + clear + jump_length + .15
        for key in ('outcomeReady', 'finished'):
            event = (rid, key)
            if room[key] and event not in seen:
                if key == 'outcomeReady':
                    assert passage['outcomeActive'][index] and passage['outcomeStarted'][index]
                    assert abs(passage['outcomeStartUi'][index] - frame['uiTime']) < 1e-5
                    start_events.append({'room': rid, 'event': 'route-over-start', 'frame': frame['frame'],
                                         'uiTime': frame['uiTime'],
                                         'actualStartUi': passage['outcomeStartUi'][index]})
                seen.add(event)
                events.append({'room': rid, 'model': model, 'event': key, 'frame': frame['frame'],
                               'uiTime': frame['uiTime'], 'heroX': hero['localPosition'][0],
                               'sequence': complete})
        if frame.get('progressIndicators'):
            values = frame['progressIndicators'][0]
            actual = [values[key][index] for key in ('first', 'middle', 'boss')]
            expected = [int(encounter == part) for part in range(3)]
            if actual != expected:
                progress_residuals.append({'frame': frame['frame'], 'room': rid, 'actual': actual,
                                           'expected': expected})
                assert allow_old_progress, progress_residuals[-1]
            progress_samples += 1
    for passage in frame['passages']:
        for index in range(3):
            if passage['outcomeStarted'][index]:
                age = passage['outcomeTimes'][index]
                errors['shadeAlpha'].append(abs(passage['shadeAlpha'][index] - .6 * quad_out(age / .5)))
                errors['sealAlpha'].append(abs(passage['sealAlpha'][index] - quad_out((age - .5) / .25)))
            age = passage['bossTimes'][index]
            if age >= 1.5:
                errors['bossAlpha'].append(abs(passage['bossHudAlpha'][index] - quad_out((age - 1.5) / .25)))

assert len(room_order) == 3
assert len(jump_samples) == 9, jump_samples
assert len(events) == 6, events
assert len(start_events) == 6, start_events
assert progress_samples > 0
for name, values in errors.items():
    assert values, name
    assert max(values) < (1e-5 if name.endswith('X') else 1e-6), (name, max(values))
record = {
    'comparisonVersion': 2, 'passed': not progress_residuals, 'progressResiduals': progress_residuals, 'scope': 'Current strong actual runtime trajectories against decoded source phases; '
                           'existing team/model/viewport geometry is an explicit adapter, no original pixel identity',
    'frames': len(frames), 'progressSamples': progress_samples,
    'jumpSamples': [{'model': key[0], 'encounter': key[1], 'samples': count}
                    for key, count in sorted(jump_samples.items())],
    'channels': {name: {'samples': len(values), 'maxError': max(values)} for name, values in errors.items()},
    'events': events, 'sameFrameStarts': start_events, 'closedTeardownSamples': teardown_samples,
}
(case / 'source-flow-comparison.json').write_text(json.dumps(record, indent=2), encoding='utf8')
print(json.dumps({'passed': record['passed'], 'progressResidualCount': len(progress_residuals), 'frames': len(frames), 'progressSamples': progress_samples,
                  'maxMotionError': max(max(v) for k, v in errors.items() if k.endswith('X'))}))
