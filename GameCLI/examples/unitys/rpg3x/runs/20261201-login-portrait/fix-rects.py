from pathlib import Path
import json
p=Path('GameCLI/examples/unitys/rpg3x/runs/20261201-login-portrait/input.json');d=json.loads(p.read_text());by={n['id']:n for n in d['design']['nodes']}
for id in ['LegacyBackground','ServerTitle','ServerDropdown','LegacyEnter','LoginMessage']:
 n=by[id];n['rectTransform']={'anchorMin':{'x':0,'y':1},'anchorMax':{'x':0,'y':1},'pivot':{'x':0,'y':1},'anchoredPosition':{'x':n['x'],'y':-n['y']},'sizeDelta':{'x':n['width'],'y':n['height']}}
p.write_text(json.dumps(d,ensure_ascii=False,indent=2),encoding='utf8')
