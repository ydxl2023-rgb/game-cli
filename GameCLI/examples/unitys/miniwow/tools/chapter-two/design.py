"""Compose native UGUI inputs from recovered FGUI components and original independent art."""
from pathlib import Path
import hashlib
import json
import shutil
import sys

ROOT = Path(__file__).resolve().parents[2]
OUT = Path(__file__).parent
sys.path.insert(0, str(ROOT / 'tools/opening'))
from audit_original_ui import package
sys.path.insert(0, str(ROOT / 'tools/first-battle/fidelity/exact'))
import decode_ui

original_heroes = {row['ID']: row for row in json.loads((ROOT / 'research/config-study/tables/tbhero.json').read_text())}
first_call = json.loads((ROOT / 'research/config-study/tables/tbglobal.json').read_text())[0]['HeroCallFirst']

packages = {}
for source in (ROOT / 'extracted-resources/assets/data/ui/atlas').glob('*/*_fui.bytes'):
    metadata = package(source, None)
    packages[metadata['packageId']] = metadata
    decode_ui.load_package(source.parent.name)
hero = next(p for p in packages.values() if p['package'] == 'Hero')
all_components = {(p['packageId'], item['id']): item for p in packages.values() for item in p['components']}
all_images = {(p['packageId'], item['id']): item for p in packages.values() for item in p['images']}
assets = {}
imports = []
decoded = {}


def node(name, kind, x, y, width, height, children=None):
    return {'id': name, 'name': name, 'element': kind,
            'rect': {'x': x, 'y': y, 'width': width, 'height': height}, 'children': children or []}


def image_path(pkg, item):
    return ROOT / 'extracted-resources/fairygui' / packages[pkg]['package'] / (item['sourcePath'] or '').strip('/') / (item['name'] + '.png')


def use_image(source, target):
    assert source.is_file(), source
    destination = 'Assets/Data/Widgets/Recruit/Call/' + source.name
    common = ROOT / 'client/Assets/Data/Widgets/Common/Icons' / source.name
    if 'CommonIcon' in source.parts:
        destination = common.relative_to(ROOT / 'client').as_posix()
    record = assets.setdefault(str(source), {'id': source.stem, 'file': str(source), 'path': destination, 'usedBy': []})
    record['usedBy'].append(target)


def flatten(comp, pkg, prefix, offset_x=0, offset_y=0, factor=1.5, depth=0):
    result = []
    if depth > 6:
        return result
    key = (pkg, comp['id'])
    if key not in decoded:
        decoded[key] = decode_ui.component(decode_ui.ITEMS[pkg][comp['id']])
    native = decoded[key]
    native_children = {item['id']: item for item in native['children']}
    selected_hero = original_heroes[first_call['DrawHero']]
    for index, hero_id in enumerate(first_call['Pool']):
        if 'heroSpine_' + str(index) + '_' in prefix:
            selected_hero = original_heroes[hero_id]
    selection = {'quality': selected_hero['HeroQuality']['value'], 'trade': selected_hero['TradeType']['value'],
                 'state': 0, 'special': 0, 'call': 0, 'multi': 0, 'button': 0, 'tier': 1}
    for original_child in comp['children']:
        child = dict(original_child)
        native_child = native_children[child['id']]
        visible = child['visible']
        for gear in native_child['gears']:
            controller = native['controllers'][gear['controller']]
            page = controller['pages'][selection.get(controller['name'], 0)][0]
            if gear['kind'] == 0 and gear['pages']:
                visible &= page in gear['pages']
            elif gear['kind'] == 4:
                color = gear['values'].get(page, gear['default'])
                if color is not None:
                    child['fontColor'] = color[0]
            elif gear['kind'] == 7:
                url = gear['values'].get(page, gear['default'])
                if url and url.startswith('ui://'):
                    child['packageId'] = url[5:13]
                    child['sourceId'] = url[13:]
        if not visible:
            continue
        name = prefix + child['name']
        if comp['name'] == 'HeroCallMainPage' and child['name'] in ['againCallBtn', 'changeBtn', 'doorMask', 'n34', 'taskCom', 'resList']:
            continue
        # The first-call state does not display repeat-call and special-mode branches.
        owner = child.get('packageId') or pkg
        key = (owner, child.get('sourceId'))
        image = all_images.get(key)
        nested = all_components.get(key)
        size = child.get('size') or ([nested['width'], nested['height']] if nested else [0, 0])
        x = offset_x + child['x'] * factor
        y = offset_y + child['y'] * factor
        width, height = [value * factor for value in size]
        if image:
            item = node(name, 'Image', x, y, width, height)
            tint = native_child.get('imageColor', [255, 255, 255, 255])
            item['style'] = {'color': '#' + ''.join(f'{part:02x}' for part in tint),
                             'alpha': native_child.get('alpha', 1), 'opacity': 1}
            use_image(image_path(owner, image), name)
            result.append(item)
        elif child['type'] in [6, 7, 8]:
            item = node(name, 'Text', x, y, width, height)
            color = child.get('fontColor', [255, 255, 255, 255])
            content = child.get('text') or ''
            if child['name'] == 'probTxt':
                content = ''  # Server-normalized pool rates were not supplied; never display editor sample 66.6%.
            item['text'] = {'content': content, 'fontSize': child.get('fontSize', 24) * factor,
                            'color': '#' + ''.join(f'{part:02x}' for part in color), 'alignment': 'center'}
            result.append(item)
        elif nested:
            result.extend(flatten(nested, owner, name + '_', x, y, factor, depth + 1))
        elif child['type'] == 3 and child['name'] in ['heroGraph', 'doorGraph']:
            result.append(node(name, 'Container', x, y, max(width, 1), max(height, 1)))
    return result


