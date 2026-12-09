"""Preserve original BossHpCom/Bar artwork with its native trim offsets and provenance."""
from pathlib import Path
import hashlib
import json
from PIL import Image

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[3]
original = json.loads((HERE / 'native-health-components.json').read_text(encoding='utf8'))
components = [row for row in original['components'] if row['name'] in ('BossHpCom', 'BossHpBar')]
names = sorted({child['sourceName'] for component in components for child in component['children'] if child['kind'] == 0})
folder = HERE / 'boss-assets'
folder.mkdir(exist_ok=True)
records = []
for name in names:
    source = ROOT / 'extracted-resources/fairygui/GroupBattle/Imgs' / (name + '.png')
    metadata = source.with_suffix('.json')
    item = json.loads(metadata.read_text(encoding='utf8'))
    sprite = item['sprite']
    size = tuple(sprite.get('original_size', [item['metadata']['width'], item['metadata']['height']]))
    offset = tuple(sprite.get('offset', [0, 0]))
    crop = Image.open(source).convert('RGBA')
    assert 0 <= offset[0] and 0 <= offset[1]
    assert offset[0] + crop.width <= size[0] and offset[1] + crop.height <= size[1]
    padded = Image.new('RGBA', size, (0, 0, 0, 0))
    padded.alpha_composite(crop, offset)
    destination = folder / (name + '.png')
    padded.save(destination)
    records.append({'name': name, 'source': source.relative_to(ROOT).as_posix(),
                    'sourceSha256': hashlib.sha256(source.read_bytes()).hexdigest(),
                    'metadataSha256': hashlib.sha256(metadata.read_bytes()).hexdigest(),
                    'sprite': sprite, 'uiUrl': item['ui_url'],
                    'paddedSha256': hashlib.sha256(destination.read_bytes()).hexdigest()})
(HERE / 'boss-assets.json').write_text(json.dumps(records, indent=2), encoding='utf8')
print(json.dumps({'originalImages': len(records), 'output': str(folder)}))
