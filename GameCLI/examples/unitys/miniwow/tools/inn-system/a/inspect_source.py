"""Decode the original inn presentation inputs without importing Unity assets."""
from pathlib import Path
import hashlib
import json
import runpy

ROOT = Path(__file__).resolve().parents[3]
HERE = Path(__file__).resolve().parent
decoder = runpy.run_path(str(ROOT / 'tools/first-battle/fidelity/exact/decode_ui.py'), run_name='inn_source_inspection')
for package in (ROOT / 'extracted-resources/assets/data/ui/atlas').glob('*/*_fui.bytes'):
    decoder['load_package'](package.parent.name)
names = {'ConsumableShopPage', 'ShopScene', 'ShopHero', 'CdProgressBar', 'MoneyFloatCom', 'ChatCom'}
components = [decoder['component'](row) for rows in decoder['ITEMS'].values() for row in rows.values()
              if row['kind'] == 3 and row['name'] in names]
# GComponent.ConstructFromResource block0 owns the component's anchor pivot.
hero = next(row for rows in decoder['ITEMS'].values() for row in rows.values()
            if row['package'] == '11ubzqaa' and row['name'] == 'ShopHero')
reader = decoder['Reader'](hero['raw'])
assert reader.seek(0, 0)
assert (reader.read('i'), reader.read('i')) == (hero['width'], hero['height'])
if reader.read('B'):
    reader.pos += 16
assert reader.read('B')
pivot = [reader.read('f'), reader.read('f'), bool(reader.read('B'))]
assert pivot[2]
next(component for component in components if component['package'] == hero['package']
     and component['id'] == hero['id'])['pivot'] = pivot

for key in ['nl42i', 'nl42k', 'ob3zo']:
    components.append(decoder['component'](decoder['ITEMS']['11ubzqaa'][key]))
source_paths = [ROOT / 'research/code-study/managed/decompiled/HotUpdate/Zombie' / (name + '.cs') for name in
                ['UIConsumableShopView', 'UIConsumableHero', 'BuildingHeroStateGotoRest',
                 'BuildingHeroStateRestQueue', 'BuildingHeroStateRest', 'BuildingHero', 'UIMoneyFloatCom']]
assets = []
for component in components:
    for child in component['children']:
        urls = []
        if child.get('source'):
            urls.append('ui://' + child['package'] + child['source'])
        if child.get('loader', {}).get('url'):
            urls.append(child['loader']['url'])
        for url in urls:
            item = decoder['ITEMS'][url[5:13]][url[13:]]
            if item['kind'] != 0:
                continue
            package = decoder['PACKAGES'][item['package']]['name']
            path = ROOT / 'extracted-resources/fairygui' / package / item['source'].strip('/') / (item['name'] + '.png')
            if path.exists():
                assets.append({'url': url, 'path': str(path.relative_to(ROOT)),
                               'sha256': hashlib.sha256(path.read_bytes()).hexdigest(), 'name': item['name']})
evidence = {'components': components, 'assets': assets,
            'methods': [{'path': str(path.relative_to(ROOT)), 'sha256': hashlib.sha256(path.read_bytes()).hexdigest()}
                        for path in source_paths]}
(HERE / 'source-ui.json').write_text(json.dumps(evidence, ensure_ascii=False, indent=2), encoding='utf8')
print(json.dumps({'components': [row['name'] for row in components]}, ensure_ascii=False))
