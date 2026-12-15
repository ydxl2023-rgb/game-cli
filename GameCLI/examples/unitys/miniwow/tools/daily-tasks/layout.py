"""Translate the supplied FairyGUI package records into UnityCLI layout inputs."""
import sys,json,hashlib,os
from pathlib import Path
here=Path(__file__).resolve().parent
root=here.parents[1]
sys.path.insert(0,str(root/'tools/first-battle/fidelity/exact'))
import decode_ui as d
from opening.audit_original_ui import package
for p in ('fund','common','commonicon'):
    d.load_package(p)
fund='sozyngbc'
names=['FundTaskMainPage','DailyTaskType2Page','DailyTaskCom','DailyTaskProgressBar','DailyRewardBox']
layout={n:d.component(next(v for v in d.ITEMS[fund].values() if v['name']==n)) for n in names}
def write(n,obj):
    (here/n).write_text(json.dumps(obj,ensure_ascii=False,indent=2),'utf8')
write('layout.json',layout)
sources={}
def sprite(name,p='Common',alias=None):
    key=alias or name
    src=next((root/'extracted-resources/fairygui'/p).rglob(name+'.png'))
    path=root/'extracted-resources/assets/data/ui/atlas'/p.lower()/(p.lower()+'_fui.bytes')
    img=next(i for i in package(path,[])['images'] if i['name']==name)
    border=[0]*4
    if 'scale9Grid' in img:
        x,y,w,h=img['scale9Grid']
        border=[x,img['height']-y-h,img['width']-x-w,y]
    sources[key]=dict(id=key,file=Path(os.path.relpath(src,here)).as_posix(),
        path='Assets/Data/Widgets/DailyTask/Images/'+key+'.png',spriteBorder=border,
        sha256=hashlib.sha256(src.read_bytes()).hexdigest())
    return key
def node(name,x,y,w,h,kind='container',art=None,children=None):
    return dict(id=name,name=name,element=kind,rect=dict(x=x*1.5,y=y*1.5,width=w*1.5,height=h*1.5),
        style=dict(sprite=art or '',color='#FFFFFFFF' if art else '#FFFFFF00',imageType='Sliced' if art and any(sources[art]['spriteBorder']) else 'Simple'),
        children=children or [])
def label(name,x,y,w,h):
    return node(name,x,y,w,h,'text')
def save(n,w,h,items):
    dims=dict(width=int(w*1.5),height=int(h*1.5))
    write(n+'.json',dict(uiName=n,referenceResolution=dims,nodes=items))
    write(n+'.assets.json',dict(uiName=n,referenceResolution=dims,assets=list(sources.values())))
    sources.clear()
row=[node('RowBackground',0,0,573,188,'image',sprite('common_bg_11')),
     node('Stripe',13,8,554,50,'image',sprite('mail_bg_1','Fund')),
     label('Description',27,13,424,36),label('Progress',471,13,85,36),
     node('Rewards',33,71,324,163)]
for key,art in [('Jump','common_button_2'),('Receive','common_button_5')]:
    row.append(node(key+'Visible',360,69,157.5,83.25,children=[
        node(key+'Click',360,69,157.5,83.25,'button',sprite(art)),label(key+'Label',362,77,154,57)]))
row.append(node('Claimed',418,84,88,69,children=[node('Stamp',428,84,71,69,'image',sprite('common_bg_11_2')),label('Done',418,97,88,39)]))
save('UIDailyTaskRow',573,188,row)
page=[node('Snapshot',0,0,720,1560),node('CloseClick',0,0,720,1560,'button')]
for i,dy in [(0,0),(1,276)]:
    for c in layout[names[i]]['children']:
        if c['kind']!=0: continue
        w,h=c.get('size',c['sourceSize'])
        sx,sy=c.get('scale',[1,1])
        key=sprite(c['sourceName'],d.PACKAGES[c['package']]['name'])
        page.append(node(key,c['x'],c['y']+dy,w*sx,h*sy,'image',key))
page.extend([node('Track',97,538,550,22,'image',sprite('dt_bg_4','Fund')),
    node('ProgressFill',99,540,546,18,'image',sprite('dt_bg_5','Fund')),
    node('ScoreClick',53,482,108,110,'button',sprite('big_dt','Fund')),
    label('Score',71,559,70,29),label('RefreshTime',111,289,270,26),
    node('Tasks',73,601,573,641),label('Dismiss',230,1390,260,34)])
for i in range(3):
    page.append(node('Box'+str(i),135,499,80,74,'button',sprite('Chest_icon_2','Fund'),[label('Threshold'+str(i),135,568,80,29)]))
for a in ['Chest_icon_2_0','Chest_icon_5','Chest_icon_5_0']:sprite(a,'Fund')
sprite('big_dt','CommonIcon','ScoreItem')
sprite('common_icon_5_8')
save('UIDailyTask',720,1560,page)
