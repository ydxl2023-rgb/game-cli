"""Prepare the original shop art and dependency evidence without changing business data."""
import argparse
from collections import defaultdict
import hashlib
import io
import json
from pathlib import Path
import re
import sys

from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
HERE = Path(__file__).resolve().parent
WORK = ROOT / 'client/Library/GameCLI/ShopMarket/resources'
sys.path.insert(0, str(ROOT / 'tools/opening'))
from audit_original_ui import package
sys.path.insert(0, str(ROOT / 'tools/first-battle/fidelity/exact'))
import decode_ui


def sha(data):
    return hashlib.sha256(data).hexdigest()


def table(name):
    return json.loads((ROOT / 'research/config-study/tables' / ('tb' + name + '.json')).read_bytes())


def pixels(path):
    with Image.open(path) as image:
        return image.size, sha(image.convert('RGBA').tobytes())


def prepare(apply=False):
    WORK.mkdir(parents=True, exist_ok=True)
    decode_ui.ROOT = ROOT
    packages = {}
    for path in sorted((ROOT / 'extracted-resources/assets/data/ui/atlas').glob('*/*_fui.bytes')):
        pid = decode_ui.load_package(path.parent.name)
        packages[pid] = package(path, None)
    items = decode_ui.ITEMS
    images = {(pid, image['id']): image for pid, pkg in packages.items() for image in pkg['images']}
    names = {(pkg['package'], item['name']): (pid, item['id'])
             for pid, pkg in packages.items() for item in items[pid].values()}
    visited = set()
    components = []
    uses = defaultdict(set)
    external = []

    def url(value, consumer):
        if isinstance(value, str) and value.startswith('ui://'):
            if len(value) >= 13 and value[5:13] in items:
                visit((value[5:13], value[13:]), consumer)
            else:
                parts = value[5:].split('/', 1)
                assert len(parts) == 2 and tuple(parts) in names, (consumer, value)
                visit(names[tuple(parts)], consumer)

    def strings(value, consumer):
        if isinstance(value, str):
            url(value, consumer)
        elif isinstance(value, dict):
            for child in value.values():
                strings(child, consumer)
        elif isinstance(value, (list, tuple)):
            for child in value:
                strings(child, consumer)

    def visit(key, consumer):
        pid, identity = key
        assert pid in items and identity in items[pid], (key, consumer)
        row = items[pid][identity]
        uses[key].add(consumer)
        if key in visited:
            return
        visited.add(key)
        if row['kind'] == 3:
            decoded = decode_ui.component(row)
            decoded['rawSha256'] = sha(row['raw'])
            decoded['packageName'] = packages[pid]['package']
            authored = next(component for component in packages[pid]['components'] if component['id'] == identity)
            for child in decoded['children']:
                original_child = next(c for c in authored['children'] if c['id'] == child['id'])
                if 'buttonOverrides' in original_child:
                    child['buttonOverrides'] = original_child['buttonOverrides']
            label = decoded['packageName'] + '/' + row['name']
            reader = decode_ui.Reader(row['raw'])
            reader.strings = row['strings']
            if row['extension'] == 12 and reader.seek(0, 6):
                decoded['button'] = dict(mode=reader.read('B'), sound=reader.s(),
                    volume=reader.read('f'), downEffect=reader.read('B'), downEffectValue=reader.read('f'))
            if row['extension'] == 13 and reader.seek(0, 6):
                decoded['dropdown'] = reader.s()
            # Preserve each original gear block alongside the established semantic decoder.
            # Not all gear types are interpreted by that decoder; raw bytes remain recoverable.
            if reader.seek(0, 2):
                assert reader.read('h') == len(decoded['children'])
                for child in decoded['children']:
                    size = reader.read('H')
                    start = reader.pos
                    if reader.seek(start, 2):
                        assert reader.read('h') == len(child['gears'])
                        for gear in child['gears']:
                            length = reader.read('H')
                            end = reader.pos + length
                            gear['rawHex'] = reader.data[reader.pos:end].hex()
                            reader.pos = end
                    if child['kind'] == 9 and reader.seek(start, 6):
                        extension = reader.read('B')
                        if extension == 11:
                            child['labelOverrides'] = dict(title=reader.s(), icon=reader.s())
                        elif extension == 13:
                            entries = []
                            for _ in range(reader.read('h')):
                                length = reader.read('H')
                                end = reader.pos + length
                                entries.append(dict(title=reader.s(), value=reader.s(), icon=reader.s()))
                                reader.pos = end
                            child['comboOverrides'] = dict(items=entries, title=reader.s(), icon=reader.s())
                    reader.pos = start + size
            components.append(decoded)
            for child in decoded['children']:
                if child['source']:
                    visit((child['package'], child['source']), label + '/' + child['name'])
            strings(decoded, label)
        elif row['kind'] != 0:
            external.append({k: v for k, v in row.items() if k not in ('raw', 'strings')})

    roots = [('Shop', name) for name in ('ShopMainPage', 'MarketShopPage', 'ShopCommonComponent',
        'ShopBuyPage', 'TradeMarketPage', 'TradeMarketLogPage')]
    roots += [('Common', name) for name in ('CommonInfoPage', 'CommonCheckBox', 'CommonItem', 'BagImgCom')]
    for root in roots:
        visit(names[root], 'root:' + '/'.join(root))
    offers = [row for row in table('shop') if row['ShopType']['name'] in ('AuctionHouse', 'Material', 'GoldShop')]
    assert len(offers) == 79
    item_ids = {row['Goods']['Id'] for row in offers}
    item_ids.update(p['Id'] for row in offers for p in row['Price'])
    item_ids.add(table('global')[0]['MaterialShopFreeRefresh']['ItemID'])
    for show in table('shopshow'):
        url(show['Icon'], 'tbshopshow/' + str(show['Id'] if 'Id' in show else show['ID']))
        item_ids.update(show['Resources'])
    item_rows = {row['Id']: row for row in table('item')}
    for identity in sorted(item_ids):
        for field in ('Icon', 'SmallIcon'):
            url(item_rows[identity][field], 'tbitem/' + str(identity) + '/' + field)

    existing = defaultdict(list)
    for path in (ROOT / 'client/Assets/Data/Widgets').rglob('*.png'):
        existing[pixels(path)].append(path)
    imports = []
    for key in sorted(visited):
        if key not in images:
            continue
        pid, identity = key
        image = images[key]
        pkg = packages[pid]['package']
        source = ROOT / 'extracted-resources/fairygui' / pkg / (image['sourcePath'] or '').strip('/')
        source = source / (image['name'] + '.png')
        assert source.is_file(), source
        metadata = json.loads(source.with_suffix('.json').read_bytes())
        raw = source.read_bytes()
        with Image.open(io.BytesIO(raw)) as picture:
            picture = picture.convert('RGBA')
            sprite = metadata.get('sprite')
            if sprite and list(picture.size) != sprite['original_size']:
                canvas = Image.new('RGBA', sprite['original_size'])
                canvas.paste(picture, sprite['offset'])
                picture = canvas
                buffer = io.BytesIO()
                picture.save(buffer, format='PNG')
                raw = buffer.getvalue()
            pixel_key = picture.size, sha(picture.tobytes())
        border = [0, 0, 0, 0]
        if 'scale9Grid' in image:
            x, y, width, height = image['scale9Grid']
            border = [x, image['height'] - y - height, image['width'] - x - width, y]
        candidates = []
        for candidate in existing[pixel_key]:
            meta = candidate.with_suffix(candidate.suffix + '.meta')
            if not meta.is_file():
                continue
            match = re.search(r'spriteBorder: \{x: ([^,]+), y: ([^,]+), z: ([^,]+), w: ([^}]+)\}',
                              meta.read_text(encoding='utf8'))
            if match and [float(v) for v in match.groups()] == border:
                candidates.append(candidate)
        preferred = [p for p in candidates if '/Common/Icons/' in p.as_posix()]
        reuse = sorted(preferred or candidates, key=lambda p: (len(str(p)), str(p)))
        if reuse:
            target = reuse[0]
            action = 'reuse'
        else:
            icon = pkg.endswith('Icon') or 'icon' in image['name'].lower()
            folder = 'Common/Icons' if icon else 'Shop/Resources/Images/' + pkg
            target = ROOT / 'client/Assets/Data/Widgets' / folder / (image['name'] + '.png')
            if target.exists() and pixels(target) != pixel_key:
                target = target.with_stem(target.stem + '_' + identity)
            assert not target.exists() or pixels(target) == pixel_key, target
            action = 'import'
        imports.append(dict(package=pkg, packageId=pid, itemId=identity, name=image['name'],
            sourceAssetId=metadata['id'], parentAssetId=metadata.get('parent_asset_id'),
            source=source.relative_to(ROOT).as_posix(), sourceSha256=sha(source.read_bytes()),
            path=target.relative_to(ROOT / 'client').as_posix(), action=action,
            width=pixel_key[0][0], height=pixel_key[0][1], pixelSha256=pixel_key[1],
            border=border, sprite=metadata.get('sprite'), consumers=sorted(uses[key])))
        if apply and action == 'import':
            target.parent.mkdir(parents=True, exist_ok=True)
            if not target.exists():
                target.write_bytes(raw)
            existing[pixel_key].append(target)
    source = dict(roots=['/'.join(r) for r in roots], packages=decode_ui.PACKAGES,
        decoder='tools/first-battle/fidelity/exact/decode_ui.py',
        decoderSha256=sha(Path(decode_ui.__file__).read_bytes()), components=components,
        externalItems=external, limits='Authored hierarchy/relations/controllers/transitions decoded. '
        'Established decoder interprets gear kinds 0,4,7; all gear blocks preserved as rawHex. '
        'No claim of runtime controller, layout, or animation verification; no business or prefab binding changes.')
    manifest = dict(scope='MW-075 resources only; user requested stop after preparation',
        offers=[r['Id'] for r in offers], itemIds=sorted(item_ids), images=imports,
        sourceEvidence='tools/shop-market-system/resources/source-ui.json')
    destination = HERE / 'resources' if apply else WORK / 'preview'
    destination.mkdir(parents=True, exist_ok=True)
    (destination / 'source-ui.json').write_text(json.dumps(source, ensure_ascii=False, indent=2)+'\n', encoding='utf8')
    (destination / 'manifest.json').write_text(json.dumps(manifest, ensure_ascii=False, indent=2)+'\n', encoding='utf8')
    print(json.dumps(dict(apply=apply, components=len(components), images=len(imports),
        imports=sum(r['action']=='import' for r in imports), reused=sum(r['action']=='reuse' for r in imports),
        externalItems=external), ensure_ascii=False))


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--apply', action='store_true')
    prepare(parser.parse_args().apply)
