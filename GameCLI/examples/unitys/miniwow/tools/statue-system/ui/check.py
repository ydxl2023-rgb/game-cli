"""Read-only checks on the actual generated mansion and Lord prefabs, images and bindings."""
from pathlib import Path
import csv
import hashlib
import json
import re


HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
CLIENT = ROOT / 'client'
WORK = CLIENT / 'Library/GameCLI/StatueSystem'


def read(path):
    return json.loads(path.read_text(encoding='utf-8-sig'))


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def table(name):
    return read(CLIENT / f'Assets/Data/Jsons/Excels/{name}Config.bytes')['data']


def prefab(name, folder='Statue'):
    path = CLIENT / f'Assets/Data/Widgets/{folder}/UI{name}.prefab'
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


def quality_colors(source, *prefabs):
    component = source['components']['StatueDetailCom']
    gears = {child['name']: child['gears'][0] for child in component['children'] if child['name'] in ('Name','Tier')}
    expected = []
    for page, _ in component['controllers'][0]['pages']:
        name, outline = gears['Name']['values'].get(page, gears['Name']['default'])
        tier = gears['Tier']['values'].get(page, gears['Tier']['default'])[0]
        expected.extend([name, outline, tier])
    for raw in prefabs:
        entries = re.search(r'^  qualityColors:\n((?:  - .+\n)+)', raw, re.M)[1]
        actual = [[round(float(v)*255) for v in re.findall(r'[rgba]: ([\d.]+)', line)]
                  for line in entries.splitlines()]
        assert actual == expected
    return ['#' + bytes(values).hex() for values in expected]


def check_tower_template(row, tower):
    path = CLIENT / 'Assets/Data/Widgets/Statue/UIStatueItem.prefab.meta'
    guid = re.search(r'^guid: ([0-9a-f]{32})$', path.read_text(encoding='utf-8'), re.M)[1]
    hidden = ['Badge', 'Selected', 'n15']
    for key in hidden:
        node = next(chunk for chunk in row.split('--- !u!1 &') if '\n  m_Name: ' + key + '\n' in chunk)
        identity = int(node.splitlines()[0])
        target = f'target: {{fileID: {identity}, guid: {guid}, type: 3}}'
        assert target + '\n      propertyPath: m_IsActive\n      value: 0\n' in tower, key
    return hidden


def main():
    assert __debug__
    source = read(HERE / 'source.json')
    result = read(WORK / 'ui-apply.json')
    assert result['ok'] and result['bindings']['pages'] == 6 and result['images'] == len(source['images'])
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

    page, page_info = prefab('Statue')
    row, row_info = prefab('StatueItem')
    preview, preview_info = prefab('StatuePreview')
    tower, tower_info = prefab('Tower', 'Tower')
    assert 'm_Name: SweptSeals' in tower
    assert 'm_Name: StatuePreviewPage' in preview
    assert all('m_Name: ' + name in preview for name in ['Dismiss', 'SealName', 'SealTier', 'SealIcon'])
    assert result['bindings']['captures'] == 3
    assert result['bindings']['footers'] == 2 and result['bindings']['growthPanels'] == 6
    assert result['bindings']['pairSheets'] == result['bindings']['pairActions'] == 2
    assert all(result['bindings'][key] == 18 for key in ['pairNames','pairValues','pairUp','pairDown'])
    assert all('m_Name: ' + key + '\n' in page for key in ['PreviewClose','PreviewOwned','PreviewDescription'])
    material = table('TaskRewardDisplay')['70043']
    assert material['IconPath'] == table('TowerItem')['70043']['IconPath']
    assert material['DescriptionTextID'] and (CLIENT / material['QualityFramePath']).is_file()
    colors = quality_colors(source, page, preview)
    hidden = check_tower_template(row, tower)
    for name in ['growthNames', 'growthBefore', 'growthAfter', 'growthArrows']:
        assert result['bindings'][name] == 6
    for component, dropdown in [('StatueEquipAndRuneCom','KindComboBox'),
                                ('DecomposeStatuePage','LevelComboBox'), ('DecomposeStatuePage','QualityComboBox')]:
        options = next(n['options'] for n in source['components'][component]['children'] if n['name'] == dropdown)
        assert options and all(value in page or value.encode('unicode_escape').decode('ascii').lower() in page.lower()
                               for value in options)
    home = (CLIENT / 'Assets/Data/Widgets/Home/UIHome.prefab').read_text(encoding='utf-8')
    unlock = (CLIENT / 'Assets/Data/Widgets/Home/UIFeatureUnlock.prefab').read_text(encoding='utf-8')
    keys = {table('TaskGuide')[str(g + i)]['ActionExpression'].split('"')[1]
            for g in (1031000,1027000) for i in range(1,6)}
    dynamic = 'Lord/LordMainPage/StatueMainCom/StatueEquipAndRuneCom/Bags/0'
    assert dynamic in keys and '  guide: {fileID: 0}' not in row
    for key in keys - {dynamic}:
        assert (page + home).count('targetKey: ' + key + '\n') == 1, key
    def guid(path):
        return re.search(r'^guid: ([0-9a-f]{32})$', (CLIENT / (path + '.meta')).read_text(encoding='utf-8'), re.M)[1]
    def vector(name):
        return re.search(r'^  ' + name + r':\n((?:  - .+\n)+)', page, re.M)[1]
    def guids(name):
        return re.findall(r'guid: ([0-9a-f]{32})',vector(name))
    for key in ['1020','1021']:
        assert guid(table('HomeFeature')[key]['IconPath']) in unlock
    icons = vector('iconPaths').replace('  - ','').splitlines()
    assert set(icons) == {r['IconPath'] for r in table('Totem').values()}
    assert len(icons)==40 and guids('seals') == list(map(guid,icons))
    assert guids('resources') == [guid(table('TowerItem')[str(k)]['IconPath']) for k in (70043,70044)]
    card = source['components']['CommonStatue']
    gear = next(g for g in card['children'][0]['gears'] if g['kind']==7)
    frames = [source['urls'][gear['values'][k]] for k,title in card['controllers'][0]['pages']]
    assert guids('frames') == [guid(source['images'][k]['destination']) for k in frames]
    for field,count in result['bindings'].items():
        if count > 1:
            items = vector(field)
            assert items.count('fileID:') == count and 'fileID: 0}' not in items, field
    effects = {}
    originals = CLIENT/'Library/GameCLI/StatueSource'
    refs = read(originals/'fx-imports.json')
    for item in refs['assets']:
        assert digest(CLIENT / item['destination'])==item['sha256'],item
    for item in read(originals/'fx-source.json'):
        path = 'Assets/Data/Widgets/Statue/Effects/'+item['name']+'.prefab'
        assert guid(path) in page
        effects[item['name']]=digest(CLIENT/path)
    assert len(effects)==14 and len(refs['assets'])==33
    output=dict(source=digest(HERE/'source.json'),page=page_info,row=row_info,targets=sorted(keys-{dynamic}),
                preview=preview_info,tower=tower_info,
                qualityTitleOutlineTierRGBA=colors,towerTemplateHidden=hidden,material=material,
                dynamic=dynamic,images=len(paths),icons=len(icons),frames=frames,effects=effects,
                originalBundles={Path(item['path']).name:item['sha256'] for item in refs['bundles']},
                scope='Static assets, serialized references and metadata only. Dynamic targets require live clicks.')
    (HERE/'coverage.json').write_text(json.dumps(output,indent=2)+'\n',encoding='utf-8')
    print(page_info,row_info,preview_info,tower_info,len(paths),len(icons),len(effects))

if __name__=='__main__':
    main()

