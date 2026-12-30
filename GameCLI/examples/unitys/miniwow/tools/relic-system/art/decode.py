"""Decode supplied Relic FGUI controls and dependency URLs with the project readers."""
import csv
import hashlib
import json
import sys
import tempfile
from pathlib import Path

import UnityPy

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
sys.path.insert(0, str(ROOT / 'tools/first-battle/fidelity/exact'))
import decode_ui as ui
from fairy_catalog import Reader, parse
from opening.audit_original_ui import package

ATLAS = Path('extracted-resources/assets/data/ui/atlas')
WIDGETS = Path('Assets/Data/Widgets')
DEST = WIDGETS / 'Relic/Images'
COMMON = WIDGETS / 'Common/Icons'


def sha(p):
    return hashlib.sha256(p.read_bytes()).hexdigest()


def controller_value(b, kind):
    if kind == 1:
        return [b.read('i'), b.read('i')]
    if kind == 2:
        return dict(width=b.read('i'), height=b.read('i'), scaleX=b.read('f'), scaleY=b.read('f'))
    if kind == 3:
        return dict(alpha=b.read('f'), rotation=b.read('f'), gray=bool(b.read('B')), touchable=bool(b.read('B')))
    if kind == 6:
        return b.s()
    if kind == 9:
        return b.read('i')
    raise ValueError(kind)


def controllers(b, child, start, version):
    # Extend the HUD reader using the same instance and gear blocks as building-system and formation-design.
    if child['kind'] == 9 and b.seek(start, 4):
        child['pageController'] = b.read('h')
        child['instanceControllers'] = [(b.s(), b.s()) for _ in range(b.read('h'))]
        if version >= 2:
            child['instanceProperties'] = [dict(target=b.s(), property=b.read('h'), value=b.s())
                                           for _ in range(b.read('h'))]
    if not b.seek(start, 2):
        return
    assert b.read('h') == len(child['gears'])
    for gear in child['gears']:
        size = b.read('H')
        end = b.pos + size
        kind = b.read('B')
        assert kind == gear['kind'] and b.read('h') == gear['controller']
        if kind == 8:
            gear['pages'] = [b.s() for _ in range(b.read('h'))]
            gear['condition'] = b.read('B')
        elif kind in (1, 2, 3, 6, 9):
            gear['values'] = {}
            for _ in range(b.read('h')):
                page = b.s()
                if page is not None:
                    gear['values'][page] = controller_value(b, kind)
            gear['default'] = controller_value(b, kind) if b.read('B') else None
        assert b.pos <= end, (child['name'], kind)
        b.pos = end


def layout(row):
    c = ui.component(row)
    b = Reader(row['raw'])
    b.strings = row['strings']
    if b.seek(0, 0):
        b.pos += 8
        if b.read('B'):
            b.pos += 16
        if b.read('B'):
            c['pivot'] = [b.read('f'), b.read('f'), bool(b.read('B'))]
    if b.seek(0, 2):
        assert b.read('h') == len(c['children'])
        for child in c['children']:
            n = b.read('H')
            start = b.pos
            controllers(b, child, start, row['version'])
            if child['kind'] == 9 and b.seek(start, 6):
                t = b.read('B')
                if t in (11, 12):
                    child['override'] = [b.s() for _ in range(4 if t == 12 else 2)]
            b.pos = start + n
    return c


def controls(pid):
    components, urls, unresolved = {}, {}, set()
    needed = set()
    queue = [(pid, i) for i, r in ui.ITEMS[pid].items() if r['kind'] in (0, 3)]
    for p, pkg in ui.PACKAGES.items():
        if pkg['name'] == 'Common':
            queue.extend((p, i) for i, row in ui.ITEMS[p].items()
                         if row['name'] in ('TipsBar', 'TipsBarCom', 'CommonInfoPage', 'CommonItemBubble', 'common_title_25_1'))
    seen = set()

    def link(url):
        if url and url.startswith('ui://'):
            queue.append((url[5:13], url[13:]))

    while queue:
        p, i = queue.pop()
        if (p, i) in seen:
            continue
        seen.add((p, i))
        row = ui.ITEMS.get(p, {}).get(i)
        if not row:
            unresolved.add('ui://' + p + i)
            continue
        name = row['name']
        urls['ui://' + p + i] = name
        if row['kind'] == 0:
            needed.add((p, i))
        if row['kind'] != 3:
            continue
        assert name not in components, name
        c = components[name] = layout(row)
        for node in c['children']:
            if node['source']:
                queue.append((node['package'], node['source']))
            link(node.get('loader', {}).get('url'))
            link(node.get('template'))
            for v in node.get('override', []):
                link(v)
            for prop in node.get('instanceProperties', []):
                link(prop['value'])
            for item in node.get('listItems', []):
                for v in item.values():
                    link(v)
            for gear in node['gears']:
                if gear['kind'] == 7:
                    for v in [gear['default'], *gear['values'].values()]:
                        link(v)
    return components, urls, needed, sorted(unresolved)


