"""Audit an isolated, closed D-FIX route. No profile access and no Unity calls."""
import hashlib
import json
import sys
from pathlib import Path

from review_config import root, source, installed


def balance(save):
    return tuple(save['items'].get(k, 0) for k in ('70047', '70008', '83101'))


def compare_fight(before, after, stage):
    f = after['lastFight']
    assert f['stageId'] == stage and f['mode'] == 0
    assert (f['ruleVersion'], f['orderVersion'], f['formatVersion']) == (4, 5, 6)
    assert f['roomPath'] == installed('FightRule')[stage]['RoomPath']
    assert [lane['number'] for lane in f['formation']] == [1, 2, 3]
    assert f['wins'] == sum(lane['won'] for lane in f['formation'])
    assert f['won'] == (f['wins'] >= source('battle')[stage]['PassedNeedWinTeamNum'])
    assert stage - 1 in before['passedStages'] and stage not in before['passedStages']
    assert f['attemptId'] not in before['fightReceipts']
    assert after['fightReceipts'].count(f['attemptId']) == 1
    assert set(after['fightReceipts']) == set(before['fightReceipts']) | {f['attemptId']}
    assert set(after['passedStages']) == set(before['passedStages']) | ({stage} if f['won'] else set())
    expected = [(x['Id'], x['Num']) for x in source('battle')[stage]['Reward']] if f['won'] else []
    assert [(x['itemId'], x['amount']) for x in f['grantedRewards']] == expected
    assert balance(after) == tuple(n + dict(expected).get(k, 0)
                                   for n, k in zip(balance(before), [70047, 70008, 83101]))
    print(stage, f['roomPath'], f['wins'], balance(before), '->', balance(after))
    for lane in f['formation']:
        lane_id = lane['number']
        heroes = sorted((x['ownedHeroId'], x['slot']) for x in lane['members'])
        slots = sorted((x['ownedHeroId'], x['slot'] + 1) for x in before['deployment']['slots']
                       if x['lane'] == lane_id)
        assert heroes == slots, (heroes, slots)
        assert all(m['modelId'] == m['ownedHeroId'] for m in lane['members'])
        if lane['won']:
            assert len(lane['encounters']) == 3
        plays = []
        waves = []
        for n, encounter in enumerate(lane['encounters'], 1):
            assert encounter['waveId'] == stage * 100 + n
            wave = installed('FightWave')[encounter['waveId']]
            enemies = {x['instanceId']: x['modelId'] for x in encounter['enemies']}
            assert list(enemies.values()) == wave[['Monsters', 'MiddleMonsters', 'LowerMonsters'][lane_id - 1]]
            waves.append(list(enemies.values()))
            for step in encounter['rounds']:
                for action in step['actions']:
                    if action['casterId'] in enemies:
                        plays.append((enemies[action['casterId']], action['playId']))
                        if action['playId'] in (80028, 8000028):
                            assert action['playback']['HitTimes'] == source('skillplay')[action['playId']]['HitTimes']
                            assert enemies[action['casterId']] == 50130
        print(' lane', lane_id, 'heroes', [x[0] for x in sorted(heroes, key=lambda x: x[1])],
              'enemies', waves, 'enemy plays', plays)
    return f['won']


def run(directory, preflight):
    records = (directory / 'transactions.jsonl').read_text(encoding='utf8').splitlines()
    source_file = json.loads((directory / 'source.json').read_bytes())
    source_data = Path(source_file['path']).read_bytes()
    assert hashlib.sha256(source_data).hexdigest() == source_file['sha256']
    initial = json.loads(json.loads(source_data)['home.homeentity.village'])
    start = max(initial['passedStages']) + 1
    assert 106009 <= start <= 106017
    expected = [start] if preflight else list(range(start, 106017))
    before = None
    clears = []
    settled = []
    restarted = False
    parent = source_file['sha256']
    for record in map(json.loads, records):
        label = record['label']
        path = directory / 'checkpoints' / Path(record['path']).name
        data = path.read_bytes()
        assert hashlib.sha256(data).hexdigest() == record['sha256'], path.name
        assert record['parent'] == parent, path.name
        parent = record['sha256']
        village = json.loads(json.loads(data)['home.homeentity.village'])
        assert record['chapter'] == 40 and len(record['receipts']) == 326
        assert set(record['passed']) == set(village['passedStages'])
        if before is None:
            assert village['lastFight'] == initial['lastFight']
            assert village['fightReceipts'] == initial['fightReceipts']
            assert village['passedStages'] == initial['passedStages']
            assert balance(village) == balance(initial)
        elif label.startswith('visible-'):
            stage = int(label.split('-')[-1])
            if compare_fight(before, village, stage):
                clears.append(stage)
        elif label.startswith('settled-') or label in ('before-restart', 'restarted', 'restored-map'):
            assert balance(before) == balance(village)
            for key in ('lastFight', 'fightReceipts', 'passedStages', 'receipts'):
                assert before[key] == village[key], (label, key)
            if label.startswith('settled-') and village['lastFight']['won']:
                settled.append(village['lastFight']['stageId'])
            if label == 'restarted' and clears == expected:
                restarted = True
        before = village
    print('Chain', len(records), 'checkpoints', 'clears', clears, 'returns', settled, 'restart', restarted)
    protection = json.loads((directory / 'protection.json').read_bytes())
    restored = json.loads((directory / 'restoration.json').read_bytes())
    for data, mirror, digest in [('archive', 'mirror', 'sha256'),
                                 ('typed', 'typedMirror', 'typedSha256'),
                                 ('completeNamespace', 'completeNamespaceMirror', 'completeNamespaceSha256')]:
        contents = Path(protection[data]).read_bytes()
        assert contents == Path(protection[mirror]).read_bytes()
        assert hashlib.sha256(contents).hexdigest() == protection[digest]
    assert restored['namespaceHash'] == protection['completeNamespaceCanonicalSha256']
    original = json.loads(json.loads((directory / 'typed-backup.json').read_bytes())['fingerprint'])
    assert original == json.loads((directory / 'typed-restored.json').read_bytes())
    assert restored['exactNamespace'] and restored['exactTyped'] and not restored['backupActive']
    assert not restored['recordingPids'] and not restored['errors']
    assert not restored['editor']['isPlaying'] and not restored['editor']['isPaused']
    print('Restoration: mirrors, SHA256, typed fingerprints, namespace, recording and editor checks passed')
    assert clears == settled == expected
    assert restarted


if __name__ == '__main__':
    if not __debug__:
        raise RuntimeError('Use Python without -O')
    route = root / 'client/Library/GameCLI/Continuous' / sys.argv[1]
    run(route, any(x.startswith('DFIX-Pre') for x in route.parts))
