"""Resolve original normal-formula sprites and their exact FGUI trim geometry."""
import argparse
import hashlib
import json
from pathlib import Path

from PIL import Image


parser = argparse.ArgumentParser()
parser.add_argument('--source-root', required=True)
args = parser.parse_args()
source_root = Path(args.source_root).resolve()
output = Path(__file__).resolve().parent
tables = source_root / 'research/config-study/tables'
levels = json.loads((tables / 'tbbuildinglevel.json').read_text(encoding='utf8'))
items = {row['Id']: row for row in json.loads((tables / 'tbitem.json').read_text(encoding='utf8'))}
formula_ids = sorted({identity for row in levels if row['ID'] // 1000 in (60002, 60003, 60016)
                      for identity in row['Effect']['NormalFormula']})
rows = []
for identity in formula_ids:
    item = items[identity]
    package, resource = item['Icon'].removeprefix('ui://').split('/')
    matches = list((source_root / 'extracted-resources/fairygui' / package).rglob(resource + '.json'))
    if len(matches) != 1:
        raise ValueError(f'Formula {identity} must resolve to one actual package item: {matches}')
    metadata_path = matches[0]
    metadata = json.loads(metadata_path.read_text(encoding='utf8'))
    image_path = metadata_path.with_suffix('.png')
    sprite = metadata['sprite']
    if metadata['status'] != 'exported' or metadata.get('crop_orientation') != 'upright':
        raise ValueError(f'Formula {identity} has no verified upright original sprite')
    with Image.open(image_path) as image:
        packed = list(image.size)
    expected = sprite['rect'][2:]
    if packed != expected:
        raise ValueError(f'Formula {identity} packed dimensions differ: {packed} != {expected}')
    target = 'Assets/Data/Widgets/Common/Icons/' + image_path.name
    current = source_root / 'client' / target
    digest = hashlib.sha256(image_path.read_bytes()).hexdigest()
    rows.append(dict(id=identity, iconSource=item['Icon'], source=str(image_path),
                     metadataSource=str(metadata_path), metadataSHA256=hashlib.sha256(metadata_path.read_bytes()).hexdigest(),
                     destination=target, sha256=digest, assetId=metadata['id'], sourceId=metadata['source_id'],
                     parentAssetId=metadata['parent_asset_id'], atlasAssetId=metadata['atlas_texture_asset_id'],
                     packageId=metadata['package_id'], itemId=metadata['metadata']['id'], uiURL=metadata['ui_url'],
                     originalSize=sprite['original_size'], offset=sprite['offset'], packedSize=packed,
                     existingIdentical=current.exists() and hashlib.sha256(current.read_bytes()).hexdigest() == digest,
                     configuration=dict(ID=identity, IconPath=target,
                                        OriginalWidth=sprite['original_size'][0],
                                        OriginalHeight=sprite['original_size'][1],
                                        OffsetX=sprite['offset'][0], OffsetY=sprite['offset'][1],
                                        PackedWidth=packed[0], PackedHeight=packed[1])))
request = dict(schemaVersion=1, source='tbbuildinglevel.ForgeEffect.NormalFormula -> tbitem.Icon -> FGUI item/sprite',
               buildings=[60002, 60003, 60016], count=len(rows), assets=rows)
output.mkdir(parents=True, exist_ok=True)
(output / 'formula-asset-request.json').write_text(json.dumps(request, ensure_ascii=False, indent=2), encoding='utf8')
print(json.dumps(dict(formulas=len(rows), existingIdentical=sum(row['existingIdentical'] for row in rows),
                      request=str(output / 'formula-asset-request.json'))))
