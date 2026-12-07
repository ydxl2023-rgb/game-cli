"""Inspect original equipment-purchase inputs without writing Unity assets."""
from pathlib import Path
import hashlib
import json
import runpy
import re

ROOT = Path(__file__).resolve().parents[3]
HERE = Path(__file__).resolve().parent
ns = runpy.run_path(str(ROOT / 'tools/first-battle/fidelity/exact/decode_ui.py'), run_name='equipment_source_inspection')
for package in (ROOT/'extracted-resources/assets/data/ui/atlas').glob('*/*_fui.bytes'):
    ns['load_package'](package.parent.name)
names = {'GotoBuyEquipmentBubble', 'BuyAnimIcon', 'MoneyFloatCom', 'HeroPowerUpBubble', 'BuyEquipmentBubble', 'CommonEquipment', 'ItemTier'}
components = [ns['component'](row) for rows in ns['ITEMS'].values() for row in rows.values()
              if row['kind'] == 3 and row['name'] in names]
assets = []
coin = next(row for rows in ns['ITEMS'].values() for row in rows.values() if row['name'] == 'big_gold')
assets.append({'url': 'ui://' + coin['package'] + coin['id'],
               'path': 'extracted-resources/fairygui/CommonIcon/big_gold.png',
               'sha256': hashlib.sha256((ROOT/'extracted-resources/fairygui/CommonIcon/big_gold.png').read_bytes()).hexdigest(),
               'sprite': json.loads((ROOT/'extracted-resources/fairygui/CommonIcon/big_gold.json').read_text(encoding='utf8'))['sprite'],
               'usage': 'Dynamic BuyAnimIcon icon from tbglobal.CoinsId70001 → tbitem.Icon, not SmallIcon'})
for component in components:
    for child in component['children']:
        urls = []
        if child.get('source'):
            urls.append('ui://' + child['package'] + child['source'])
        if child.get('loader', {}).get('url'):
            urls.append(child['loader']['url'])
        if child.get('template'):
            urls.append(child['template'])
        for gear in child.get('gears', []):
            if gear.get('kind') == 7:
                urls.extend(v for v in gear.get('values', {}).values() if v)
        for url in urls:
            if url[5:13] not in ns['ITEMS']:
                assets.append({'url': url, 'unresolvedPackage': True})
                continue
            item = ns['ITEMS'][url[5:13]][url[13:]]
            if item['kind'] != 0:
                continue
            package = ns['PACKAGES'][item['package']]['name']
            path = ROOT / 'extracted-resources/fairygui' / package / item['source'].strip('/') / (item['name']+'.png')
            meta = json.loads(path.with_suffix('.json').read_text(encoding='utf8'))
            assets.append({'url': url, 'path': str(path.relative_to(ROOT)), 'sha256': hashlib.sha256(path.read_bytes()).hexdigest(), 'sprite': meta.get('sprite')})
source = {'packages': ns['PACKAGES'], 'components': components, 'assets': assets}
(HERE/'source-ui.json').write_text(json.dumps(source, ensure_ascii=False, indent=2), encoding='utf8')
from PIL import Image
import io
formal = {}
for path in (ROOT/'client/Assets/Data').rglob('*.png'):
    formal.setdefault(hashlib.sha256(path.read_bytes()).hexdigest(), []).append(path)
for asset in assets:
    if 'path' not in asset:
        continue
    path = ROOT/asset['path']
    with Image.open(path) as image:
        padded = Image.new('RGBA', tuple(asset['sprite']['original_size']))
        padded.alpha_composite(image.convert('RGBA'), tuple(asset['sprite']['offset']))
        stream = io.BytesIO()
        padded.save(stream, format='PNG')
    asset['paddedSha256'] = hashlib.sha256(stream.getvalue()).hexdigest()
    asset['formalReuse'] = []
    for candidate in set(formal.get(asset['sha256'], []) + formal.get(asset['paddedSha256'], [])):
        meta = candidate.with_suffix(candidate.suffix+'.meta').read_text(encoding='utf8')
        guid = re.search(r'^guid: (\w+)', meta, re.M).group(1)
        asset['formalReuse'].append({'path': str(candidate.relative_to(ROOT/'client')), 'guid': guid})
(HERE/'resource-inventory.json').write_text(json.dumps(assets, ensure_ascii=False, indent=2), encoding='utf8')
print(json.dumps({'components': [c['name'] for c in components], 'assetCount': len(assets)}, ensure_ascii=False))