def export_images(result, needed, pid, temp, textures, backgrounds):
    from PIL import Image, ImageChops
    images = result['images']

    def write(name, image, pkg, **info):
        assert name not in images, name
        dest = DEST / (name + '.png')
        existing = ROOT / 'client' / COMMON / dest.name
        if pkg != 'relic' and existing.is_file() and Image.open(existing).size == image.size:
            shared = Image.open(existing).convert('RGBA')
            if ImageChops.difference(shared.convert('RGBa'), image.convert('RGBa')).getbbox(alpha_only=False):
                raise ValueError('Shared image differs from source ' + name)
            dest = COMMON / dest.name
        path = ROOT / 'client' / dest
        if not path.exists():
            path.parent.mkdir(parents=True, exist_ok=True)
            image.save(path)
        elif dest.parent != COMMON:
            assert Image.open(path).convert('RGBA').tobytes() == image.convert('RGBA').tobytes(), path
        images[name] = dict(package=pkg, destination=dest.as_posix(), sha256=sha(path),
                            width=image.width, height=image.height, **info)

    for key, image in backgrounds.items():
        write(key, image, 'relic', border=[0]*4)

    icons = set(result['icons'].values()) | set(result['smallIcons'].values())
    for p, rows in ui.ITEMS.items():
        key = ui.PACKAGES[p]['name'].lower()
        if key in ('commonicon', 'equipmenticon'):
            for i, row in rows.items():
                if row['kind'] == 0 and row['name'] in icons:
                    needed.add((p, i))
                    result['urls']['ui://' + p + i] = row['name']
        ids = {i for pp, i in needed if pp == p}
        if not ids:
            continue
        path = (temp if p == pid else ROOT) / ATLAS / key / (key + '_fui.bytes')
        sprites = {s['item_id']: s for s in parse(path)['sprites']}
        for item in package(path, [])['images']:
            if item['id'] not in ids:
                continue
            sprite = sprites[item['id']]
            atlas = key + '_' + Path(rows[sprite['atlas_id']]['file']).stem
            if atlas not in textures:
                textures[atlas] = Image.open(path.parent / (atlas + '.png'))
            x, y, w, h = sprite['rect']
            crop = textures[atlas].crop((x, y, x+w, y+h)).convert('RGBA')
            if sprite['rotated']:
                crop = crop.transpose(Image.Transpose.ROTATE_90)
            image = Image.new('RGBA', tuple(sprite['original_size']))
            image.paste(crop, tuple(sprite['offset']))
            border = [0] * 4
            if 'scale9Grid' in item:
                x, y, w, h = item['scale9Grid']
                border = [x, item['height']-y-h, item['width']-x-w, y]
            write(item['name'], image, key, border=border, atlas=atlas, **sprite)
    assert icons.issubset(images), icons - images.keys()
    assert len(images) == len(needed) + len(backgrounds)
    print('images', len(images), 'reused', sum('/Common/' in r['destination'] for r in images.values()))


