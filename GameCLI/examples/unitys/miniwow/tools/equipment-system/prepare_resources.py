"""Stage MW-077 source resources without importing or implementing the Unity system.

Reuses the established FairyGUI decoders. Binary output stays in Library; manifests
retain original identities, hashes, trim rectangles and proposed native import paths.
"""
from collections import defaultdict
import csv
import hashlib
import io
import json
from pathlib import Path
import re
import sys

from PIL import Image

ROOT = Path(__file__).resolve().parents[2]
HERE = Path(__file__).resolve().parent
REPORT = HERE / 'resources'
WORK = ROOT / 'client/Library/GameCLI/EquipmentSystem/resources'
sys.path.insert(0, str(ROOT / 'tools/opening'))
from audit_original_ui import package
sys.path.insert(0, str(ROOT / 'tools/first-battle/fidelity/exact'))
import decode_ui


def sha(data):
    return hashlib.sha256(data).hexdigest()


def file_record(path):
    return dict(path=path.relative_to(ROOT).as_posix(), sha256=sha(path.read_bytes()), bytes=path.stat().st_size)


def save(path, value):
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(json.dumps(value, ensure_ascii=False, indent=2) + '\n', encoding='utf8')


def table(name):
    return json.loads((ROOT / 'research/config-study/tables' / ('tb' + name + '.json')).read_bytes())


def pixel_key(path):
    with Image.open(path) as picture:
        return picture.size, sha(picture.convert('RGBA').tobytes())