def emit(name, children):
    layout = {'schemaVersion': '1', 'uiName': name, 'referenceResolution': {'width': 1080, 'height': 1920},
              'nodes': [node(name, 'Container', 0, 0, 1080, 1920, children)]}
    (OUT / (name + '.json')).write_text(json.dumps(layout, ensure_ascii=False, indent=2), encoding='utf8')
    manifest = {'schemaVersion': '1', 'uiName': name, 'assets': list(assets.values())}
    (OUT / (name + '.materials.json')).write_text(json.dumps(manifest, ensure_ascii=False, indent=2), encoding='utf8')


main = next(c for c in hero['components'] if c['name'] == 'HeroCallMainPage')
main_nodes = flatten(main, hero['packageId'], 'Call_')
task_component = all_components[('g1d8o2bx', 'ichk1geiuw4')]
task_nodes = flatten(task_component, 'g1d8o2bx', 'RecruitTask_', offset_y=560)
for item in task_nodes:
    if item.get('text'):
        item['text']['content'] = ''
    if item['name'] == 'RecruitTask_n40':
        item['id'] = item['name'] = 'TaskBacking'
        for record in assets.values():
            record['usedBy'] = ['TaskBacking' if name == 'RecruitTask_n40' else name for name in record['usedBy']]
main_nodes += task_nodes
for identity, target in [('ichk1geiuw5', 'CompletedTaskBacking'), ('q2mybk340e', 'TaskCheck')]:
    source = image_path('g1d8o2bx', all_images[('g1d8o2bx', identity)])
    if target == 'TaskCheck':
        main_nodes.append(node(target, 'Image', 39, 599, 55.5, 46.5))
    use_image(source, target)
task_text = node('TaskText', 'Text', 50, 575, 460, 75)
task_text['text'] = {'content': '', 'fontSize': 30, 'color': '#392b20', 'alignment': 'center'}
main_nodes.append(task_text)
mapping = {'Call_heroSpine_0_nameTxt': 'FirstName', 'Call_heroSpine_1_nameTxt': 'SecondName',
           'Call_heroSpine_2_nameTxt': 'ThirdName'}
for item in main_nodes:
    original = item['name']
    if original in mapping:
        item['name'] = item['id'] = mapping[original]
    if original == 'Call_expBar_bar':
        item['rect']['width'] = 0  # Call-level server progress has not been recovered.
    if original == 'Call_firstCallBtn_title':
        item['id'] = item['name'] = 'Cost'
    # Preserve independent source artwork, while the source lower controls stay inside the short portrait canvas.
    # Keep source header components together; flattened children must not choose different offsets.
    if original.startswith('RecruitTask_') or original in ['TaskText', 'TaskBacking', 'TaskCheck']:
        continue
    if original.startswith(('Call_expBar_', 'Call_lvLabel_')) or original == 'Call_n2':
        item['rect']['y'] -= 130
    elif original in ['Call_n51', 'Call_n6']:
        item['rect']['y'] -= 130
        item['rect']['height'] -= 200
    elif original == 'Call_n52':
        item['rect']['y'] = 1920 - item['rect']['height']
    elif item['rect']['y'] >= 800:
        item['rect']['y'] -= 330
    elif item['rect']['y'] >= 400:
        item['rect']['y'] -= 130

for record in assets.values():
    record['usedBy'] = [mapping.get(name, name) for name in record['usedBy']]

def text(name, value, x, y, width, height, size=32):
    result = node(name, 'Text', x, y, width, height)
    result['text'] = {'content': value, 'fontSize': size, 'color': '#fff5e4', 'alignment': 'center'}
    return result


