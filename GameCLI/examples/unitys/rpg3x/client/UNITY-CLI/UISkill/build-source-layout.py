"""Extract original artwork and preserve the legacy learning-page measurements."""
import hashlib
import json
import pathlib
import re
import shutil

folder = pathlib.Path(__file__).resolve().parent
source = pathlib.Path('D:/Works/rpg3x/master/v0/client/client/Assets/Art/UI/Widgets')
nodes = []
names = {}
appearance = []


def node(identity, parent, kind, x, y, width, height, text='', color='#FFFFFFFF', font=30):
    value = dict(id=identity, name=identity, parent=parent, type=kind, x=x, y=y,
                 width=width, height=height, color=color, active=True,
                 surface='transparent' if kind == 'Container' else 'solid',
                 fontSize=font, text=text, textAlign='left', verticalAlign='center',
                 rectTransform=dict(anchorMin=dict(x=0, y=1), anchorMax=dict(x=0, y=1),
                                    pivot=dict(x=0, y=1), anchoredPosition=dict(x=x, y=-y),
                                    sizeDelta=dict(x=width, y=height)))
    nodes.append(value)
    return value


def artwork(value, relative, image_type=0):
    path = source / relative
    data = path.read_bytes()
    digest = hashlib.sha256(data).hexdigest()
    shutil.copyfile(path, folder / 'assets' / (digest + '.png'))
    names[digest] = path.name
    meta = pathlib.Path(str(path) + '.meta').read_text(encoding='utf-8-sig')
    border = re.search(r'spriteBorder: \{x: (.*?), y: (.*?), z: (.*?), w: (.*?)\}', meta)
    value.update(image=digest, imageFit='100% 100%', imageType='sliced' if image_type == 1 else 'simple',
                 imageBorder=dict(zip('xyzw', map(float, border.groups()))))
    appearance.append(dict(node=value['id'], source=str(path), imageType=image_type,
                           border=value['imageBorder'], pixelsPerUnit=float(re.search(r'spritePixelsToUnits: (.*)', meta)[1]),
                           sha256=digest))
    return value


root = node('UISkill', None, 'Container', 0, 0, 1080, 1920)
root['rectTransform'] = dict(anchorMin=dict(x=0, y=0), anchorMax=dict(x=1, y=1),
                             pivot=dict(x=.5, y=.5), anchoredPosition=dict(x=0, y=0),
                             sizeDelta=dict(x=0, y=0))
node('Shade', 'UISkill', 'Image', 0, 0, 1080, 1920, color='#00000064')
artwork(node('Panel', 'UISkill', 'Image', 2.5, 219, 1080, 1482), 'Skill/ui_skill_box_back.png')
artwork(node('TitleBack', 'Panel', 'Image', 354.7, 51.6, 478, 90), 'Common/common_title_box.png')
title = node('Title', 'TitleBack', 'Text', 0, 0, 478, 90, '技能', '#703E26FF', 60)
title['textAlign'] = 'center'
artwork(node('CloseClick', 'Panel', 'Button', 952.9, 39.9, 100, 100), 'Common/common_button_close_x.png')
# Viewport measurements are resolved from UISkill/US_MOVE/pages/back and its child RectTransforms.
node('HeroGrid', 'Panel', 'Container', 23.2, 41, 153.6, 1400)
node('HeroContent', 'HeroGrid', 'Container', 0, 0, 153.6, 1400)
node('SkillGrid', 'Panel', 'Container', 213.5, 159.5, 833, 1249)
node('SkillContent', 'SkillGrid', 'Container', 0, 0, 833, 1249)

artwork(node('HeroTemplate', 'Panel', 'Button', 0, 0, 154, 154), 'Common/common_head_back.png')
artwork(node('HeroBack', 'HeroTemplate', 'Image', 0, 0, 154, 154), 'Common/common_head_back.png')
artwork(node('Head', 'HeroTemplate', 'Image', 0, 0, 154, 154), 'Common/common_head_mask.png')
artwork(node('Portrait', 'Head', 'Image', 10, 10, 134, 134), 'Common/common_empty.png', 1)
artwork(node('HeroEdge', 'HeroTemplate', 'Image', 7, 7, 140, 140), 'Common/common_head_edge.png')

node('SkillTemplate', 'Panel', 'Container', 0, 0, 737.5, 160)
artwork(node('RowBack', 'SkillTemplate', 'Image', -25.25, -3, 788, 166),
        'Common/common_skill_item_box_back1.png')
node('Slot', 'SkillTemplate', 'Container', 14.7, 16, 128, 128)
artwork(node('SlotBack', 'Slot', 'Image', 0, 0, 128, 128), 'Common/common_slot_back.png', 1)
artwork(node('Icon', 'Slot', 'Image', 8, 8, 112, 112), 'Common/common_empty.png', 1)
artwork(node('SlotEdge', 'Slot', 'Image', 0, 0, 128, 128), 'Common/common_slot_edge.png', 1)
node('SkillName', 'SkillTemplate', 'Text', 156, 10, 481.5, 50.52, font=36)
desc = node('Description', 'SkillTemplate', 'Text', 156, 60.5, 481.5, 88.8, color='#000000FF', font=25)
desc['verticalAlign'] = 'top'
node('LearnVisible', 'SkillTemplate', 'Container', 639.75, 47, 108, 66)
artwork(node('LearnClick', 'LearnVisible', 'Button', 0, 0, 108, 66), 'Common/common_button_yellow.png', 1)
label = node('LearnLabel', 'LearnClick', 'Text', 0, 0, 108, 66, '学习')
label['textAlign'] = 'center'
node('LearnedVisible', 'SkillTemplate', 'Container', 639.75, 47, 108, 66)
label = node('LearnedLabel', 'LearnedVisible', 'Text', 0, 0, 108, 66, '已学习', '#703E26FF', 25)
label['textAlign'] = 'center'
node('ResultText', 'Panel', 'Text', 220, 1418, 700, 45, color='#703E26FF', font=30)

payload = dict(root='UISkill', design=dict(schemaVersion=1, rootId='Canvas',
               name='Legacy UISkill learning page fidelity', width=1080, height=1920, nodes=nodes, animations=[]))
for path, data in [('UISkill.payload.json', payload), ('assets/asset-names.json', names),
                   ('source-appearance.json', appearance)]:
    (folder / path).write_text(json.dumps(data, ensure_ascii=False, indent=2) + '\n', encoding='utf-8')
