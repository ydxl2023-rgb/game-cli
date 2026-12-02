"""Restore the original Main/TaskCom child layout through formal UGUI import."""
from pathlib import Path
import json

OUT = Path(__file__).parent


def node(name, kind, x, y, width, height, children=None, text=False):
    result = dict(id=name, name=name, element=kind,
                  rect=dict(x=x, y=y, width=width, height=height), children=children or [])
    if text:
        result['text'] = dict(content='', fontSize=30, alignment='center', color='#FFF5E4')
    return result


children = [
    node('TaskBackground', 'Image', 87, 18, 510, 93),
    node('TaskIcon', 'Image', 21, 0, 129, 129),
    node('TaskChapterPlate', 'Image', 16.5, 90, 138, 40.5),
    node('TaskChapter', 'Text', 52.5, 87, 64.5, 43.5, text=True),
    node('TaskProgress', 'Text', 162, 43.5, 420, 43.5, text=True),
]
children[-1]['text']['alignment'] = 'left'
for child in children:
    child['rect']['y'] += 1570
design = dict(schemaVersion='1', uiName='UIHomeTaskBar',
              referenceResolution=dict(width=1080, height=1920),
              nodes=[node('UIHomeTaskBar', 'Container', 0, 0, 1080, 1920,
                          [node('TaskClick', 'Button', 0, 1570, 597, 129, children)])])
assets = [dict(id=name, file='../../extracted-resources/fairygui/Main/Images/' + image + '.png',
               path='Assets/Data/Widgets/Home/TaskBar/' + image + '.png', usedBy=[name])
          for name, image in [('TaskBackground', 'hub_bg_5'), ('TaskIcon', 'hub_button_14')]]
(OUT / 'taskbar-ui.json').write_text(json.dumps(design, indent=2), encoding='utf-8')
(OUT / 'taskbar-materials.json').write_text(json.dumps(dict(schemaVersion='1', uiName='UIHomeTaskBar',
    assets=assets), indent=2), encoding='utf-8')
