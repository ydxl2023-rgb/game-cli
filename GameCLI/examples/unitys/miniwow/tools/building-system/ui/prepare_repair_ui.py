"""Resolve original repair components, controller state three, tracks and exact sprite identities."""
import argparse
import hashlib
import json
from pathlib import Path
import sys

parser = argparse.ArgumentParser()
parser.add_argument('--source-root', required=True)
args = parser.parse_args()
root = Path(args.source_root).resolve()
output = Path(__file__).resolve().parent
decoder = root / 'tools/first-battle/fidelity/exact/decode_ui.py'
source = decoder.read_text(encoding='utf8')
# Reuse the existing reader and its documented narrow per-component extension mechanism.
source = source.replace('        ITEMS[pid][row["id"]] = row', '''        if kind == 0:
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
            node["gears"] = []''')
namespace = {'__file__': str(decoder), '__name__': 'repair_component_source'}
sys.path.insert(0, str(root / 'tools'))
exec(compile(source, str(decoder), 'exec'), namespace)
namespace['ROOT'] = root
for package in ('common', 'commonicon', 'building', 'main'):
    namespace['load_package'](package)
items = namespace['ITEMS']
components = {}
for name in ('BuildingOpBubble', 'BuyAnimIcon', 'FuncButton', 'CommonButtonBig', 'MainPage'):
    row = next(row for rows in items.values() for row in rows.values()
               if row['kind'] == 3 and row['name'] == name)
    component = namespace['component'](row)
    reader = namespace['Reader'](row['raw'])
    reader.strings = row['strings']
    reader.seek(0, 2)
    for index in range(reader.read('h')):
        length = reader.read('H')
        begin = reader.pos
        reader.seek(begin, 2)
        for _ in range(reader.read('h')):
            size = reader.read('H')
            end = reader.pos + size
            kind = reader.read('B')
            controller = reader.read('h')
            if kind in (1, 6, 8):
                gear = dict(kind=kind, controller=controller)
                if kind == 8:
                    gear.update(pages=[reader.s() for _ in range(reader.read('h'))], condition=reader.read('B'))
                else:
                    values = {}
                    for _ in range(reader.read('h')):
                        page = reader.s()
                        if page is not None:
                            values[page] = reader.s() if kind == 6 else [reader.read('i'), reader.read('i')]
                    gear['values'] = values
                    gear['default'] = ((reader.s() if kind == 6 else [reader.read('i'), reader.read('i')])
                                       if reader.read('B') else None)
                component['children'][index].setdefault('extendedGears', []).append(gear)
            reader.pos = end
        reader.pos = begin + length
    if name == 'CommonButtonBig':
        reader.seek(0, 6)
        component['button'] = dict(mode=reader.read('B'), sound=reader.s(), volume=reader.read('f'),
                                   downEffect=reader.read('B'), downEffectValue=reader.read('f'))
    if name == 'MainPage':
        component['children'] = [child for child in component['children'] if child['name'] == 'FuncBtn']
        component['transitions'] = [track for track in component['transitions'] if track['name'].startswith('FuncButton_')]
    components[name] = component

button = next(row for row in components['FuncButton']['children'] if row['name'] == 'Button')
type_text = next(gear for gear in button['extendedGears'] if gear['kind'] == 6)['values']['3']
assert type_text == '\u4fee\u590d'
assert components['CommonButtonBig']['button']['downEffect'] == 2
metadata = {}
for package in ('Common', 'CommonIcon', 'Building'):
    for path in (root / 'extracted-resources/fairygui' / package).rglob('*.json'):
        data = json.loads(path.read_text(encoding='utf8'))
        if path.with_suffix('.png').exists():
            metadata[(data['package_id'], data['metadata']['id'])] = (path, data)
assets = {}


