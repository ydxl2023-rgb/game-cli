"""Retain original atlas UVs, surrounding texels, model mounts and component contracts."""
from pathlib import Path
import hashlib
import json
from PIL import Image

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[3]


def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def main():
    atlas = json.loads((HERE / 'atlas.json').read_text(encoding='utf8'))
    original = ROOT / 'extracted-resources/assets/data/ui/atlas/common/common_atlas0.png'
    image = Image.open(original).convert('RGBA')
    for glyph in atlas['glyphs']:
        metadata = json.loads((ROOT / glyph['metadata']).read_text(encoding='utf8'))
        x, y, width, height = metadata['sprite']['rect']
        crop = Image.open(ROOT / glyph['image']).convert('RGBA')
        assert image.crop((x, y, x + width, y + height)).tobytes() == crop.tobytes()
        glyph['originalAtlasRectTopLeft'] = [x, y, width, height]
    atlas['originalAtlas'] = {'path': original.relative_to(ROOT).as_posix(),
                              'sha256': sha(original), 'size': list(image.size)}
    atlas['renderingPolicy'] = 'Use original atlas and original rectangle UVs; preserve bilinear neighboring texels.'
    definitions = json.loads((ROOT / 'client/Assets/Data/Jsons/Excels/FightModelConfig.bytes').read_text(encoding='utf8'))['data']
    original_points = json.loads((HERE / 'model-points.json').read_text(encoding='utf8'))
    heroes = json.loads((ROOT / 'research/config-study/tables/tbhero.json').read_text(encoding='utf8'))
    monsters = json.loads((ROOT / 'research/config-study/tables/tbmonster.json').read_text(encoding='utf8'))
    points = []
    for key in definitions:
        identity = int(key)
        row = next((row for row in heroes if row['ID'] == identity), None)
        field = 'FightModel'
        if row is None:
            row = next(row for row in monsters if row['ID'] == identity)
            field = 'Model'
        model = row[field][0].split('/')[-1]
        record = next(row for row in original_points if row['model'] == model)
        node = next(row for row in record['nodes'] if row['name'] == 'Text')
        points.append({'modelId': identity, 'model': model, 'point': node['rootSpacePosition'],
                       'source': record['source'], 'sourceSha256': record['sha256']})
    dodge_metadata = ROOT / 'extracted-resources/fairygui/CommonBattle/Images/shuzi_shanbi.json'
    dodge = json.loads(dodge_metadata.read_text(encoding='utf8'))
    dodge_path = ROOT / 'extracted-resources/assets/data/ui/atlas/commonbattle/commonbattle_atlas0.png'
    dodge_atlas = Image.open(dodge_path)
    assert dodge['sprite']['atlas_id'] == 'atlas0' and not dodge['sprite']['rotated']
    result = {'font': atlas, 'points': points,
              'modelConfigSha256': sha(ROOT / 'client/Assets/Data/Jsons/Excels/FightModelConfig.bytes'),
              'dodge': {'path': dodge_path.relative_to(ROOT).as_posix(), 'sha256': sha(dodge_path),
                        'atlasSize': list(dodge_atlas.size), 'rect': dodge['sprite']['rect'],
                        'originalSize': dodge['sprite']['original_size'], 'offset': dodge['sprite']['offset'],
                        'metadataSha256': sha(dodge_metadata), 'url': dodge['ui_url']}}
    (HERE / 'native-inputs.json').write_text(json.dumps(result, ensure_ascii=False, indent=2) + '\n', encoding='utf8')
    print(json.dumps({'nativeAtlas': atlas['originalAtlas'], 'models': len(points), 'dodge': result['dodge']}))


if __name__ == '__main__':
    main()