# Original full-screen buttons own their independent image/text children after native binding.
main_nodes += [node('CloseClick', 'Button', 3, 1741.5, 121.8, 100.8),
               node('DrawClick', 'Button', 321, 1453.5, 444, 165),
               node('UnavailableClick', 'Button', 800, 1488, 213, 90),
               node('MultipleClick', 'Button', 49.5, 1497, 228, 63),
               node('LevelClick', 'Button', 681, 687.5, 66, 70.5),
               node('InfoClick', 'Button', 52.5, 630, 66, 70.5),
               text('Whistles', '', 90, 165, 180, 60), text('Diamonds', '', 330, 165, 180, 60),
               text('Feedback', '', 100, 1640, 880, 60, 28)]
main_nodes.append(node('CallCostIcon', 'Image', 489, 1389, 57, 57))
use_image(next((ROOT / 'extracted-resources/fairygui/CommonIcon').rglob('small_whistle.png')), 'CallCostIcon')
for filename, name, x in [('big_whistle', 'WhistleIcon', 35), ('big_zuanshi', 'DiamondIcon', 285)]:
    main_nodes.append(node(name, 'Image', x, 165, 60, 60))
    use_image(next((ROOT / 'extracted-resources/fairygui/CommonIcon').rglob(filename + '.png')), name)
main_nodes.append(node('DoorInputMask', 'Image', 0, 0, 1080, 1920))
calling_nodes = [node('CallingSkipClick', 'Button', 0, 0, 1080, 1920)]
calling_card = next(c for c in hero['components'] if c['name'] == 'CallingHero')
body_provenance = json.loads((ROOT / 'research/chapter-two-original/calling/body-icon-provenance.json').read_text(encoding='utf8'))
calling_portraits = []
for index, center in enumerate([131, 360, 587]):
    # Source CallingHero uses pivot (.5,.78,true); preserve its relation to the selected light.
    left = (center - 221 * .5) * 1.5
    top = (899 - 409 * .78) * 1.5 - 210
    card = node('CallingCard' + str(index), 'Container', left, top, 331.5, 613.5)
    backing = node('CallingBacking' + str(index), 'Image', left + 7.5, top, 316.5, 613.5)
    use_image(image_path(hero['packageId'], next(i for i in hero['images'] if i['name'] == 'zhaomu_bg_6')),
              backing['name'])
    original_icon = next(row for row in body_provenance['heroes'] if row['heroId'] == first_call['Pool'][index])
    icon_width, icon_height = original_icon['sprite']['original_size']
    # Original fill=None retains original image size; .7 scale acts around the loader's center pivot.
    image_x = 4 + 212 * .15 + (212 - icon_width) * .5 * .7
    image_y = 154 + 238 * .15 + (238 - icon_height) * .7
    illustration = node('CallingPortrait' + str(index), 'Image', left + image_x * 1.5, top + image_y * 1.5,
                        icon_width * .7 * 1.5, icon_height * .7 * 1.5)
    card['children'] = [backing]
    calling_portraits.append(illustration)
    calling_nodes.append(card)
calling_nodes.append(node('CallingBackEffects', 'Image', 0, 0, 1080, 1920))
calling_nodes += calling_portraits
calling_nodes.append(node('CallingEffects', 'Image', 0, 0, 1080, 1920))
calling_nodes.append(text('CallingSkipCaption', '点击空白处跳过招募动画', 250, 1620, 580, 60, 36))
result_component = next(c for c in hero['components'] if c['name'] == 'HeroCallResultPage')
result_nodes = flatten(result_component, hero['packageId'], 'Result_', offset_y=-210)
result_hero = original_heroes[first_call['DrawHero']]
star_cost = next(row['CostValue'] for row in json.loads((ROOT / 'research/config-study/tables/tbherostar.json').read_text())
                 if row['ID'] == result_hero['StarGroup'] * 1000 + result_hero['InitStar'])
for item in result_nodes:
    if item['name'] == 'Result_nameTxt':
        item['id'] = item['name'] = 'ResultName'
    if item['name'] == 'Result_pieceBar_bar':
        item['id'] = item['name'] = 'ResultProgress'
        for record in assets.values():
            record['usedBy'] = ['ResultProgress' if name == 'Result_pieceBar_bar' else name
                               for name in record['usedBy']]
    if item['name'] == 'Result_pieceBar_title':
        item['id'] = item['name'] = 'ResultPieces'
        item['text']['content'] = ''
star_component = all_components[('g1d8o2bx', 'u8iy2f')]
for index in range(result_hero['InitStar']):
    result_nodes += flatten(star_component, 'g1d8o2bx', 'Result_Star' + str(index) + '_',
                            484.5 + index * 76.5, 907.5)
chip = next(row for row in json.loads((ROOT / 'research/config-study/tables/tbitem.json').read_text())
            if row['Id'] == result_hero['ChipID'])
result_nodes.append(node('ResultPieceIcon', 'Image', 454.5, 999, 115.5, 117))
use_image(next((ROOT / 'extracted-resources/fairygui/CommonIcon').rglob(chip['Icon'].split('/')[-1] + '.png')),
          'ResultPieceIcon')
