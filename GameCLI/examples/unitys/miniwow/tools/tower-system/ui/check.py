"""Read-only checks on the actual generated trial and tower prefabs, images and bindings."""
from pathlib import Path
import csv
import hashlib
import json
import re
import struct

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
CLIENT = ROOT / 'client'
WORK = CLIENT / 'Library/GameCLI/TowerSystem'


def read(path):
    return json.loads(path.read_text(encoding='utf-8-sig'))


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def table(name):
    return read(CLIENT / f'Assets/Data/Jsons/Excels/{name}Config.bytes')['data']


def prefab(name):
    path = CLIENT / f'Assets/Data/Widgets/{name}/UI{name}.prefab'
    raw = path.read_text(encoding='utf-8')
    ids = re.findall(r'^--- !u!\d+ &(-?\d+)', raw, re.M)
    references = set(re.findall(r'\{fileID: (-?\d+)\}', raw)) - {'0'}
    assert len(ids) == len(set(ids)) and references <= set(ids), (name, references - set(ids))
    for dry in ['True', 'False']:
        report = read(WORK / f'UI{name}-{dry}.json')
        summary = report['data']
        assert report['ok'] and not summary['issues']
        assert summary['fieldCount'] == summary['boundTargetCount']
        assert summary['prefabPath'] == path.relative_to(CLIENT).as_posix()
    return raw, dict(path=path.relative_to(ROOT).as_posix(), sha256=digest(path), objects=len(ids),
                     bound=summary['boundTargetCount'], unresolvedLocalReferences=[])


def main():
    assert __debug__
    source = read(HERE / 'source.json')
    result = read(WORK / 'ui-apply.json')
    assert result['ok'] and result['pages'] == 10 and result['images'] == len(source['images'])
    for pack in source['bundle'].values():
        assert digest(CLIENT / 'Library/GameCLI/Continuous/cache106' / pack['file']) == pack['sha256']
    paths = {r['destination'] for r in source['images'].values()}
    missing = [p for p in paths if not (CLIENT / p).is_file() or not (CLIENT / (p + '.meta')).is_file()]
    assert not missing, missing
    with (HERE / 'images.csv').open('w', encoding='utf-8', newline='') as stream:
        out = csv.writer(stream, lineterminator='\n')
        out.writerow(['Name', 'Package', 'ItemOrPathID', 'AtlasID', 'UnityPath', 'GUID', 'SHA256'])
        for name, row in sorted(source['images'].items()):
            path = CLIENT / row['destination']
            meta = path.with_suffix('.png.meta').read_text(encoding='utf-8')
            guid = re.search(r'^guid: ([0-9a-f]{32})$', meta, re.M)[1]
            object_id = row['item_id'] if 'item_id' in row else source['bundle'][name]['objects'][name]
            out.writerow([name, row.get('package', name), object_id, row.get('atlas_id', ''),
                          row['destination'], guid, digest(path)])
    aliases = {r[k] for r in table('TowerItem').values() for k in ['IconPath', 'SmallIconPath']}
    assert aliases <= paths, aliases - paths
    tower, tower_info = prefab('Tower')
    trial, trial_info = prefab('Arena')
    targets = ['PlayMode/PlayModePage/list/1/enterBtn', 'Dungeon/DungeonMainPage/challengeBtn',
               'Dungeon/DungeonMainPage/sweepBtn', 'Dungeon/DungeonSelectHeroPage/quickBtn',
               'Dungeon/DungeonSelectHeroPage/startBtn', 'Dungeon/DungeonSweepPage/sureBtn']
    for target in targets:
        assert (tower + trial).count('targetKey: ' + target + '\n') == 1, target
    vectors = {}
    for field in ('actors', 'frames', 'models', 'heroHeads', 'heroBodies', 'itemIcons', 'borders', 'slotIcons',
                  'slotFrames', 'slotLabels', 'tierLabels', 'backdrops', 'roles', 'resultTitles', 'winArt', 'loseArt', 'statArt'):
        vector = re.search(r'^  ' + field + r':\n((?:  - .+\n)+)', tower, re.M)[1]
        vectors[field] = re.findall(r'guid: ([0-9a-f]{32})', vector)
        assert vector.count('fileID:') == result['bindings'][field] and 'fileID: 0}' not in vector, field
    def guid_for(path):
        meta = (CLIENT / (path + '.meta')).read_text(encoding='utf-8')
        return re.search(r'^guid: ([0-9a-f]{32})$', meta, re.M)[1]

    def lookup(ids, field, expected):
        packed = bytes.fromhex(re.search('^  ' + ids + ': ([0-9a-f]+)$', tower, re.M)[1])
        observed = [item[0] for item in struct.iter_unpack('<i', packed)]
        assert sorted(observed) == sorted(expected), ids
        assert [guid_for(expected[i]) for i in observed] == vectors[field], field

    lookup('itemIds', 'itemIcons', {int(k): v['IconPath'] for k, v in table('TowerItem').items()})
    lookup('modelIds', 'models', {r['hero']: r['unity'] for r in read(HERE / 'models.json')})
    for ids, field, key in [('heroIds', 'heroHeads', 'heroHeads'), ('bodyIds', 'heroBodies', 'bodies')]:
        lookup(ids, field, {int(k): source['images'][v]['destination'] for k, v in source[key].items()})
    assert vectors['frames'] == [guid_for(source['images']['Anim_Fire_' + str(f['index'])]['destination'])
                                 for f in source['flame']['frames']]
    guards = {r['Hero'] for r in table('TowerHero').values()}
    models = {row['id'] for row in read(WORK / 'battle/assets.json')['models']}
    assert guards <= models and guards <= {int(key) for key in source['bodies']}
    assert result['bindings']['models'] == len(models)
    assert len(table('TowerItem')) == result['bindings']['itemIcons']
    output = dict(source=digest(HERE / 'source.json'), tower=tower_info, trial=trial_info, targets=targets,
                  imagePaths=len(paths), itemPaths=len(aliases), heroes=len(guards), bindings=result['bindings'],
                  checkedAssetOrder=['itemIcons', 'models', 'heroHeads', 'heroBodies', 'frames'],
                  scope='Static prefab and input coverage only. No gameplay, screenshots or pointer evidence.')
    (HERE / 'coverage.json').write_text(json.dumps(output, indent=2) + '\n', encoding='utf-8')
    print(tower_info, trial_info, len(paths), len(aliases), len(guards))


if __name__ == '__main__':
    main()
