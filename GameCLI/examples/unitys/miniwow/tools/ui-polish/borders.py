"""Recover original nine-slice data for every restored formal UGUI material."""
import json
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT/'tools/opening'))
from audit_original_ui import package

images = {}
for name in ['common', 'shop', 'forge', 'consumable', 'level']:
    data = package(ROOT/f'extracted-resources/assets/data/ui/atlas/{name}/{name}_fui.bytes', [])
    for image in data['images']:
        if image.get('scale9Grid'):
            x, y, width, height = image['scale9Grid']
            images[image['name']] = [x, image['height']-y-height, image['width']-x-width, y]
rows = {}
for folder in ['shop-ui', 'hospital-ui', 'inn-ui', 'blacksmith-ui', 'recruit']:
    for file in (ROOT/'tools'/folder).glob('*.materials.json'):
        for asset in json.loads(file.read_text(encoding='utf8'))['assets']:
            if asset['id'] in images:
                rows[asset['path']] = dict(path=asset['path'], border=images[asset['id']])
(ROOT/'tools/ui-polish/slice-borders.json').write_text(json.dumps(list(rows.values()), indent=2), encoding='utf8')