result_nodes += [node('ResultPortrait', 'Image', 18, 709.5, 486, 486),
                 node('ResultCloseClick', 'Button', 0, 0, 1080, 1920)]
emit('UIRecruitCall', [node('CallVisible', 'Container', 0, 0, 1080, 1920, main_nodes),
                      node('CallingVisible', 'Container', 0, 0, 1080, 1920, calling_nodes),
                      node('ResultVisible', 'Container', 0, 0, 1080, 1920, result_nodes)])
assets.clear()
use_image(image_path('g1d8o2bx', all_images[('g1d8o2bx', 'ppde1geiux7')]), 'WhistleCaptionBacking')
emit('UIRecruitWhistle', [node('FractureClick', 'Button', 0, 0, 1080, 1920),
                          node('WhistleEffect', 'Image', 156, 390, 768, 768),
                          node('WhistleCaptionBacking', 'Image', 228, 1210, 619.5, 202.5),
                          text('IdleCaption', '剩余急召：<color=#ff0000>1</color>次', 415.5, 1290, 300, 60),
                          text('FractureCaption', '剩余急召：<color=#ff0000>0</color>次', 415.5, 1290, 300, 60)])

heroes = {row['ID']: row for row in json.loads((ROOT / 'research/config-study/tables/tbhero.json').read_text())}
for hero_id in [143, 127, 139]:
    hero_row = heroes[hero_id]
    body_name = hero_row['BodyIcon'].split('/')[-1]
    source = next((ROOT / 'extracted-resources/fairygui/CharacterIcon').rglob(body_name + '.png'))
    target = ROOT / 'client/Assets/Data/Widgets/Recruit/Call' / ('hero_' + str(hero_id) + '.png')
    target.parent.mkdir(parents=True, exist_ok=True)
    shutil.copyfile(source, target)
    imports.append({'source': str(source.relative_to(ROOT)), 'destination': str(target.relative_to(ROOT / 'client')),
                    'sha256': hashlib.sha256(target.read_bytes()).hexdigest()})
    padded = next(row for row in body_provenance['heroes'] if row['heroId'] == hero_id)['paddedOriginalCanvas']
    source = ROOT / padded['path']
    assert hashlib.sha256(source.read_bytes()).hexdigest() == padded['sha256']
    target = ROOT / 'client/Assets/Data/Widgets/Recruit/Calling' / ('hero_' + str(hero_id) + '.png')
    target.parent.mkdir(parents=True, exist_ok=True)
    shutil.copyfile(source, target)
    imports.append({'source': str(source.relative_to(ROOT)), 'destination': str(target.relative_to(ROOT / 'client')),
                    'sha256': hashlib.sha256(target.read_bytes()).hexdigest()})
    model = hero_row['FightModel'][0].split('/')[0]
    for extension in ['.png', '.atlas.txt', '.skel.bytes']:
        source = ROOT / 'extracted-resources/assets/data/spines' / model / (model + extension)
        target = ROOT / 'client/Assets/Data/Scenes/Town/Spine' / model / source.name
        target.parent.mkdir(parents=True, exist_ok=True)
        shutil.copyfile(source, target)
        imports.append({'source': str(source.relative_to(ROOT)), 'destination': str(target.relative_to(ROOT / 'client')),
                        'sha256': hashlib.sha256(target.read_bytes()).hexdigest()})

for model in ['shaozi_1', 'e_ui_chouka_men_1']:
    for extension in ['.png', '.atlas.txt', '.skel.bytes']:
        source = ROOT / 'extracted-resources/assets/data/spines' / model / (model + extension)
        target = ROOT / 'client/Assets/Data/Scenes/Town/Spine' / model / source.name
        target.parent.mkdir(parents=True, exist_ok=True)
        shutil.copyfile(source, target)
        imports.append({'source': str(source.relative_to(ROOT)), 'destination': str(target.relative_to(ROOT / 'client')),
                        'sha256': hashlib.sha256(target.read_bytes()).hexdigest()})
(OUT / 'imports.json').write_text(json.dumps(imports, ensure_ascii=False, indent=2), encoding='utf8')
(OUT / 'source-controller-states.json').write_text(json.dumps({
    'sourcePackages': decode_ui.PACKAGES,
    'components': list(decoded.values()),
    'firstCall': first_call,
    'firstCallControllerState': {'state': 0, 'special': 0, 'call': 0, 'multi': 0},
    'scope': 'Original display/icon/color gears selected from the current first-call hero data; no server rates invented'
}, ensure_ascii=False, indent=2), encoding='utf8')
print(json.dumps({'layouts': ['UIRecruitCall', 'UIRecruitWhistle'], 'imports': len(imports)}))
