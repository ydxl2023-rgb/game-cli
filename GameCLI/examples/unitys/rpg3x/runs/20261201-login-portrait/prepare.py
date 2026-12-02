from pathlib import Path
import json
base=Path('GameCLI/examples/unitys/rpg3x');run=base/'runs/20261201-login-portrait'
d=json.loads((base/'runs/20261201-login-legacy-ui/input.json').read_text(encoding='utf-8-sig'));design=d['design'];design.update(width=1080,height=1920,name='Rpg3x Legacy Login Portrait')
by={n['id']:n for n in design['nodes']}
by['T1T1Login0'].update(width=1080,height=1920)
by['LegacyBackground'].update(width=1080,height=1920,uvRect={'x':0,'y':0,'width':1,'height':1})
n=by['LegacyLogo'];n.update(x=80,y=99.5,width=920,height=259);n['rectTransform']['anchoredPosition']={'x':540,'y':-229};n['rectTransform']['sizeDelta']={'x':920,'y':259}
by['ServerTitle'].update(x=220,y=1460)
by['ServerDropdown'].update(x=410,y=1460)
by['LegacyEnter'].update(x=370,y=1588)
by['LoginMessage'].update(x=60,y=1780,width=960,height=80)
for curve in design['animations'][0]['clip']['curves']:
 delta=-420 if curve['property'].endswith('.x') else -77
 for key in curve['keys']:key['value']+=delta
(run/'input.json').write_text(json.dumps(d,ensure_ascii=False,indent=2),encoding='utf8')
p=base/'client/Assets/Editor/Rpg3xIntegration.cs';s=p.read_text(encoding='utf-8-sig');s=s.replace('new Vector2(1920, 1080)','new Vector2(1080, 1920)').replace('defaultScreenWidth = 1920','defaultScreenWidth = 1080').replace('defaultScreenHeight = 1080','defaultScreenHeight = 1920').replace('1920, 1080, "Rpg3x Landscape"','1080, 1920, "Rpg3x Portrait"');s=s.replace('PlayerSettings.defaultScreenHeight = 1920;','PlayerSettings.defaultScreenHeight = 1920;\n        PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;\n        PlayerSettings.allowedAutorotateToPortrait = true;\n        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;\n        PlayerSettings.allowedAutorotateToLandscapeLeft = false;\n        PlayerSettings.allowedAutorotateToLandscapeRight = false;');p.write_text(s,encoding='utf8')