def main():
    REPORT.mkdir(parents=True, exist_ok=True)
    WORK.mkdir(parents=True, exist_ok=True)
    decode_ui.ROOT = ROOT
    packages = {}
    for path in sorted((ROOT / 'extracted-resources/assets/data/ui/atlas').glob('*/*_fui.bytes')):
        pid = decode_ui.load_package(path.parent.name)
        packages[pid] = package(path, None)
    items = decode_ui.ITEMS
    images = {(pid, image['id']): image for pid, pkg in packages.items() for image in pkg['images']}
    names = {(pkg['package'], row['name']): (pid, row['id'])
             for pid, pkg in packages.items() for row in items[pid].values()}
    visited = set()
    uses = defaultdict(set)
    components = []
    external = []

    def url(value, consumer):
        if not isinstance(value, str) or not value.startswith('ui://'):
            return
        if value[5:13] in items:
            visit((value[5:13], value[13:]), consumer)
        else:
            parts = tuple(value[5:].split('/', 1))
            assert parts in names, (consumer, value)
            visit(names[parts], consumer)

    def strings(value, consumer):
        if isinstance(value, str):
            url(value, consumer)
        elif isinstance(value, dict):
            for child in value.values():
                strings(child, consumer)
        elif isinstance(value, (tuple, list)):
            for child in value:
                strings(child, consumer)

    def visit(key, consumer):
        pid, identity = key
        assert pid in items and identity in items[pid], (key, consumer)
        uses[key].add(consumer)
        if key in visited:
            return
        visited.add(key)
        row = items[pid][identity]
        if row['kind'] != 3:
            if row['kind'] != 0:
                external.append({k: v for k, v in row.items() if k not in ('raw', 'strings')})
            return
        decoded = decode_ui.component(row)
        decoded['packageName'] = packages[pid]['package']
        label = decoded['packageName'] + '/' + row['name']
        raw_path = WORK / 'components' / decoded['packageName'] / (identity + '.bin')
        raw_path.parent.mkdir(parents=True, exist_ok=True)
        raw_path.write_bytes(row['raw'])
        decoded['raw'] = file_record(raw_path)
        # Retain the original string table for every uninterpreted controller/gear block.
        string_path = raw_path.parent / 'strings.json'
        if not string_path.exists():
            save(string_path, row['strings'])
        authored = next(c for c in packages[pid]['components'] if c['id'] == identity)
        for child in decoded['children']:
            original = next(c for c in authored['children'] if c['id'] == child['id'])
            if 'buttonOverrides' in original:
                child['buttonOverrides'] = original['buttonOverrides']
        reader = decode_ui.Reader(row['raw'])
        reader.strings = row['strings']
        if row['extension'] == 12 and reader.seek(0, 6):
            decoded['button'] = dict(mode=reader.read('B'), sound=reader.s(), volume=reader.read('f'),
                                     downEffect=reader.read('B'), downEffectValue=reader.read('f'))
        if row['extension'] == 13 and reader.seek(0, 6):
            decoded['dropdown'] = reader.s()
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

    roots = [key for key in names if key[0] == 'Forge' and items[names[key][0]][names[key][1]]['kind'] == 3]
    roots += [('Hero', 'HeroDetailEquipmentCom'), ('Hero', 'EquipmentStrengthDetailPage'),
              ('Shop', 'TradeMarketPage'), ('Shop', 'TradeMarketLogPage'), ('Shop', 'ShopBuyPage'),
              ('Common', 'CommonCheckBox'), ('Common', 'CommonInfoPage'),
              ('Building', 'BuyAnimIcon'), ('Building', 'MoneyFloatCom'), ('Building', 'BuyEquipmentBubble'),
              ('Building', 'GotoBuyEquipmentBubble')]
    for key in roots:
        visit(names[key], 'root:' + '/'.join(key))

    equipment = table('heroequip')
    enhancement = table('equipmentenhancelevel')
    assert len(equipment) == 196 and len(enhancement) == 259
    item_ids = {r['ID'] for r in equipment}
    costs = set()
    for rows, fields in [(equipment, ['FormulaCost', 'EquipmentDisassembly']),
                         (enhancement, ['UpgradeNeed', 'EquipmentDisassembly'])]:
        for row in rows:
            for field in fields:
                item_ids.update(x['Id'] for x in row[field])
                if field != 'EquipmentDisassembly':
                    costs.update(x['Id'] for x in row[field])
    assert len(costs) == 107
    item_ids.add(table('global')[0]['DiamondId'])
    item_rows = {r['Id']: r for r in table('item')}
    routes = []
    for row in equipment:
        url(row['Icon'], 'tbheroequip/' + str(row['ID']) + '/Icon')
        routes.append(dict(id=row['ID'], type=row['EquipmentType'], tier=row['Tier'], quality=row['Quality'],
                           equipmentIcon=row['Icon'], itemIcon=item_rows[row['ID']]['Icon'],
                           formulaKind=row['ShowType']['name']))
    for identity in sorted(item_ids):
        for field in ['Icon', 'SmallIcon']:
            url(item_rows[identity][field], 'tbitem/' + str(identity) + '/' + field)
    buildings = [r for r in table('building') if r['ID'] in [60002, 60003, 60016]]
    for row in buildings:
        url(row['NPCIcon'], 'tbbuilding/' + str(row['ID']) + '/NPCIcon')

    existing = defaultdict(list)
    for path in (ROOT / 'client/Assets/Data/Widgets').rglob('*.png'):
        existing[pixel_key(path)].append(path)
    imports = []
    for key in sorted(visited):
        if key not in images:
            continue
        pid, identity = key
        image = images[key]
        pkg = packages[pid]['package']
        source = ROOT / 'extracted-resources/fairygui' / pkg / (image['sourcePath'] or '').strip('/') / (image['name'] + '.png')
        assert source.is_file(), source
        metadata_path = source.with_suffix('.json')
        metadata = json.loads(metadata_path.read_bytes())
        raw = source.read_bytes()
        with Image.open(io.BytesIO(raw)) as picture:
            picture = picture.convert('RGBA')
            sprite = metadata.get('sprite')
            if sprite and list(picture.size) != sprite['original_size']:
                assert not sprite['rotated'], source
                canvas = Image.new('RGBA', sprite['original_size'])
                canvas.paste(picture, sprite['offset'])
                picture = canvas
                buffer = io.BytesIO()
                picture.save(buffer, format='PNG')
                raw = buffer.getvalue()
            pixels = picture.size, sha(picture.tobytes())
        border = [0, 0, 0, 0]
        if 'scale9Grid' in image:
            x, y, width, height = image['scale9Grid']
            border = [x, image['height'] - y - height, image['width'] - x - width, y]
        candidates = []
        for candidate in existing[pixels]:
            meta = candidate.with_suffix(candidate.suffix + '.meta')
            if not meta.exists():
                continue
            content = meta.read_text(encoding='utf8')
            match = re.search(r'spriteBorder: \{x: ([^,]+), y: ([^,]+), z: ([^,]+), w: ([^}]+)\}', content)
            if match and [float(v) for v in match.groups()] == border and 'textureType: 8' in content:
                candidates.append(candidate)
        preferred = [p for p in candidates if '/Common/Icons/' in p.as_posix()]
        reuse = sorted(preferred or candidates, key=lambda p: (len(str(p)), str(p)))
        icon = pkg.endswith('Icon') or 'icon' in image['name'].lower()
        folder = 'Common/Icons' if icon else 'Blacksmith/Resources/Images/' + pkg
        destination = 'Assets/Data/Widgets/' + folder + '/' + image['name'] + '.png'
        if reuse:
            destination = reuse[0].relative_to(ROOT / 'client').as_posix()
            staged = reuse[0]
            action = 'reuse'
            meta_path = staged.with_suffix(staged.suffix + '.meta')
            guid = re.search(r'^guid: (\w+)', meta_path.read_text(), re.M).group(1)
        else:
            target = ROOT / 'client' / destination
            if target.exists() and pixel_key(target) != pixels:
                destination = str(Path(destination).with_stem(image['name'] + '_' + identity)).replace('\\', '/')
            staged = WORK / 'staging/client' / destination
            staged.parent.mkdir(parents=True, exist_ok=True)
            staged.write_bytes(raw)
            action = 'staged-not-imported'
            guid = None
        imports.append(dict(package=pkg, packageId=pid, itemId=identity, name=image['name'],
            sourceAssetId=metadata['id'], sourceId=metadata.get('source_id'), parentAssetId=metadata.get('parent_asset_id'),
            source=file_record(source), metadata=file_record(metadata_path), prepared=file_record(staged),
            destination=destination, action=action, guid=guid, width=pixels[0][0], height=pixels[0][1],
            pixelSha256=pixels[1], border=border, sprite=metadata.get('sprite'), consumers=sorted(uses[key])))

    # Keep data source evidence immutable; no formal Excel or generated configuration is changed.
    source_tables = ['heroequip', 'equipmentenhancelevel', 'equipmentaffixlib', 'equipmentaffixpack',
                     'attribute', 'totalattribute', 'building', 'buildinglevel', 'global', 'featureunlock',
                     'item', 'task', 'chaptertask', 'shop']
    tables = [dict(**file_record(ROOT / 'research/config-study/tables' / ('tb' + name + '.json')),
                   rows=len(table(name))) for name in source_tables]
    csvs = [file_record(ROOT / 'tools/development-tasks' / ('equipment-' + name + '.csv'))
            for name in ['source-catalog', 'attribute-source', 'material-sources', 'mainline-source']]
    for name in ['source-catalog', 'attribute-source', 'material-sources', 'mainline-source']:
        with (ROOT / 'tools/development-tasks' / ('equipment-' + name + '.csv')).open(encoding='utf-8-sig', newline='') as stream:
            count = len(list(csv.DictReader(stream)))
        assert count == {'source-catalog': 196, 'attribute-source': 42, 'material-sources': 107, 'mainline-source': 104}[name], (name, count)
    used_packages = []
    for pid in sorted({k[0] for k in visited}):
        path = ROOT / 'extracted-resources/assets/data/ui/atlas' / packages[pid]['package'].lower() / (packages[pid]['package'].lower() + '_fui.bytes')
        used_packages.append(dict(package=packages[pid]['package'], packageId=pid, source=file_record(path)))
    save(REPORT / 'source-ui.json', dict(roots=['/'.join(k) for k in roots], packages=used_packages,
        decoders=[file_record(Path(decode_ui.__file__)), file_record(ROOT / 'tools/opening/audit_original_ui.py')],
        components=components, externalItems=external,
        limits='Source geometry, relations, controller pages, transitions, button overrides and gear raw bytes. '
        'Semantic gear decoding covers kinds 0/4/7; other blocks and controller actions remain recoverable '
        'from exact raw components and original packages. No Unity binding or runtime UI acceptance.'))
    save(REPORT / 'manifest.json', dict(scope='MW-077 resources only; stop before implementation/integration/acceptance',
        equipment=routes, itemIds=sorted(item_ids), costItemIds=sorted(costs), buildings=buildings,
        tables=tables, planningEvidence=csvs, images=imports,
        sourceEvidence='tools/equipment-system/resources/source-ui.json'))
    code_folder = ROOT / 'research/code-study/managed/decompiled/HotUpdate/Zombie'
    source_names = ['UIEquipmentShopView', 'UIShopShelfCom', 'UIShopPaperCom', 'UIShopRecommendCom',
        'UIShopHeroCom', 'UIEquipmentPaperView', 'UIForgeView', 'UIForgingView', 'UIForgeFinishView',
        'UIDecomposeView', 'UIEquipmentDealView', 'UIEquipmentDetailCom', 'UIHeroDetailEquipmentCom',
        'UIEquipmentStrengthDetailView', 'UIBuildingPanel', 'BuildingHeroStateBuyEquipment',
        'BuildingHeroStateBuyEquipmentWait', 'UITradeMarketView', 'BuildingGameMode']
    source_usage = []
    for name in source_names:
        path = code_folder / (name + '.cs')
        lines = path.read_text(encoding='utf8').splitlines()
        references = [dict(line=i + 1, text=line.strip()) for i, line in enumerate(lines)
            if any(token in line for token in ['ShowView(', 'ShowViewAwait(', 'ShowSpine(', 'CreateEffect(',
                'CreateObject(', 'ShowUIEffect(', 'Point_', 'InitNPCs(', 'LoadSpine(npcPoint', 'NPC_tailor'])]
        source_usage.append(dict(source=file_record(path), resourceReferences=references))
    save(REPORT / 'source-usage.json', dict(files=source_usage,
        limits='Resource reference index only. Not full method review or implementation/acceptance sign-off.'))
    print(json.dumps(dict(equipment=len(equipment), enhancement=len(enhancement), costs=len(costs),
        items=len(item_ids), roots=len(roots), components=len(components), images=len(imports),
        staged=sum(x['action'] != 'reuse' for x in imports), reused=sum(x['action'] == 'reuse' for x in imports),
        externalItems=external), ensure_ascii=False))


if __name__ == '__main__':
    main()
