"""Prepare only new hospital cell inputs for the formal UGUI CLI; never writes Unity assets."""
from pathlib import Path
import hashlib
import json

ROOT = Path(__file__).resolve().parents[2]
OUT = Path(__file__).resolve().parent
SOURCE = ROOT / 'tools/inn-system/a/source-ui.json'
COMPONENTS = json.loads(SOURCE.read_text(encoding='utf8'))['components']
UNITS = 1.5


def component(name):
    return next(item for item in COMPONENTS if item['name'] == name)


def child(owner, name):
    return next(item for item in owner['children'] if item['name'] == name)


def node(name, kind, x=0, y=0, width=1, height=1, children=None):
    return dict(id=name, name=name, element=kind,
                rect=dict(x=x, y=y, width=width, height=height), children=children or [])


def original(name, kind, source):
    size = source.get('size', source.get('sourceSize', [1, 1]))
    result = node(name, kind, source['x'] * UNITS, source['y'] * UNITS,
                  size[0] * UNITS, size[1] * UNITS)
    if kind == 'Text':
        fmt = source['textFormat']
        result['text'] = dict(content='', fontSize=round(fmt['size'] * UNITS),
                              alignment='center', color='#FFF5E4')
    return result


def write(name, root, artwork):
    design = dict(schemaVersion='1', uiName=name,
                  referenceResolution=dict(width=1080, height=1920), nodes=[root])
    manifest = dict(schemaVersion='1', uiName=name, assets=[])
    for source, target, uses in artwork:
        manifest['assets'].append(dict(id=Path(target).stem, file='../../' + source,
                                       path=target, usedBy=uses))
    (OUT / (name + '.json')).write_text(json.dumps(design, ensure_ascii=False, indent=2), encoding='utf8')
    (OUT / (name + '.materials.json')).write_text(json.dumps(manifest, indent=2), encoding='utf8')


def card(material):
    source = component('Material' if material else 'Consumable')
    name = 'UIHospitalMaterial' if material else 'UIHospitalProduct'
    width = source['width'] * UNITS
    height = source['height'] * UNITS
    controls = [original('Icon', 'Image', child(source, 'icon'))]
    if not material:
        controls.insert(0, original('Frame', 'Image', child(source, 'n30')))
        controls.extend([original('PriceBack', 'Image', child(source, 'n33')),
                         original('Currency', 'Image', child(source, 'n34')),
                         original('Price', 'Text', child(source, 'price'))])
    else:
        controls.append(original('StockBack', 'Image', child(source, 'n47')))
        controls.append(node('Price', 'Text', 0, 0, 1, 1))
        controls[-1]['text'] = dict(content='', fontSize=1, alignment='center', color='#FFF5E4')
    controls.append(original('Stock', 'Text', child(source, 'title')))
    controls.extend([node('Selection', 'Container'), node('Shortage', 'Container')])
    select = node('Select', 'Button', 0, 0, width, height, controls)
    root = node(name, 'Container', 0, 0, width, height, [select])
    item = 'HpMaterial_1' if material else 'HpItem_1'
    artwork = [(f'extracted-resources/fairygui/CommonIcon/{item}.png',
                f'Assets/Data/Widgets/Common/Icons/{item}.png', ['Icon'])]
    if material:
        artwork.append(('extracted-resources/fairygui/Consumable/Images/cons_bg_7.png',
                        'Assets/Data/Widgets/Hospital/Resources/cons_bg_7.png', ['StockBack']))
    else:
        artwork.extend([
            ('extracted-resources/fairygui/Common/Images/common_bg_6_6.png',
             'Assets/Data/Widgets/Hospital/Resources/common_bg_6_6.png', ['Frame']),
            ('extracted-resources/fairygui/Common/Images/common_bg_5.png',
             'Assets/Data/Widgets/Hospital/Resources/common_bg_5.png', ['PriceBack']),
            ('extracted-resources/fairygui/CommonIcon/small_gold.png',
             'Assets/Data/Widgets/Common/Icons/small_gold.png', ['Currency'])])
    write(name, root, artwork)


def patient():
    source = component('ShopHero')
    body = original('Body', 'Image', child(source, 'heroIcon'))
    bar = node('Progress', 'Image', 31.5, 315, 156, 37.5,
               [node('Fill', 'Image', 0, 0, 156, 37.5),
                original('Countdown', 'Text', child(component('CdProgressBar'), 'cd'))])
    root = node('UIHospitalPatient', 'Container', 0, 0, source['width'] * UNITS,
                source['height'] * UNITS, [body, bar])
    write('UIHospitalPatient', root, [
        ('extracted-resources/fairygui/Consumable/Images/cons_bg_4.png',
         'Assets/Data/Widgets/Hospital/Resources/cons_bg_4.png', ['Progress']),
        ('extracted-resources/fairygui/Consumable/Images/cons_bg_5.png',
         'Assets/Data/Widgets/Hospital/Resources/cons_bg_5.png', ['Fill'])])


if __name__ == '__main__':
    card(False)
    card(True)
    patient()
    index = dict(source=str(SOURCE.relative_to(ROOT)),
                 sourceSha256=hashlib.sha256(SOURCE.read_bytes()).hexdigest(),
                 units=UNITS, scope='New hospital cells only; no Unity writes or scene mutation')
    (OUT / 'full-page-inputs.json').write_text(json.dumps(index, indent=2), encoding='utf8')
    print('Prepared three original hospital cell inputs for formal UGUI dry-run/write.')
