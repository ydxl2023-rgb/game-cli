from pathlib import Path
import json,hashlib
root=Path.cwd();out=root/'tools/growth-capability-batch/b';records={}
for p in (root/'extracted-resources/fairygui').rglob('*.json'):
 r=json.loads(p.read_text(encoding='utf8'))
 if p.with_suffix('.png').exists():records[(r.get('package_name'),r.get('name'))]=(p.with_suffix('.png'),r)
def node(name,element,x,y,w,h,children=None):return dict(id=name,name=name,element=element,rect=dict(x=x,y=y,width=w,height=h),children=children or [])
def image(name,x,y,w,h):return node(name,'Image',x,y,w,h)
def text(name,x,y,w,h,size=36,value=''):
 r=node(name,'Text',x,y,w,h);r['text']=dict(content=value,fontSize=size,alignment='center',color='#F6DAA7');return r
panel=node('Panel','Container',0,627,1080,624,[image('PanelBack',0,82.5,1080,615),image('PanelGlow',0,85.5,1080,424.5),image('PanelRibbon',1.5,22.5,1077,130.5),text('PanelTitle',415.5,51,249,61.5,45,'\u5347\u7ea7\u6210\u529f')])
page=node('UIBlacksmithUpgrade','Container',0,0,1080,1920,[node('CloseClick','Button',0,0,1080,1920),panel,text('PreviousLevel',211.5,799.5,235.5,63,45),text('NextLevel',639,799.5,235.5,63,45),image('Arrow',526.5,819,42,27),node('Recipes','Container',0,912,1080,235.5,[node('RecipeViewport','Container',0,0,1080,235.5,[node('RecipeContent','Container',0,0,1080,235.5)])]),text('CloseHint',409.5,1788,258,51,36,'\u70b9\u51fb\u7a7a\u767d\u5904\u5173\u95ed')])
entry=node('UIBlacksmithUpgradeEntry','Container',0,0,180,184.5,[image('QualityFrame',0,0,180,184.5),image('Icon',12,12,156,156),text('Tier',89,138,85,36,26)])
for name,obj in [('UIBlacksmithUpgrade',page),('UIBlacksmithUpgradeEntry',entry)]:
 d=dict(schemaVersion='1',uiName=name,referenceResolution=dict(width=1080,height=1920),nodes=[obj]);(out/(name+'.json')).write_text(json.dumps(d,ensure_ascii=True,indent=2),encoding='utf8')
materials={};imports=[]
for resource,nodeName in [('common_bg_26','PanelBack'),('common_bg_26_0','PanelGlow'),('common_title_14_11','PanelRibbon'),('common_icon_3_2','Arrow')]:
 p,r=records[('Common',resource)];dest='Assets/Data/Widgets/Blacksmith/Upgrade/'+resource+'.png';materials.setdefault('UIBlacksmithUpgrade',[]).append(dict(id=resource,file='../../../'+p.relative_to(root).as_posix(),path=dest,usedBy=[nodeName]));imports.append(dict(source=p.relative_to(root).as_posix(),destination=dest,assetId=r['id'],sha256=hashlib.sha256(p.read_bytes()).hexdigest()))
for id in [110101,110102,110103,110104,110105]:
 p,r=records[('EquipmentIcon','Equipment_'+str(id))];imports.append(dict(source=p.relative_to(root).as_posix(),destination='Assets/Data/Widgets/Common/Icons/'+p.name,assetId=r['id'],sha256=hashlib.sha256(p.read_bytes()).hexdigest()))
for resource in ['common_bg_22']:
 p,r=records[('Common',resource)];imports.append(dict(source=p.relative_to(root).as_posix(),destination='Assets/Data/Widgets/Common/Icons/'+p.name,assetId=r['id'],sha256=hashlib.sha256(p.read_bytes()).hexdigest()))
item=json.loads((out/'configuration-contract.json').read_text(encoding='utf8'))['sheets']['BlacksmithMaterial'][0];p,r=next((p,r) for (_,name),(p,r) in records.items() if name==Path(item['IconPath']).stem);imports.append(dict(source=p.relative_to(root).as_posix(),destination=item['IconPath'],assetId=r['id'],sha256=hashlib.sha256(p.read_bytes()).hexdigest()))
for name,assets in materials.items():(out/(name+'.materials.json')).write_text(json.dumps(dict(schemaVersion='1',uiName=name,assets=assets),ensure_ascii=True,indent=2),encoding='utf8')
(out/'imports.json').write_text(json.dumps(imports,ensure_ascii=True,indent=2),encoding='utf8')
geometry=[]
for id in [110001,110002,110003,110004,110005,110101,110102,110103,110104,110105]:
 p,r=records[('EquipmentIcon','Equipment_'+str(id))];geometry.append(dict(path='Assets/Data/Widgets/Common/Icons/'+p.name,source=p.relative_to(root).as_posix(),assetId=r['id'],originalSize=r['sprite']['original_size'],offset=r['sprite']['offset']))
(out/'sprite-layout.json').write_text(json.dumps(geometry,indent=2),encoding='utf8')
# Convert only decoded source alpha/scale tracks into the existing native animation tool's input format.
tracks=[]
for file,mapping in [('ShopUpgradePage-animation-source.json',{0:'Shade',1:None,2:'PreviousLevel',3:'NextLevel',4:'Arrow',5:'CloseHint',6:'CloseClick',7:'Recipes'}),('RewardPanel-animation-source.json',{0:'PanelBack',1:'PanelGlow',2:'PanelRibbon',3:'PanelTitle'})]:
 for source in json.loads((out/file).read_text(encoding='utf8'))['transitions'][0]['items']:
  target=mapping.get(source['target'])
  if target is None:continue
  row={k:v for k,v in source.items() if k not in ['start','end','target']};row['name']=target
  if 'duration' in source:row['from']=source['start'];row['to']=source['end']
  else:row['value']=source['start']
  tracks.append(row)
(out/'upgrade-animation.json').write_text(json.dumps({'name':'in','items':tracks},indent=2),encoding='utf8')
print('Prepared formal UGUI page, reusable icon cell, source imports and original alpha/scale tracks')
