"""Check actual isolated animation state and native overlapping entrance mixes."""
from collections import defaultdict
from pathlib import Path
import hashlib
import json
import sys

directory = Path(sys.argv[1])
source = directory / 'raw-actor-frames.json'
frames = json.loads(source.read_text('utf8'))
heroes = defaultdict(list)
boss_blends = []
actor_ids = set()
for frame in frames:
    for actor in frame['actors']:
        actor_ids.add(actor['id'])
        assert actor['usesSharedMixData'] is False, actor
        model = actor['model'].split('/')[-2]
        if model.startswith('hero_') and actor['track'] == 'battle_idle' and actor['mixingFrom'] == 'run':
            assert abs(actor['mixDuration'] - .2) < 1e-6, actor
            heroes[model].append({'uiTime': frame['uiTime'], 'mixTime': actor['mixTime'],
                                  'mixDuration': actor['mixDuration'], 'speed': actor['speed']})
        if model == 'moster_3_chailangren' and actor['track'] == 'battle_idle' and actor['mixingFrom'] == 'birth':
            assert abs(actor['mixDuration'] - .1) < 1e-6, actor
            boss_blends.append({'uiTime': frame['uiTime'], 'mixTime': actor['mixTime'],
                                'mixDuration': actor['mixDuration'],
                                'birthTrackTime': actor['mixingFromTrackTime'], 'speed': actor['speed']})
assert set(heroes) == {'hero_20025', 'hero_20029', 'hero_20033'}, set(heroes)
assert boss_blends
report = {'status': 'passed-exercised-native-instance-and-overlap-only',
          'inputSha256': hashlib.sha256(source.read_bytes()).hexdigest(),
          'actorInstancesNotUsingSharedAssetMixData': len(actor_ids),
          'heroRunToIdleSamples': dict(heroes), 'bossBirthToIdleSamples': boss_blends,
          'sourceContract': 'Hero default0/four explicit pairs and Boss default0/birth-to-idle0.1; native AddAnimation(delay0) overlaps by mix duration',
          'notClaimed': ['Original external CustomAnimator body', 'Jump/Death mix visible runtime coverage',
                         'Complete model/room/video equality']}
(directory / 'instance-mix-comparison.json').write_text(json.dumps(report, indent=2), encoding='utf8')
print(json.dumps({'status': report['status'], 'actorInstances': len(actor_ids),
                  'heroRunToIdleSamples': {model: len(values) for model, values in heroes.items()},
                  'bossBirthToIdleSamples': len(boss_blends)}))