def media():
    from io import BytesIO

    def store(path, data):
        dest = ROOT / 'client' / path
        dest.parent.mkdir(parents=True, exist_ok=True)
        if dest.exists():
            assert dest.read_bytes() == data, dest
        else:
            dest.write_bytes(data)
        return dict(destination=path.as_posix(), sha256=sha(dest))

    path = next((ROOT / 'extracted-resources/videos').glob('relicDrawVideo_*.mp4'))
    assert sha(path) == '5d7c5c05c82644a9ff4d951019f60e343387b7288902c1c2299ebb372caa73bb'
    video = store(DEST.parent / 'relicDrawVideo.mp4', path.read_bytes())
    video['source'] = path.relative_to(ROOT).as_posix()
    key = 'e_ui_chouka_cangpin_1'
    path = next((ROOT / 'client/Library/GameCLI/Continuous/cache106').glob('assets_data_spines_' + key + '_*.bundle'))
    assert hashlib.md5(path.read_bytes()).hexdigest() == path.stem.rsplit('_', 1)[1]
    spine = dict(file=path.name, sha256=sha(path), objects={})
    for obj in UnityPy.load(str(path)).objects:
        if obj.type.name == 'MonoBehaviour' and obj.peek_name() == key + '_SkeletonData':
            tree = obj.read_typetree()
            spine['scale'] = tree['scale']
            spine['additive'] = bool(tree['blendModeMaterials']['applyAdditiveMaterial'])
            continue
        if obj.type.name == 'Texture2D':
            png = BytesIO()
            obj.read().image.save(png, format='PNG')
            data = png.getvalue()
            filename = key + '.png'
        elif obj.type.name == 'TextAsset':
            data = obj.read().m_Script.encode('utf8', 'surrogateescape')
            filename = obj.peek_name() + ('.bytes' if obj.peek_name().endswith('.skel') else '.txt')
            if filename.endswith('.bytes'):
                assert b'4.2.36' in data and b'\x03in' in data and b'\x05idle' in data
        else:
            continue
        record = store(DEST.parent / 'Spine' / key / filename, data)
        record['pathId'] = obj.path_id
        spine['objects'][filename] = record
    assert len(spine['objects']) == 3 and spine['scale'] > 0
    return dict(video=video, spine=spine)


def decode(temp):
    atlas = temp / ATLAS / 'relic'
    atlas.mkdir(parents=True)
    backgrounds, bundles, textures = {}, {}, {}
    with (HERE.parent / 'cache.csv').open(encoding='utf-8-sig') as f:
        for row in csv.DictReader(f):
            name = row['manifest_entry']
            if not name.startswith(('assets_data_ui_atlas_relic.', 'assets_data_ui_background_relic_')):
                continue
            path = ROOT / row['local_paths'].split('|')[0]
            assert path.stat().st_size == int(row['bytes'])
            assert hashlib.md5(path.read_bytes()).hexdigest() == path.stem.rsplit('_', 1)[1]
            bundle = bundles[name] = dict(file=path.name, sha256=sha(path), objects={})
            for obj in UnityPy.load(str(path)).objects:
                if obj.type.name not in ('TextAsset', 'Texture2D'):
                    continue
                key = obj.peek_name().lower()
                bundle['objects'][key] = obj.path_id
                if obj.type.name == 'TextAsset':
                    (atlas / (key + '.bytes')).write_bytes(obj.read().m_Script.encode('utf8', 'surrogateescape'))
                elif name.startswith('assets_data_ui_background'):
                    backgrounds[key] = obj.read().image
                else:
                    textures[key] = obj.read().image

    ui.ROOT = temp
    pid = ui.load_package('relic')
    ui.ROOT = ROOT
    for path in sorted((ROOT / ATLAS).glob('*/*_fui.bytes')):
        ui.load_package(path.parent.name)
    components, urls, needed, unresolved = controls(pid)
    print('controls', len(components), 'unresolved', unresolved)
    assert not unresolved
    print('textures', list(textures), 'backgrounds', list(backgrounds), 'images', len(needed))
    with (HERE.parent / 'icons.csv').open(encoding='utf-8-sig') as f:
        icons = {}
        for row in csv.DictReader(f):
            icons[row['id']] = Path(row['local_png']).stem
            if row['fragment_id']:
                icons[row['fragment_id']] = icons[row['id']]
    items = json.loads((ROOT / 'research/config-study/tables/tbitem.json').read_text(encoding='utf-8-sig'))
    small = {}
    for item in items:
        key = str(item['Id'])
        if key in ('190006', '190007', '190008', '70001', '70008'):
            icons[key] = item['Icon'].split('/')[-1]
        if key in icons and item['Id'] >= 70000 and item.get('SmallIcon') and item['SmallIcon'].startswith('ui://CommonIcon/'):
            small[key] = item['SmallIcon'].split('/')[-1]
    result = dict(packages=ui.PACKAGES, bundle=bundles, components=components, urls=urls,
                  images={}, icons=icons, smallIcons=small, unresolved=unresolved)
    export_images(result, needed, pid, temp, textures, backgrounds)
    result['media'] = media()
    (HERE / 'source.json').write_text(json.dumps(result, ensure_ascii=False, indent=1) + '\n', encoding='utf-8')


if __name__ == '__main__':
    with tempfile.TemporaryDirectory(dir=HERE) as tmp:
        decode(Path(tmp))
