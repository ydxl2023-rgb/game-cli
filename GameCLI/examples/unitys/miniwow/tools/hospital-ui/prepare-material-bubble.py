"""Prepare the hospital's original shortage bubble for the formal UGUI CLI, without Unity writes."""
from pathlib import Path
import json

ROOT = Path(__file__).resolve().parents[2]
HERE = Path(__file__).resolve().parent
SOURCE = json.loads((HERE / 'material-bubble-source.json').read_text(encoding='utf8'))
UNITS = 1.5


def component(name):
    return next(row for row in SOURCE['components'] if row['name'] == name)


def child(source, name):
    return next(row for row in source['children'] if row['name'] == name)


def node(name, kind, x, y, width, height, children=None):
    return dict(id=name, name=name, element=kind,
                rect=dict(x=x, y=y, width=width, height=height), children=children or [])


def original(name, kind, source):
    size = source.get('size', source.get('sourceSize', [1, 1]))
    result = node(name, kind, source['x'] * UNITS, source['y'] * UNITS,
                  size[0] * UNITS, size[1] * UNITS)
    if kind == 'Text':
        fmt = source['textFormat']
        result['text'] = dict(content='', fontSize=round(fmt['size'] * UNITS),
                              alignment='left', color='#5D4E32')
    return result


def prepare():
    bubble = component('CommonItemBubble')
    jump = component('CommonItemJump')
    badge = component('ItemTier')
    item = child(bubble, 'itemCom')
    item_size = item['sourceSize']
    item_group = node('ItemCom', 'Container', item['x'] * UNITS, item['y'] * UNITS,
                      item_size[0] * UNITS, item_size[1] * UNITS, [
        node('QualityFrame', 'Image', 0, 0, 231, 235.5),
        node('ItemIcon', 'Image', 0, 0, 231, 235.5),
        node('ItemLevelBadge', 'Image', -12, 0, 103.5, 63,
             [original('ItemLevel', 'Text', child(badge, 'title'))])])
    source_row = original('Source', 'Button', child(bubble, 'jumpList'))
    source_row['children'] = [original('SourceText', 'Text', child(jump, 'title')),
                              original('GoLabel', 'Text', child(jump, 'jumpBtn')),
                              node('GoUnderline', 'Image', 594, 41, 72, 2)]
    sources = node('SourceVisible', 'Container', 0, 0, 744, 540, [
        original('SourceHeaderBack', 'Image', child(bubble, 'n14')),
        original('SourceHeader', 'Text', child(bubble, 'n15')), source_row])
    panel = node('Panel', 'Image', 168, 660, 744, 540, [
        original('Arrow', 'Image', child(bubble, 'arrow')), item_group,
        original('ItemName', 'Text', child(bubble, 'nameTxt')),
        original('ItemCount', 'Text', child(bubble, 'countTxt')),
        original('ItemDescription', 'Text', child(bubble, 'descTxt')), sources])
    root = node('UIHospitalMaterialBubble', 'Container', 0, 0, 1080, 1920,
                [node('CloseClick', 'Button', 0, 0, 1080, 1920),
                 node('SafeViewport', 'Container', 0, 0, 1080, 1920, [panel])])
    design = dict(schemaVersion='1', uiName='UIHospitalMaterialBubble',
                  referenceResolution=dict(width=1080, height=1920), nodes=[root])
    artwork = [
        ('Common/images/common_bg_13_2', 'Hospital/Resources/common_bg_13_2', ['Panel']),
        ('Common/images/common_bg_13_3', 'Hospital/Resources/common_bg_13_3', ['Arrow']),
        ('Common/images/common_bg_6_6', 'Hospital/Resources/common_bg_6_6', ['SourceHeaderBack']),
        ('Common/images/common_bg_21', 'Common/Icons/common_bg_21', ['QualityFrame']),
        ('Common/images/shop_title_1', 'Common/Icons/shop_title_1', ['ItemLevelBadge']),
        ('CommonIcon/HpMaterial_1', 'Common/Icons/HpMaterial_1', ['ItemIcon'])]
    manifest = dict(schemaVersion='1', uiName='UIHospitalMaterialBubble', assets=[])
    for source, target, used in artwork:
        path = ROOT / 'extracted-resources/fairygui' / (source + '.png')
        assert path.is_file(), path
        manifest['assets'].append(dict(id=Path(target).name,
            file='../../extracted-resources/fairygui/' + source + '.png',
            path='Assets/Data/Widgets/' + target + '.png', usedBy=used))
    (HERE / 'UIHospitalMaterialBubble.json').write_text(json.dumps(design, ensure_ascii=False, indent=2),
                                                     encoding='utf8')
    (HERE / 'UIHospitalMaterialBubble.materials.json').write_text(json.dumps(manifest, indent=2), encoding='utf8')
    print('Prepared original hospital material bubble UGUI input; no Unity assets written.')


if __name__ == '__main__':
    prepare()
