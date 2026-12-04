"""Pack original BattleFont crops without resizing or changing RGBA samples.

This only prepares reviewable offline inputs. It does not edit Unity Assets.
Metrics follow UIPackage.LoadFont's non-TTF branch; source references are retained
next to this script and explicitly are public reader contracts, not the recovered
original FairyGUI version.
"""
from pathlib import Path
import hashlib
import json

from PIL import Image


HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[3]


def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def main():
    source_path = HERE / 'source.json'
    source = json.loads(source_path.read_text(encoding='utf8'))
    font = next(row for row in source['fonts'] if row['name'] == 'BattleFont')
    assert not font['ttf'] and font['canTint'] and font['resizable']
    atlas = Image.new('RGBA', (256, 256))
    glyphs = []
    for index, glyph in enumerate(font['glyphs']):
        image_path = ROOT / 'extracted-resources/fairygui/Common/ArtFont' / (glyph['imageName'] + '.png')
        metadata_path = image_path.with_suffix('.json')
        metadata = json.loads(metadata_path.read_text(encoding='utf8'))
        assert metadata['metadata']['id'] == glyph['image']
        assert metadata['crop_orientation'] == 'upright'
        original_width, original_height = metadata['sprite']['original_size']
        assert [original_width, original_height] == glyph['originalSize']
        crop = Image.open(image_path).convert('RGBA')
        assert crop.size == tuple(metadata['sprite']['rect'][2:])
        assert max(crop.size) <= 44
        x = index % 5 * 48 + 2
        y = index // 5 * 48 + 2
        # Omitting the mask is intentional: alpha-compositing corrupts edge RGBA.
        atlas.paste(crop, (x, y))
        offset_x, offset_y = metadata['sprite']['offset']
        advance = glyph['advance'] or font['defaultAdvance'] or glyph['x'] + original_width
        line_height = max(font['size'], original_height if glyph['y'] < 0 else glyph['y'] + original_height)
        glyphs.append({
            'character': glyph['character'], 'text': glyph['text'],
            'atlasRectTopLeft': [x, y, crop.width, crop.height],
            'x': glyph['x'] + offset_x, 'y': glyph['y'] + offset_y,
            'width': crop.width, 'height': crop.height,
            'advance': advance, 'lineHeight': line_height,
            'image': image_path.relative_to(ROOT).as_posix(), 'imageSha256': sha(image_path),
            'metadata': metadata_path.relative_to(ROOT).as_posix(), 'metadataSha256': sha(metadata_path),
        })
    output_path = HERE / 'BattleFont.atlas.png'
    atlas.save(output_path)
    decoded = Image.open(output_path).convert('RGBA')
    for glyph in glyphs:
        x, y, width, height = glyph['atlasRectTopLeft']
        original = Image.open(ROOT / glyph['image']).convert('RGBA')
        assert decoded.crop((x, y, x + width, y + height)).tobytes() == original.tobytes()
    # Unity Mathf.RoundToInt uses nearest-even at an exact half, as Python round.
    normal_width = sum(round(next(g['advance'] for g in glyphs if g['text'] == ch) * 30 / font['size']) for ch in '-888') - 3 * 4 + 4
    assert normal_width == 84
    record = {
        'status': 'offline-input-only; not a Unity rendering acceptance',
        'sourceSha256': sha(source_path), 'fontBufferSha256': font['sha256'],
        'atlas': output_path.name, 'atlasSha256': sha(output_path), 'atlasSize': list(atlas.size),
        'fontSize': font['size'], 'canTint': font['canTint'], 'resizable': font['resizable'],
        'coordinateConvention': 'atlas rectangle and glyph offsets have top-left origin; convert V for Unity',
        'glyphs': glyphs,
        'verification': {'rgbaExactCrops': len(glyphs), 'sourceNormalMinus888Width': normal_width,
                         'sourceNormalLineHeightWithGutters': round(36 * 30 / 36) + 4},
        'limits': ['Public reader contract is not recovered original engine version.',
                   'No native Unity import, glyph mesh, transition or runtime acceptance in this step.'],
    }
    (HERE / 'atlas.json').write_text(json.dumps(record, ensure_ascii=False, indent=2) + '\n', encoding='utf8')
    print(json.dumps({'atlasSha256': record['atlasSha256'], 'verification': record['verification']}))


if __name__ == '__main__':
    main()
