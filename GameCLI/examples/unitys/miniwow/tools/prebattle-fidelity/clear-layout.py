"""Author the original resource-free operation subtree, independently of the fire button."""
import json
from pathlib import Path
OUT=Path(__file__).parent
def node(name,kind,x,y,w,h,children=None):
    return dict(id=name,name=name,element=kind,rect=dict(x=x,y=y,width=w,height=h),children=children or [])
def text(name,x,y,w,h):
    n=node(name,'Text',x,y,w,h)
    n['text']=dict(content='',fontSize=33,alignment='center',color='#FFFFFF')
    return n
operation=node('DryOperation','Container',0,0,117,124.5,[
    node('ClearClick','Button',0,0,117,115.5,[text('ClearLabel',22.5,31.5,72,48)]),
    node('OperationArrow','RawImage',-42,-201,192,240),
    node('ClearHint','Container',-403.5,0,403.5,76.5,[
        node('OperationHintBackground','Image',-403.5,0,403.5,76.5),
        text('OperationHint',-354,18,303,48)])])
layout=dict(schemaVersion='1',uiName='UIClearOperation',referenceResolution=dict(width=1080,height=1920),
            nodes=[node('UIClearOperation','Container',0,0,1080,1920,[operation])])
assets=[]
for name,file in [('ClearClick','Building/images/hub_button_15_1.png'),('OperationHintBackground','Guide/Images/hub_bg_23.png')]:
    assets.append(dict(id=name,file='../../extracted-resources/fairygui/'+file,
                       path='Assets/Data/Widgets/Opening/Opening/'+Path(file).name,usedBy=[name]))
(OUT/'clear-ui.json').write_text(json.dumps(layout),encoding='utf8')
(OUT/'clear-materials.json').write_text(json.dumps(dict(schemaVersion='1',uiName='UIClearOperation',assets=assets)),encoding='utf8')
