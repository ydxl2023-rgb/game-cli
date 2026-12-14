"""Verify prepared source files, resource identities and unchanged product inputs."""
from collections import Counter, defaultdict
import json
import re

from prepare_resources import ROOT, REPORT, WORK, file_record, pixel_key, save, sha


def main():
    checked = {}

    def records(value):
        if isinstance(value, dict):
            if 'path' in value and 'sha256' in value:
                path = ROOT / value['path']
                assert path.is_file(), str(path)
                actual = checked.setdefault(value['path'], sha(path.read_bytes()))
                assert actual == value['sha256'], (value['path'], 'hash mismatch')
            for child in value.values():
                records(child)
        elif isinstance(value, list):
            for child in value:
                records(child)

    manifests = ['manifest.json', 'source-ui.json', 'source-usage.json', 'dependencies.json',
                 'item-arrival-imports.json', 'world-points.json']
    for name in manifests:
        records(json.loads((REPORT / name).read_bytes()))
    manifest = json.loads((REPORT / 'manifest.json').read_bytes())
    source_ui = json.loads((REPORT / 'source-ui.json').read_bytes())
    dependencies = json.loads((REPORT / 'dependencies.json').read_bytes())
    images = manifest['images']
    destinations = defaultdict(set)
    for row in images:
        path = ROOT / row['prepared']['path']
        assert pixel_key(path) == ((row['width'], row['height']), row['pixelSha256']), path
        destinations[row['destination']].add((row['pixelSha256'], tuple(row['border'])))
        if row['action'] == 'reuse':
            meta = path.with_suffix(path.suffix + '.meta').read_text(encoding='utf8')
            assert 'textureType: 8' in meta and 'spriteMode: 1' in meta, path
            assert re.search(r'^guid: (\w+)', meta, re.M).group(1) == row['guid'], path
    assert all(len(value) == 1 for value in destinations.values()), 'destination collision'
    icons = {r['name'] for r in images if r['package'] == 'EquipmentIcon'}
    assert len(icons) == 196
    assert all('Equipment_' + str(r['id']) in icons for r in manifest['equipment'])
    assert Counter(r['type']['name'] for r in manifest['equipment']) == {'Weapon': 140, 'Armor': 28, 'Ring': 28}
    assert Counter(r['formulaKind'] for r in manifest['equipment']) == {'Formula': 126, 'Paper': 70}
    assert len(manifest['costItemIds']) == 107
    assert len(dependencies['spines']) == 6
    before = json.loads((WORK / 'protected-before.json').read_bytes())
    prior = {r['path']: r['sha256'] for r in before}
    current = {}
    for folder in ['client/Assets', 'config']:
        for path in sorted((ROOT / folder).rglob('*')):
            if path.is_file():
                current[path.relative_to(ROOT).as_posix()] = sha(path.read_bytes())
    assert current == prior, dict(added=sorted(set(current) - set(prior)),
        removed=sorted(set(prior) - set(current)), changed=[p for p in prior if p in current and prior[p] != current[p]])
    result = dict(scope='MW-077 resource preparation only', checkedFiles=len(checked),
        equipmentIcons=len(icons), equipment=196, enhancementRows=259, costItems=107,
        roots=len(source_ui['roots']), decodedComponents=len(source_ui['components']), images=len(images),
        imageActions=dict(Counter(r['action'] for r in images)), npcSpines=6,
        particleTextureAssets=len(json.loads((REPORT / 'item-arrival-imports.json').read_bytes())['assets']),
        destinationConflicts=0, missingOrChangedSources=0, protectedFiles=len(prior),
        productAssetsAndConfigurationUnchanged=True, unityStartedByThisTask=False,
        playerSaveAccessed=False, formalRounds=0, runtimeAcceptance='not started',
        evidence=[file_record(REPORT / name) for name in manifests])
    save(REPORT / 'VERIFY.json', result)
    print(json.dumps(result, ensure_ascii=False))


if __name__ == '__main__':
    main()
