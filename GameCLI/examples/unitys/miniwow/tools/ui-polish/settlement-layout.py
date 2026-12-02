"""Build the original village popup from recovered sprites and video 07:14 geometry."""
from pathlib import Path
import json
import hashlib
ROOT = Path(__file__).resolve().parents[2]
OUT = Path(__file__).parent
catalog = {}
for path in (ROOT/'extracted-resources/fairygui').rglob('*.png'):
    catalog[path.stem] = path

def node(name, kind, x, y, w, h, children=None):
    return dict(id=name, name=name, element=kind,
                rect=dict(x=x,y=y,width=w,height=h),children=children or [])

def label(name,x,y,w,h,size=42):
    result=node(name,'Text',x,y,w,h)
    result['text']=dict(content='',fontSize=size,alignment='center',color='#FFF5E4')
    return result

bindings={}
def art(name,resource,x,y,w,h,kind='Image',children=None):
    bindings.setdefault(resource,[]).append(name)
    return node(name,kind,x,y,w,h,children)

children=[art('Panel','common_bg_9',51,78,978,1735.5),
    label('Title',350,111,380,74,54),
    art('RankBack','guild_bg_1',96,214.5,894,454.5),
    art('Arrow','guild_icon_5',517.5,399,46.5,81),
    node('CurrentRank','Image',162,291,318,318),node('CurrentLevel','Image',270,406.5,99,100.5),
    art('CurrentNameBack','guild_icon_4',156,636,325.5,84),
    node('CurrentName','Image',184.5,654,268.5,48),
    node('NextVisible','Container',0,0,1080,1920,[
        node('NextRank','Image',598.5,291,318,318),node('NextLevel','Image',708,406.5,99,100.5),
        art('NextNameBack','guild_icon_4',595.5,636,325.5,84),
        node('NextName','Image',631.5,654,268.5,48)]),
    art('DetailsBack','common_bg_8',103.5,750,873,823.5),
    art('PreviewBack','common_bg_6_7',117,762,844.5,66),
    label('PreviewTitle',400,757.5,280,63),
    art('RequirementsBack','common_bg_6_7',117,1213.5,844.5,66),
    label('RequirementsTitle',400,1209,280,63),
    label('Requirement',147,1320,710,75,36),
    node('RequirementMet','Container',855,1320,79.5,60,[art('Check','common_icon_4',855,1320,79.5,60)]),
    art('UpgradeClick','common_button_3',327,1593,420,166.5,'Button',[
        label('UpgradeLabel',350,1610,374,65,54),art('GoldIcon','small_gold',451.5,1680,57,57),
        label('Cost',513,1674,160,66,42)]),
    label('Feedback',150,1770,780,55,30),
    art('CloseClick','common_button_1',480,1872,120,127.5,'Button')]
for slot in range(1,4):
    x=120+(slot-1)*282
    card=[art(f'Benefit{slot}Back','common_bg_11',x,846,270,348),
          art(f'Benefit{slot}Decor','common_bg_11_4',x+33,879,204,204),
          node(f'Benefit{slot}Icon','Image',x+72,907.5,129,138),
          label(f'Benefit{slot}Text',x+15,1110,240,60,33)]
    if slot==3:
        children.append(node('Benefit3Visible','Container',x,846,270,348,card))
    else:
        children+=card
root=node('UIHomeSettlement','Container',0,0,1080,1920,[
    node('Shade','Image',0,0,1080,1920),node('PopupContent','Container',0,0,1080,1920,children)])
layout=dict(schemaVersion='1',uiName='UIHomeSettlement',referenceResolution=dict(width=1080,height=1920),nodes=[root])
assets=[]
imports=json.loads((OUT/'settlement-imports.json').read_text(encoding='utf8'))
for name,uses in bindings.items():
    source=catalog[name]
    target='Assets/Data/Widgets/Home/Settlement/'+name+'.png'
    assets.append(dict(id=name,file='../../'+source.relative_to(ROOT).as_posix(),path=target,usedBy=uses))
    imports.append(dict(source=source.relative_to(ROOT).as_posix(),destination=target,
                        sha256=hashlib.sha256(source.read_bytes()).hexdigest(),use=uses))
(OUT/'UIHomeSettlement.json').write_text(json.dumps(layout,ensure_ascii=False,indent=2),encoding='utf8')
(OUT/'UIHomeSettlement.materials.json').write_text(json.dumps(dict(schemaVersion='1',uiName='UIHomeSettlement',assets=assets),ensure_ascii=False,indent=2),encoding='utf8')
(OUT/'settlement-imports.json').write_text(json.dumps(imports,ensure_ascii=False,indent=2),encoding='utf8')
