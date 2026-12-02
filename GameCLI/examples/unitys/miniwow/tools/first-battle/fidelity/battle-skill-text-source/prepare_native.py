"""Resolve original SkillName background UVs, hit_2 mounts and source font identity offline."""
from pathlib import Path
import hashlib
import json
from PIL import Image

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[3]
native = json.loads((HERE.parent / 'battle-text-source/native-inputs.json').read_text(encoding='utf8'))
points = json.loads((HERE.parent / 'battle-text-source/model-points.json').read_text(encoding='utf8'))
mounts = []
for row in native['points']:
    model = next(model for model in points if model['model'] == row['model'])
    node = next(node for node in model['nodes'] if node['name'] == 'hit_2')
    mounts.append({'modelId': row['modelId'], 'model': row['model'], 'point': node['rootSpacePosition']})
metadata_path = ROOT / 'extracted-resources/fairygui/CommonBattle/Images/expl_bg_34.json'
metadata = json.loads(metadata_path.read_text(encoding='utf8'))
assert metadata['metadata']['id'] == 'jmcibk34d2'
assert metadata['sprite']['atlas_id'] == 'atlas0' and not metadata['sprite']['rotated']
atlas_path = ROOT / native['dodge']['path']
atlas = Image.open(atlas_path).convert('RGBA')
x, y, width, height = metadata['sprite']['rect']
image = Image.open(metadata_path.with_suffix('.png')).convert('RGBA')
assert image.tobytes() == atlas.crop((x, y, x + width, y + height)).tobytes()
font_source = ROOT / 'extracted-resources/assets/data/fonts/hanyijingkai.ttf'
font_target = ROOT / 'client/Assets/Data/Widgets/Common/Fonts/hanyijingkai.ttf'
assert font_source.read_bytes() == font_target.read_bytes()
output = {'font': {'source': font_source.relative_to(ROOT).as_posix(),
                   'target': font_target.relative_to(ROOT / 'client').as_posix(),
                   'sha256': hashlib.sha256(font_source.read_bytes()).hexdigest()},
          'buffPoints': mounts,
          'skillBackground': {'rect': metadata['sprite']['rect'], 'atlasSize': list(atlas.size),
                              'offset': metadata['sprite']['offset'],
                              'originalSize': metadata['sprite']['original_size'],
                              'metadataSha256': hashlib.sha256(metadata_path.read_bytes()).hexdigest(),
                              'atlasSha256': hashlib.sha256(atlas_path.read_bytes()).hexdigest()},
          'outlineDirections': [[-1, 0], [1, 0], [0, -1], [0, 1]],
          'outlineMode': 'Public default4 cardinal directions; unavailable original engine setting is disclosed.'}
(HERE / 'native-inputs.json').write_text(json.dumps(output, indent=2), encoding='utf8')
print(json.dumps(output))
