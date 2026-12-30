"""Verify archived MW-079 Play snapshots without connecting to Unity."""
import hashlib
import json
from pathlib import Path

HERE = Path(__file__).resolve().parent
PROJECT = HERE.parents[3]
ROOT = PROJECT / 'client/Library/GameCLI/RelicSystem'
SNAPS = [ROOT / 'window-20261230-133839-9bb71f/cache-0.json']
SNAPS.extend(ROOT / 'window-20261230-133913-f83f0c' / f'cache-{n}.json' for n in (16, 19, 22))
TYPES = {'UIStatue', 'UIRelicAlbum', 'UIRelicDraw'}


def verify():
    if not __debug__:
        raise RuntimeError('Run with assertions enabled')
    report = {'inputs': [], 'warmAttempts': 0}
    instances = set()
    last = 0
    for step, path in enumerate(SNAPS):
        raw = path.read_bytes()
        data = json.loads(raw)
        for key in ('assembly', 'widgetAssembly', 'sandbox'):
            assert report.setdefault(key, data[key]) == data[key]
        assert Path(data['sandbox']).resolve() == ROOT / 'isolated-closeout-32'
        assert last < data['frame']
        last = data['frame']
        for key in ('cameras', 'opening', 'loading'):
            assert data[key] == []
        assert data['activeEffects'] == data['effectTargets'] == 0
        if step == 0:
            target, = data['captures']
            surface, = data['surfaces']
            assert target['ready'] and target['name'] == 'RelicPreviewPage'
            assert surface['created'] and surface['name'] == 'GrowthPopupBackdrop_' + str(target['id'])
        else:
            assert data['captures'] == data['surfaces'] == []
        if step % 2:
            assert data['live'] == {}
            for key in ('cache', 'owners', 'movies', 'isolatedWarm'):
                assert data[key] == []
        else:
            assert data['movies'] == [dict(isPrepared=False, isPlaying=False, bound=False)]
            assert len(data['owners']) == len(data['cache']) == len(data['isolatedWarm']) == len(TYPES)
            assert {o['type'] for o in data['owners']} == TYPES
            for owner in data['owners']:
                asset = owner['asset']
                name = owner['type']
                folder = 'statue' if name == 'UIStatue' else 'relic'
                assert asset['path'] == f'assets/data/widgets/{folder}/{name.lower()}.prefab'
                assert data['live'][name] == 1 and owner['id'] not in instances
                instances.add(owner['id'])
                assert asset in data['cache'] and asset['count'] == 1 and not asset['preload']
                warm, = (row for row in data['isolatedWarm'] if row['path'] == asset['path'])
                assert warm['ok'] and warm['evicted'] and warm['attempts'] == 36 and warm['callbacks'] == 12
                assert [warm[k] for k in ('initial', 'warmed', 'paired', 'returned', 'retained')] == [1, 2, 4, 2, 1]
                assert warm['liveBefore'] == warm['liveAfter'] == 1
                report['warmAttempts'] += warm['attempts']
        report['inputs'].append(dict(path=path.relative_to(PROJECT).as_posix(),
            sha256=hashlib.sha256(raw).hexdigest(), frame=last, owners=data['owners'],
            surfaces=data['surfaces'], live=data['live']))
    report['ok'] = True
    return report


if __name__ == '__main__':
    print(json.dumps(verify(), ensure_ascii=False, indent=2))