def asset(package_id, identity):
    key = package_id + ':' + identity
    if key in assets:
        return
    path, data = metadata[(package_id, identity)]
    png = path.with_suffix('.png')
    digest = hashlib.sha256(png.read_bytes()).hexdigest()
    matches = [path for path in (root / 'client/Assets').rglob(png.name)
               if hashlib.sha256(path.read_bytes()).hexdigest() == digest]
    matches.sort(key=lambda path: ('/Common/Icons/' not in path.as_posix(), path.as_posix()))
    native = (matches[0].relative_to(root / 'client').as_posix() if matches else
              'Assets/Data/Widgets/Common/Icons/' + png.name)
    original = items[package_id][identity]
    assets[key] = dict(key=key, source=str(png), metadataSource=str(path), sha256=digest,
                       metadataSHA256=hashlib.sha256(path.read_bytes()).hexdigest(), nativePath=native,
                       existingIdentical=bool(matches), packageId=package_id, itemId=identity,
                       assetId=data['id'], parentAssetId=data['parent_asset_id'], sourceId=data['source_id'],
                       atlasAssetId=data['atlas_texture_asset_id'], sprite=data['sprite'],
                       scale9Grid=original.get('scale9Grid'), originalWidth=original['width'],
                       originalHeight=original['height'])


for component in components.values():
    for child in component['children']:
        original = items.get(child['package'], {}).get(child['source'])
        if original and original['kind'] == 0:
            asset(child['package'], child['source'])
        url = child.get('loader', {}).get('url')
        if url and url.startswith('ui://') and '/' not in url[5:]:
            asset(url[5:13], url[13:])

selected_color = dict(button['instanceControllers'])['color']
button_back = next(child for child in components['CommonButtonBig']['children'] if child['name'] == 'back')
selected_back = next(gear for gear in button_back['gears'] if gear['kind'] == 7)['values'][selected_color]
asset(selected_back[5:13], selected_back[13:])

item = next(row for row in json.loads((root / 'research/config-study/tables/tbitem.json').read_text('utf8'))
            if row['Id'] == 70001)
for field in ('Icon', 'SmallIcon'):
    package, name = item[field].removeprefix('ui://').split('/')
    key = next(key for key, (_, data) in metadata.items() if data['package_name'] == package and data['name'] == name)
    asset(*key)
    components.setdefault('costIcons', {})[field] = key[0] + ':' + key[1]

result = dict(schemaVersion=1, sourceUnits=720, nativeScale=1.5, packages=namespace['PACKAGES'],
              components=components, assets=list(assets.values()),
              selected=dict(funcButtonTypeIndex=3, typePage='3', text=type_text,
                            secondaryButtonVisible=False, costLineIndex=1, buttonColorPage=selected_color,
                            buttonBack=selected_back[5:13] + ':' + selected_back[13:]),
              note='Exact original geometry/controller state/curves; source world flight commits after last arrival at .75 seconds.')
(output / 'repair-source.json').write_text(json.dumps(result, ensure_ascii=False, indent=2), encoding='utf8')
(output / 'repair-config-delta.json').write_text(json.dumps(dict(
    commonTexts=[dict(ID='TEXT_BUILDING_REPAIR_LABEL', NumID=360800, Context=type_text),
                 dict(ID='TEXT_BUILDING_REPAIR_SHORTAGE', NumID=360801,
                      Context='{0}\u4e0d\u8db3\uff0c\u8bf7\u524d\u5f80\u7a0e\u6536\u83b7\u53d6')],
    cellEdits=[dict(file='propHomeBuilding.xlsx', sheet='HomeBuildingItem', keyField='ID', key=70001,
                    field='SmallIconPath', value=assets[components['costIcons']['SmallIcon']]['nativePath'])]
), ensure_ascii=False, indent=2), encoding='utf8')
print(json.dumps(dict(components=list(components), assets=len(assets),
                      imports=sum(not row['existingIdentical'] for row in assets.values()),
                      buttonInstanceControllers=button.get('instanceControllers'),
                      selectedLabel=type_text), ensure_ascii=True))
