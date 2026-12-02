"""Compare actual room/actor/UI observations with the inspected source entrance timings."""
from pathlib import Path
from collections import defaultdict
import hashlib
import json
import sys

directory = Path(sys.argv[1])
path = directory / 'raw-actor-frames.json'
frames = json.loads(path.read_text('utf8'))
bosses = defaultdict(list)
for frame in frames:
    for actor in frame['actors']:
        if '/moster_3_chailangren/' in actor['model']:
            bosses[actor['id']].append((frame, actor))
assert len(bosses) == 3, len(bosses)
room_order = next(sorted(frame['rooms'], key=lambda room: room['x']) for frame in frames if len(frame['rooms']) == 3)
lanes = {room['id']: index for index, room in enumerate(room_order)}
records = []
for identity, observations in bosses.items():
    first, actor = observations[0]
    room = actor['room']
    lane = lanes[room]
    assert not actor['renderer'], actor
    birth = [(frame, value) for frame, value in observations if value['renderer'] and value['track'] == 'birth']
    assert birth, identity
    speed = birth[0][1]['speed']
    reveal = birth[0][0]['uiTime']
    initial = next(value for value in first['rooms'] if value['id'] == room)
    candidates = [frame for frame in frames if frame['uiTime'] >= first['uiTime'] and
                  any(value['room'] == room and value['track'] in ('attack', 'skill') for value in frame['actors'])]
    assert candidates
    attack = candidates[0]['uiTime']
    hud_frames = [frame for frame in frames if frame['uiTime'] >= first['uiTime'] and
                  any(value['bossHud'][lane] for value in frame['passages'])]
    assert hud_frames
    hud = hud_frames[0]['uiTime']
    hidden_duration = reveal - first['uiTime']
    action_delay = attack - first['uiTime']
    hud_delay = hud - first['uiTime']
    assert abs(hidden_duration - 1 / speed) < .09, (identity, hidden_duration, speed)
    assert abs(action_delay - 2.1 / speed) < .12, (identity, action_delay, speed)
    assert abs(hud_delay - 1.5) < .09, (identity, hud_delay, speed)
    records.append({'boss': identity, 'room': room, 'lane': lane, 'speed': speed,
                    'firstObservedHiddenUI': first['uiTime'], 'initialHiddenDelay': initial['bossBirthDelay'],
                    'visibleBirthSamples': len(birth), 'firstVisibleBirthUI': reveal,
                    'hiddenToRevealUI': hidden_duration,
                    'firstAttackUI': attack, 'entranceToFirstAttackUI': action_delay,
                    'firstBossHudUI': hud, 'entranceToHudUI': hud_delay,
                    'lastVisibleBirthTrackTime': birth[-1][1]['trackTime']})
report = {'status': 'passed-source-timing-bounds-only', 'inputSha256': hashlib.sha256(path.read_bytes()).hexdigest(),
          'source': 'MoveToNextRoom joins hidden1+nativeBirth0.6 then hold0.5; UIGroupBattleCom UI-delay1.5',
          'toleranceUISeconds': {'reveal': .09, 'firstAction': .12, 'hud': .09},
          'scope': 'Actual measured phases with retained sampling error; not video frame/pixel equality', 'bosses': records}
(directory / 'source-entrance-comparison.json').write_text(json.dumps(report, indent=2), encoding='utf8')
print(json.dumps(report))
