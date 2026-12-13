"""Project only original recruitment popup and continuation art for native prefab authoring."""
import argparse
import hashlib
import json
from pathlib import Path
import sys
from PIL import Image

ROOT = Path(__file__).resolve().parents[3]
sys.path.insert(0, str(ROOT / 'tools/opening'))
sys.path.insert(0, str(ROOT / 'tools/first-battle/fidelity/exact'))
from audit_original_ui import package
import decode_ui


def prepare(apply=False):
    packages = {}
    for path in (ROOT / 'extracted-resources/assets/data/ui/atlas').glob('*/*_fui.bytes'):
        item = package(path, None)
        packages[item['packageId']] = item
        decode_ui.load_package(path.parent.name)
    hero = next(p for p in packages.values() if p['package'] == 'Hero')
    components = {(p['packageId'], x['id']): x for p in packages.values() for x in p['components']}
    images = {(p['packageId'], x['id']): x for p in packages.values() for x in p['images']}
    art = {}
    decoded = {}

    def flatten(component, pkg, prefix='', x=0, y=0, quality=0, depth=0):
        assert depth < 9, component['name']
        key = (pkg, component['id'])
        native = decoded.setdefault(key, decode_ui.component(decode_ui.ITEMS[pkg][component['id']]))
        lookup = {c['id']: c for c in native['children']}
        result = []
        for original in component['children']:
            child = dict(original)
            runtime = lookup[child['id']]
            visible = child['visible']
            for gear in runtime['gears']:
                controller = native['controllers'][gear['controller']]
                selected = quality if controller['name'] == 'quality' else 0
                page = controller['pages'][selected][0]
                if gear['kind'] == 0 and gear['pages']:
                    visible &= page in gear['pages']
                elif gear['kind'] == 4:
                    color = gear['values'].get(page, gear['default'])
                    if color:
                        child['fontColor'] = color[0]
                elif gear['kind'] == 7:
                    value = gear['values'].get(page, gear['default'])
                    if value and value.startswith('ui://'):
                        child['packageId'], child['sourceId'] = value[5:13], value[13:]
            if not visible:
                continue
            owner = child.get('packageId') or pkg
            reference = (owner, child.get('sourceId'))
            picture = images.get(reference)
            nested = components.get(reference)
            size = child.get('size') or ([nested['width'], nested['height']] if nested else [picture['width'], picture['height']] if picture else [0, 0])
            left, top = x + child['x'], y + child['y']
            pivot = child.get('pivot')
            if pivot and pivot[2]:
                left -= size[0] * pivot[0]
                top -= size[1] * pivot[1]
            node = dict(name=prefix + child['name'], x=left, y=top, width=size[0], height=size[1])
            if picture:
                folder = packages[owner]['package']
                source = ROOT / 'extracted-resources/fairygui' / folder / (picture['sourcePath'] or '').strip('/')
                source = source / (picture['name'] + '.png')
                assert source.is_file(), source
                target = 'Assets/Data/Widgets/Recruit/Completion/Images/' + picture['name'] + '.png'
                meta = json.loads(source.with_suffix('.json').read_text(encoding='utf8'))
                border = [0, 0, 0, 0]
                if 'scale9Grid' in picture:
                    gx, gy, gw, gh = picture['scale9Grid']
                    border = [gx, picture['height'] - gy - gh, picture['width'] - gx - gw, gy]
                art[target] = dict(source=source.relative_to(ROOT).as_posix(), path=target,
                                   sha256=hashlib.sha256(source.read_bytes()).hexdigest(), border=border,
                                   sprite=meta.get('sprite'))
                node.update(kind='image', path=target, color=runtime.get('imageColor', [255] * 4))
                result.append(node)
            elif child['type'] in [6, 7, 8]:
                node.update(kind='text', text=child.get('text') or '', fontSize=child.get('fontSize', 24),
                            color=child.get('fontColor', [255] * 4), align=child.get('textAlign', 1))
                result.append(node)
            elif nested:
                result.extend(flatten(nested, owner, prefix + child['name'] + '_', left, top, quality, depth + 1))
        return result

    source = {x['name']: x for x in hero['components']}
    layouts = {}
    for name in ['HeroCallRefreshPage', 'HeroCallLevelPage', 'HeroCallLvUpPage', 'CallBtn_2', 'CallChangeBtn']:
        layouts[name] = flatten(source[name], hero['packageId'])
    common = next(p for p in packages.values() if p['package'] == 'Common')
    for name in ['CommonInfoPage', 'CommonCheckBox']:
        component = next(c for c in common['components'] if c['name'] == name)
        layouts[name] = flatten(component, common['packageId'])
    for quality in range(4):
        layouts['CallProbItem' + str(quality)] = flatten(source['CallProbItem'], hero['packageId'], quality=quality)
        layouts['HeroCallLvUpItem' + str(quality)] = flatten(source['HeroCallLvUpItem'], hero['packageId'], quality=quality)
    # Independent original flight and triple-value card marker images.
    for image_owner, image_name in [(hero, 'zhaomu_icon_1'), (hero, 'zhaomu_bg_7'),
                                     (common, 'common_title_18')]:
        icon = next(x for x in image_owner['images'] if x['name'] == image_name)
        file = ROOT / 'extracted-resources/fairygui' / image_owner['package'] / (icon['sourcePath'] or '').strip('/') / (image_name + '.png')
        folder = 'Common/Icons/' if image_name == 'common_title_18' else 'Recruit/Completion/Images/'
        target = 'Assets/Data/Widgets/' + folder + image_name + '.png'
        metadata = json.loads(file.with_suffix('.json').read_text(encoding='utf8'))
        art[target] = dict(source=file.relative_to(ROOT).as_posix(), path=target,
            sha256=hashlib.sha256(file.read_bytes()).hexdigest(), border=[0] * 4, sprite=metadata.get('sprite'))
    data = dict(source='extracted-resources/assets/data/ui/atlas/hero/hero_fui.bytes',
                layouts=layouts, images=list(art.values()))
    if apply:
        for row in data['images']:
            destination = ROOT / 'client' / row['path']
            destination.parent.mkdir(parents=True, exist_ok=True)
            with Image.open(ROOT / row['source']) as original:
                sprite = row['sprite']
                if sprite and list(original.size) != sprite['original_size']:
                    canvas = Image.new('RGBA', sprite['original_size'])
                    canvas.paste(original.convert('RGBA'), sprite['offset'])
                    canvas.save(destination)
                else:
                    destination.write_bytes((ROOT / row['source']).read_bytes())
            row['outputSHA256'] = hashlib.sha256(destination.read_bytes()).hexdigest()
        (Path(__file__).parent / 'recruit-ui-layout.json').write_text(
            json.dumps(data, ensure_ascii=False, indent=2), encoding='utf8')
    return data


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--apply', action='store_true')
    args = parser.parse_args()
    data = prepare(args.apply)
    print(json.dumps(dict(apply=args.apply, layouts={k: len(v) for k, v in data['layouts'].items()},
                         images=len(data['images'])), ensure_ascii=False))
