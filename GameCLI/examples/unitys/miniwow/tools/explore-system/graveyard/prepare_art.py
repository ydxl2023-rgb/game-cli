"""Prepare exact sanctuary FGUI sprites and layout evidence without writing Unity assets."""
import hashlib
import json
from pathlib import Path
import sys

from PIL import Image

ROOT = Path(__file__).resolve().parents[3]
HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(ROOT / 'tools'))
from fairy_catalog import parse


def main():
    script = ROOT / 'tools/first-battle/fidelity/exact/decode_ui.py'
    source = script.read_text(encoding='utf8').replace('        ITEMS[pid][row["id"]] = row', '''        if kind == 0:
            row["scaleOption"] = r.read("B")
            if row["scaleOption"] == 1:
                row["scale9Grid"] = [r.read("i") for _ in range(4)]
        ITEMS[pid][row["id"]] = row''')
    source = source.replace('            node["gears"] = []', '''            if kind == 9 and r.seek(start, 4):
                node["pageController"] = r.read("h")
                node["instanceControllers"] = [(r.s(), r.s()) for _ in range(r.read("h"))]
                if row["version"] >= 2:
                    node["instanceProperties"] = [dict(target=r.s(), property=r.read("h"), value=r.s())
                                                  for _ in range(r.read("h"))]
            if kind == 9 and source in ITEMS.get(package, {}) and r.seek(start, 6):
                extension = r.read("B")
                if extension == 11:
                    node["instanceLabel"] = dict(title=r.s(), icon=r.s())
                if extension == 12:
                    node["instanceButton"] = dict(title=r.s(), selectedTitle=r.s(), icon=r.s(), selectedIcon=r.s())
            node["gears"] = []''')
    ns = {'__file__': str(script), '__name__': 'sanctuary_original_ui_reader'}
    exec(compile(source, str(script), 'exec'), ns)
    for path in (ROOT / 'extracted-resources/assets/data/ui/atlas').glob('*/*_fui.bytes'):
        ns['load_package'](path.parent.name)
    ns['ROOT'] = HERE / 'recovery'
    graveyard_id = ns['load_package']('graveyard')
    items = ns['ITEMS']
    pending = [row for rows in items.values() for row in rows.values() if row['kind'] == 3
               and row['name'] in {'GraveyardMainPage', 'GraveyardItem', 'GraveyardUpgradePage',
                                  'HeroBehaviorBubble', 'CommonInfoPage', 'BuildingEntranceBubble'}]
    components = []
    urls = set()
    seen = set()
    while pending:
        row = pending.pop(0)
        key = row['package'], row['id']
        if key in seen:
            continue
        seen.add(key)
        component = ns['component'](row)
        components.append(component)
        for child in component['children']:
            candidate = items.get(child['package'], {}).get(child.get('source'))
            if candidate and candidate['kind'] == 3:
                pending.append(candidate)
            elif candidate and candidate['kind'] == 0:
                urls.add('ui://' + candidate['package'] + candidate['id'])
            for url in [child.get('loader', {}).get('url'), child.get('template'),
                        child.get('instanceLabel', {}).get('icon'), child.get('instanceButton', {}).get('icon')]:
                if url and url.startswith('ui://') and url[5:13] in items:
                    candidate = items[url[5:13]][url[13:]]
                    if candidate['kind'] == 3:
                        pending.append(candidate)
                    elif candidate['kind'] == 0:
                        urls.add(url)
            for gear in child.get('gears', []):
                for value in list(gear.get('values', {}).values()) + [gear.get('default')]:
                    if isinstance(value, str) and value.startswith('ui://') and value[5:13] in items:
                        urls.add(value)
    package_dir = HERE / 'recovery/extracted-resources/assets/data/ui/atlas/graveyard'
    package = parse(package_dir / 'graveyard_fui.bytes')
    sprite_rows = {row['item_id']: row for row in package['sprites']}
    atlas = Image.open(package_dir / 'graveyard_atlas0.png')
    output = HERE / 'ui-assets'
    output.mkdir(exist_ok=True)
    assets = []
    for url in sorted(urls):
        item = items[url[5:13]][url[13:]]
        if item['kind'] != 0:
            continue
        if item['package'] == graveyard_id:
            sprite = sprite_rows[item['id']]
            assert not sprite['rotated'], (item['name'], 'rotated packed source requires explicit restoration')
            x, y, width, height = sprite['rect']
            packed = atlas.crop((x, y, x + width, y + height)).convert('RGBA')
            source_path = package_dir / 'graveyard_atlas0.png'
        else:
            name = ns['PACKAGES'][item['package']]['name']
            source_path = ROOT / 'extracted-resources/fairygui' / name / item['source'].strip('/') \
                / (item['name'] + '.png')
            if not source_path.exists():
                raise FileNotFoundError(source_path)
            meta = json.loads(source_path.with_suffix('.json').read_text(encoding='utf8'))
            assert meta['crop_orientation'] == 'upright', source_path
            sprite = meta['sprite']
            packed = Image.open(source_path).convert('RGBA')
        padded = Image.new('RGBA', tuple(sprite['original_size']))
        padded.alpha_composite(packed, tuple(sprite['offset']))
        target = output / (item['name'] + '.png')
        padded.save(target)
        digest = hashlib.sha256(target.read_bytes()).hexdigest()
        candidates = [path for path in (ROOT / 'client/Assets/Data/Widgets').rglob(target.name)
                      if hashlib.sha256(path.read_bytes()).hexdigest() == digest]
        canonical = [path for path in candidates if '/Common/Icons/' in path.as_posix()]
        candidates = canonical + [path for path in candidates if path not in canonical]
        destination = ('Assets/Data/Widgets/Common/Icons/' if item['name'].startswith('common_icon')
                       else 'Assets/Data/Widgets/Graveyard/Resources/') + target.name
        assets.append({'name': item['name'], 'url': url, 'source': str(source_path.relative_to(ROOT)),
                       'sourceSha256': hashlib.sha256(source_path.read_bytes()).hexdigest(),
                       'output': str(target.relative_to(HERE)), 'outputSha256': digest,
                       'size': sprite['original_size'], 'offset': sprite['offset'],
                       'scaleOption': item.get('scaleOption', 0), 'scale9Grid': item.get('scale9Grid'),
                       'destination': destination,
                       'reusePath': candidates[0].relative_to(ROOT / 'client').as_posix() if candidates else None})
    original_scene = json.loads((ROOT / 'tools/main-scene/scene.json').read_text(encoding='utf8'))
    owner = next(row for row in original_scene['nodes'] if row['name'] == 'Graveyard_60005')
    collider = next(row for row in original_scene['nodes']
                    if row['parent'] == owner['id'] and row['name'] == 'Collider')
    volumes = []
    collider_root = ROOT / 'extracted-resources/_unmapped' \
        / 'assets_data_scenes_building_sdc_6c9ebbdb5a4bd3e3c8f4d0cec71c420f/BoxCollider'
    for path in collider_root.glob('*.json'):
        row = json.loads(path.read_text(encoding='utf8'))
        if str(row.get('m_GameObject', {}).get('m_PathID')) == collider['sourceGameObjectId']:
            volumes.append({'source': str(path.relative_to(ROOT)),
                            'sha256': hashlib.sha256(path.read_bytes()).hexdigest(),
                            'center': row['m_Center'], 'size': row['m_Size']})
    assert len(volumes) == 1, volumes
    result = {'packages': ns['PACKAGES'], 'components': components, 'assets': assets,
              'entranceVolume': volumes[0], 'units': 1.5,
              'mechanism': 'Existing FGUI reader, original atlas rectangles/padding/scale9; no Unity writes'}
    (HERE / 'ui-source.json').write_text(json.dumps(result, ensure_ascii=False, indent=2), encoding='utf8')
    print(json.dumps({'components': len(components), 'assets': len(assets), 'source': str(HERE / 'ui-source.json')}))


if __name__ == '__main__':
    main()
