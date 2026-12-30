"""Read saved UI ownership snapshots only. Does not invoke the editor."""
import argparse
import hashlib
import json
from pathlib import Path
from probes import WORK

BUSINESS = {'UIHero','UIMarketShop','UIShopPurchase','UIRelicAlbum','UIRelicDraw','UIStatue'}
OWNED = BUSINESS | {'UIHome'}


def inspect(path, closed):
    raw = path.read_bytes()
    data = json.loads(raw)
    sandbox = Path(data['sandbox'])
    assert sandbox.parent == WORK and sandbox.name.startswith('isolated-closeout-')
    visible = {key for key in data['live'] if key in OWNED}
    owners = {item['type']:item for item in data['owners'] if item['type'] in OWNED}
    assert visible == set(owners), (path, visible, owners)
    for key,item in owners.items():
        assert data['live'][key] == 1
        asset = item['asset']
        assert asset in data['cache'] and asset['count'] == 1 and not asset['preload'], item
    for warm in data['isolatedWarm']:
        assert warm['ok'] and warm['liveBefore'] == warm['liveAfter'], warm
    if closed:
        assert not (visible & BUSINESS), visible
        assert data['opening'] == data['loading'] == data['movies'] == data['captures'] == []
        assert data['effectTargets'] == data['activeEffects'] == 0
        names = {k.lower() for k in BUSINESS | {'UIMarketList'}}
        assert not [item for item in data['cache'] if Path(item['path']).stem.lower() in names]
    return dict(file=path.relative_to(WORK).as_posix(), sha256=hashlib.sha256(raw).hexdigest(),
                closed=closed, frame=data['frame'], sandbox=sandbox.name, assembly=data['assembly'],
                visible=sorted(visible), plate=data['live'].get('UIHomeSideTask',0),
                warmAttempts=sum(r['attempts'] for r in data['isolatedWarm']),
                pending=data['opening']+data['loading'], activeEffects=data['activeEffects'],
                surfaces=data['surfaces'], movies=data['movies'])


if __name__ == '__main__':
    if not __debug__:
        raise RuntimeError('Assertions required')
    parser = argparse.ArgumentParser()
    parser.add_argument('sessions', nargs='+', help='Side81 run directories')
    parser.add_argument('--closed', action='store_true', help='Require no transient shop, hero or relic pages at end')
    opt = parser.parse_args()
    report = []
    for folder in opt.sessions:
        base = (WORK / folder).resolve(strict=True)
        assert base.parent == WORK
        paths = sorted(base.glob('owners-*.json'))
        assert paths and (base / 'owners-end.json').is_file()
        report.extend(inspect(p, opt.closed and p.stem == 'owners-end') for p in paths)
    print(json.dumps(sorted(report, key=lambda r:(r['sandbox'], r['frame'])), ensure_ascii=False, indent=2))
