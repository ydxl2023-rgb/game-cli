"""Prepare exact source-derived deployment UI inputs; only M imports assets into Unity."""
from pathlib import Path
import json,hashlib,importlib.util,copy
from PIL import Image
HERE=Path(__file__).resolve().parent
ROOT=HERE.parents[3]
OUT=HERE/'ui-input';OUT.mkdir(exist_ok=True)
p=ROOT/'tools/first-battle/fidelity/exact/decode_ui.py'
sp=importlib.util.spec_from_file_location('deployment_source',p);du=importlib.util.module_from_spec(sp);sp.loader.exec_module(du)
for pkg in ('hero','common','commonicon','charactericon'):du.load_package(pkg)
META={}
for p in (ROOT/'extracted-resources/fairygui').rglob('*.json'):
 r=json.loads(p.read_text(encoding='utf8'))
 if r.get('package_id') and r.get('metadata',{}).get('id') and p.with_suffix('.png').exists():
  key=(r['package_id'],r['metadata']['id'])
  if key in META:raise ValueError(('ambiguous image identity',key))
  META[key]=(p.with_suffix('.png'),r)
IMPORTS={};ASSETS={};GEOMETRY=[];ROOTS={}
sp=importlib.util.spec_from_file_location('deployment_base_source',ROOT/'tools/opening/audit_original_ui.py')
audit=importlib.util.module_from_spec(sp);sp.loader.exec_module(audit)
SLICES={}
for pkg in ('hero','common','commonicon','charactericon'):
 package=audit.package((ROOT/f'extracted-resources/assets/data/ui/atlas/{pkg}/{pkg}_fui.bytes').resolve(),set())
 for image in package['images']:
  if image.get('scaleOption')==1:
   x,y,w,h=image['scale9Grid']
   SLICES[(package['packageId'],image['id'])]=[x,image['height']-y-h,image['width']-x-w,y]

def digest(p):return hashlib.sha256(p.read_bytes()).hexdigest()
def component(pid,iid):
 row=du.ITEMS[pid][iid];result=du.component(row)
 # Actual pinned GearLook.AddStatus reads alpha, rotation, grayed, touchable.
 r=du.Reader(row['raw']);r.strings=row['strings'];assert r.seek(0,2)
 assert r.read('h')==len(result['children'])
 for child in result['children']:
  size=r.read('H');start=r.pos
  if r.seek(start,2):
   for _ in range(r.read('h')):
    length=r.read('H');end=r.pos+length;kind=r.read('B');ctrl=r.read('h')
    if kind==3:
     values={}
     def look():return dict(alpha=r.read('f'),rotation=r.read('f'),gray=bool(r.read('B')),touchable=bool(r.read('B')))
     for _ in range(r.read('h')):
      page=r.s()
      if page is not None:values[page]=look()
     default=look() if r.read('B') else None
     gear=next(g for g in child['gears'] if g['kind']==kind and g['controller']==ctrl)
     gear.update(values=values,default=default)
    r.pos=end
  r.pos=start+size
 return result
def getcomponent(name):
 return next((pid,r['id']) for pid,rs in du.ITEMS.items() for r in rs.values() if r['kind']==3 and r['name']==name)
def rootpivot(pid,iid):
 key=pid+'/'+iid
 if key in ROOTS:return ROOTS[key]['pivot']
 item=du.ITEMS[pid][iid];r=du.Reader(item['raw']);r.strings=item['strings'];assert r.seek(0,0)
 start=r.pos;w=r.read('i');h=r.read('i')
 limits=[r.read('i') for _ in range(4)] if r.read('B') else None
 pivot=[r.read('f'),r.read('f'),bool(r.read('B'))] if r.read('B') else [0,0,False]
 ROOTS[key]=dict(package=pid,itemId=iid,name=item['name'],size=[w,h],limits=limits,pivot=pivot,
  sourceRawSha256=hashlib.sha256(item['raw']).hexdigest(),block0Hex=item['raw'][start:r.pos].hex())
 return pivot

def node(name,kind,x,y,w,h,children=None):
 return dict(id=name,name=name,element=kind,rect=dict(x=round(x,5),y=round(y,5),width=round(w,5),height=round(h,5)),children=children or [])
def text(name,x,y,w,h,size=30,value='',color='#FFF5E4',align='left'):
 n=node(name,'Text',x,y,w,h);n['text']=dict(content=value,fontSize=round(size),alignment=align,color=color);return n

def asset(pid,iid,targets=(),name=None):
 key=(pid,iid);path,meta=META[key];name=name or pid+'_'+iid
 if key not in IMPORTS:
  if meta['crop_orientation']!='upright':raise ValueError(('unverified image orientation',key))
  out=OUT/(name+'.png');sprite=meta['sprite'];native=Image.new('RGBA',tuple(sprite['original_size']))
  with Image.open(path) as packed:native.alpha_composite(packed.convert('RGBA'),tuple(sprite['offset']))
  native.save(out)
  dest='Assets/Data/Widgets/Battle/Deployment/Images/'+name+'.png'
  IMPORTS[key]=dict(source=str(path.relative_to(ROOT)),sourceMetadata=str(path.with_suffix('.json').relative_to(ROOT)),
   sourceAssetID=meta['id'],sourceParentAssetID=meta['parent_asset_id'],sourceId=meta['source_id'],
   packageId=pid,itemId=iid,atlasAssetId=meta['atlas_texture_asset_id'],sourceSha256=digest(path),
   originalSize=sprite['original_size'],offset=sprite['offset'],output=str(out.relative_to(ROOT)),
   sha256=digest(out),destination=dest,border=SLICES.get(key,[0,0,0,0]),uses=[])
  ASSETS[key]=dict(id=name,file=str(out.resolve()),path=dest,usedBy=[])
 for target in targets:
  if target not in ASSETS[key]['usedBy']:ASSETS[key]['usedBy'].append(target)
  if target not in IMPORTS[key]['uses']:IMPORTS[key]['uses'].append(target)
 return IMPORTS[key]['destination']
def urlasset(url,targets=()):return asset(url[5:13],url[13:],targets)
def image(name,pid,iid,x,y,w,h):
 asset(pid,iid,[name]);return node(name,'Image',x,y,w,h)
def imageurl(name,url,x,y,w,h):return image(name,url[5:13],url[13:],x,y,w,h)

def emit(pid,iid,prefix,x,y,scale=1.5,controllers=None,rename=None):
 """Flatten static source child content with root pivots, scale pivots, loaders and selected gears."""
 c=component(pid,iid);rootpivot(pid,iid);controllers=controllers or {};rename=rename or {}
 pages={i:row['pages'][controllers.get(row['name'],0)][0] for i,row in enumerate(c['controllers'])}
 result=[]
 for i,original in enumerate(c['children']):
  child=copy.deepcopy(original)
  if not child.get('visible',True) or child['name'] in ('red','redDot'):continue
  if any(g['kind']==0 and pages[g['controller']] not in g['pages'] for g in child['gears']):continue
  source=du.ITEMS.get(child['package'],{}).get(child.get('source'))
  size=child.get('size',child.get('sourceSize',[source['width'],source['height']] if source else [0,0]))
  sx,sy=child.get('scale',[1,1]);cx=child['x'];cy=child['y'];pivot=child.get('pivot',[0,0,False])
  if source and source['kind']==3:pivot=rootpivot(child['package'],child['source'])
  name=rename.get(child['name'],prefix+'_'+str(i))
  childurl=child.get('loader',{}).get('url')
  for g in child['gears']:
   if g['kind']==7:childurl=g['values'].get(pages[g['controller']],g.get('default'))
   if g['kind']==3:
    look=g['values'].get(pages[g['controller']],g.get('default'))
    if look:child.update(look)
  if child['kind']==4 and childurl:
   meta=META[(childurl[5:13],childurl[13:])][1];native=meta['sprite']['original_size'];loader=child['loader']
   if loader['auto']:size=native[:]
   content=native[:]
   if loader['fill']:
    fx=size[0]/native[0];fy=size[1]/native[1]
    if loader['fill']==1:fx=fy=min(fx,fy)
    elif loader['fill']==2:fx=fy
    elif loader['fill']==3:fy=fx
    elif loader['fill']==5:fx=fy=max(fx,fy)
    if loader['shrink']:fx=min(fx,1);fy=min(fy,1)
    content=[native[0]*fx,native[1]*fy]
   ox=(size[0]-content[0])*(0 if loader['align']==0 else .5 if loader['align']==1 else 1)
   oy=(size[1]-content[1])*(0 if loader['vertical']==0 else .5 if loader['vertical']==1 else 1)
  else:content=size;ox=oy=0
  cx+=(-size[0]*pivot[0]*sx if pivot[2] else size[0]*pivot[0]*(1-sx))
  cy+=(-size[1]*pivot[1]*sy if pivot[2] else size[1]*pivot[1]*(1-sy))
  px=x+(cx+ox*sx)*scale;py=y+(cy+oy*sy)*scale
  w=content[0]*sx*scale;h=content[1]*sy*scale
  if source and source['kind']==3:
   nested=emit(child['package'],child['source'],name,px,py,scale*sx)
   result.extend(nested)
  elif child['kind']==0:
   n=image(name,child['package'],child['source'],px,py,w,h);result.append(n)
  elif child['kind']==4 and childurl:
   n=imageurl(name,childurl,px,py,w,h);result.append(n)
  elif child['kind'] in (6,7,8):
   f=child['textFormat'];rgba=f['color'];color='#'+''.join(f'{v:02X}' for v in rgba[:3])
   n=text(name,px,py,w,h,f['size']*scale,child.get('text') or '',color,
    ['left','center','right'][f['align']]);result.append(n)
  else:continue
  if child.get('alpha',1)!=1:n['sourceAlpha']=child['alpha']
  if 'imageColor' in child:n['sourceColor']=child['imageColor']
  if child.get('flip',0):n['sourceFlip']=child['flip']
  if child['kind'] in (6,7,8):n['sourceTextFormat']=child['textFormat']
  GEOMETRY.append(dict(target=name,package=pid,itemId=iid,sourceChildId=child['id'],sourceChild=child['name'],
    pivot=pivot,rect=n['rect'],loader=child.get('loader'),scale=child.get('scale',[1,1])))
 return result

def write(name,children,w,h):
 (OUT/(name+'.json')).write_text(json.dumps(dict(schemaVersion='1',uiName=name,
  referenceResolution=dict(width=w,height=h),nodes=[node(name,'Container',0,0,w,h,children)]),
  ensure_ascii=False,indent=2),encoding='utf8')

# Fixed source DeployHero status pages; the actual source auto-size body is populated at runtime.
pid,iid=getcomponent('DeployHero');c=component(pid,iid)
slot=[]
for group,status in [('Occupied',0),('Empty',1),('Locked',2),('NextUnlock',3)]:
 children=emit(pid,iid,group,0,0,controllers={'status':status})
 if group=='Occupied':
  children=[n for n in children if not n['id'].startswith('Occupied_6')]
  children.insert(1,node('BodyPosition','Container',0,0,0,0,[node('BodySize','Container',0,0,0,0,
   [node('Body','Image',0,0,0,0)])]))
  # The dynamic source trade component uses its actual original icon geometry.
  children=[n for n in children if not n['id'].startswith('Occupied_7')]
  children.append(node('TradeIcon','Image',89*1.5,72*1.5,35*1.5,34.3*1.5))
 if group=='NextUnlock':
  children=[n for n in children if n['element']!='Text']
  children.append(text('UnlockText',42,124.5,115.5,43.5,30,'','#FF2B2B'))
 else:children=[n for n in children if n['element']!='Text']
 slot.append(node(group,'Container',0,0,199.5,175.5,children))
slot.append(node('RemoveClick','Button',0,0,199.5,175.5))
write('UIBattleDeploymentSlot',slot,199.5,175.5)

# Owned HeroMainCom: current product only owns starting stars; unlocked, uncomposed, unlimited source pages.
pid,iid=getcomponent('HeroMainCom');rootpivot(pid,iid)
card=[node('CardFrame','Image',4.5,15,222,328.5),node('Half','Image',4.5,16.5,222,328.5),
 node('NameBacking','Image',15,240,201,91.5),node('TradeIcon','Image',87,4.5,60,58.5)]
levelpid,levelid=getcomponent('HeroLevel')
# Root pivot(.5,.5,true): placed at(31,51),scale.8, so native top-left=(3,23).
card.extend(emit(levelpid,levelid,'HeroLevel',4.5,34.5,1.2,rename={'title':'Level'}))
starurl='ui://g1d8o2bxppaebk343x'
for n,x in [('FirstStar',85.5),('SecondStar',118.5),('ThirdStar',151.5)]:
 card.append(node(n,'Container',x,273,60,60,[imageurl(n+'Icon',starurl,x,273,60,60)]))
card.append(text('NameText',75,246,87,39,27,'','#FFFFFF','left'))
card.extend(emit(*getcomponent('HeroPowerLabel'),'PowerLabel',10.5,355.5,rename={'title':'Power'}))
card.append(node('Selected','Container',0,0,231,397.5,[
 dict(image('SelectedShade','g1d8o2bx','pl1hbk34gq',1.5,6,222,339),sourceAlpha=0.5),
 image('SelectedCheck','g1d8o2bx','tapbbk34ae',85.5,150,70.5,58.5)]))
next(n for n in card if n['name']=='NameText')['sourceTextFormat']=next(n for n in component(pid,iid)['children'] if n['name']=='nameText')['textFormat']
write('UIBattleDeploymentHero',card,231,397.5)

# Product page keeps source top/bottom sections at width1.5; only the owned viewport stretches.
pageSource=component(*getcomponent('DeployHeroPage'));src={n['name']:n for n in pageSource['children']}
def sourceimage(name,original,x=None,y=None,w=None,h=None):
 n=src[original];s=n.get('size',n.get('sourceSize'));result=image(name,n['package'],n['source'],
  n['x']*1.5 if x is None else x,n['y']*1.5 if y is None else y,
  s[0]*1.5 if w is None else w,s[1]*1.5 if h is None else h)
 if n.get('alpha',1)!=1:result['sourceAlpha']=n['alpha']
 if 'imageColor' in n:result['sourceColor']=n['imageColor']
 if n.get('flip',0):result['sourceFlip']=n['flip']
 return result
page=[node('InputBlock','Image',0,0,1080,1920),sourceimage('Background','n3'),
 sourceimage('OwnedPanel','n1',y=880.5,h=828),node('Slots','Container',0,303,1080,568.5),
 sourceimage('DeploymentRibbon','n5'),text('DeploymentCount',787.5,180,250.5,43.5,30),
 text('EquipmentCount',630,232.5,408,39,25),sourceimage('TradeBacking','n16'),
 text('TradeLabel',25.5,825,135,43.5,30,'职业统计:'),
 sourceimage('OwnedFrame','n10',y=925.5,h=631.5),node('HeroViewport','Container',57,937.5,970.5,612,[node('Heroes','Container',57,937.5,970.5,612,
  [node('HeroesContent','Container',57,937.5,970.5,612)])]),
 text('Feedback',28.5,1518,1023,40.5,25)]
# Gold and gems consume original resource component geometry and their exact configured item icons.
items={r['Id']:r for r in json.loads((ROOT/'research/config-study/tables/tbitem.json').read_text(encoding='utf8'))}
for index,(item,name) in enumerate([(70001,'Gold'),(70008,'Gems')]):
 x=33+index*243
 page.extend(emit(*getcomponent('CommonRes'),name+'Res',x,39,rename={'title':name}))
 resourceName=items[item]['SmallIcon'].split('/')[-1]
 key=next(key for key,(_,meta) in META.items() if meta['package_name']=='CommonIcon' and meta['name']==resourceName)
 page.append(image(name+'Icon',*key,x,46.5,57,57))
for index,name in enumerate(['TankCount','CaptainCount','RangerCount','MageCount','HealerCount']):
 x=174+index*117
 icon=['o6gobk349v','o6gobk349u','o6gobk349x','o6gobk349y','o6gobk349z'][index]
 page.append(image(name+'Icon','p5rgfp2d',icon,x,820.5,52.5,51))
 page.append(text(name,x+64.5,825,52.5,43.5,30))
page.append(text('TradeTip',850.5,825,126,43.5,30,'','#B00000'))
page.append(node('TradeTipsClick','Button',988.5,810,66,70.5,
 emit(src['tradeTipsBtn']['package'],src['tradeTipsBtn']['source'],'TradeTips',988.5,810)))
# Six original profession filter buttons in source list order and default source sizes.
for index,name in enumerate(['All','Tank','Captain','Ranger','Mage','Healer']):
 x=28.5+index*127.5;y=1582.5
 normal=emit(*getcomponent('TradeSelectButton'),name+'Filter',x,y,controllers={'trade':index})
 selected=emit(*getcomponent('TradeSelectButton'),name+'Selected',x,y,controllers={'trade':index,'button':1})
 page.append(node(name+'Click','Button',x,y,132,100.5,normal+
  [node(name+'FilterSelection','Container',x,y,132,100.5,selected)]))
page.append(node('FastClick','Button',829.5,1591.5,202.5,90,
 emit(*getcomponent('DeployButton'),'Fast',829.5,1591.5)))
footerpid,footerid=getcomponent('HeroBottomTab');footer=component(footerpid,footerid)
footerChildren=[]
for n in footer['children']:
 if n['name']=='n25':footerChildren.append(image('FooterBacking',n['package'],n['source'],0,1708.5,1080,211.5))
 if n['name']=='backBtn':footerChildren.append(node('CloseClick','Button',28.5,1758,121.5,100.5,
  emit(n['package'],n['source'],'Back',28.5,1758)))
# Source pageList's three tabs retain native icons/labels. Unsupported detail/pets submit pending feedback.
tabItems=next(n for n in footer['children'] if n['name']=='pageList')['listItems']
for index,(name,item) in enumerate(zip(['DeployTab','HeroesTabClick','PetsTabClick'],tabItems)):
 x=177+index*172.5;y=1714.5
 children=emit(*getcomponent('CommonPageTabButton'),name,x,y,controllers={'button':1 if index==0 else 0,'lock':1 if index==2 else 0})
 children=[n for n in children if n['element']!='Text']
 children.append(text(name+'Label',x+9,y+108,157.5,54,39,item['title'],'#FFFFFF' if index==0 else '#D3C29C',align='center'))
 if item['icon']:
  # Retain original loader scale-match-width and center/bottom alignment.
  meta=META[(item['icon'][5:13],item['icon'][13:])][1];w,h=meta['sprite']['original_size'];factor=90/w
  children.append(imageurl(name+'Icon',item['icon'],x+40.5,y+15+96-h*factor,90,h*factor))
 footerChildren.append(node(name,'Button',x,y,172.5,202.5,children))
page.append(node('Footer','Container',0,1708.5,1080,211.5,footerChildren))
for name,original in [('DeploymentCount','deployNum'),('TradeLabel','n17'),('TradeTip','tradeTipsTxt')]:
 next(n for n in page if n['name']==name)['sourceTextFormat']=src[original]['textFormat']
countFormat=next(n for n in component(*getcomponent('TradeLabel'))['children'] if n['name']=='title')['textFormat']
for name in ['TankCount','CaptainCount','RangerCount','MageCount','HealerCount']:
 next(n for n in page if n['name']==name)['sourceTextFormat']=countFormat
write('UIBattleDeployment',page,1080,1920)

# Dynamic quality, body and half assets use original tbhero identities and actual controller URL pages.
heroes=json.loads((HERE/'hero-resource-inputs.json').read_text(encoding='utf8'))['heroes']
cardSource=component(*getcomponent('HeroMainCom'))
frame=next(n for n in cardSource['children'] if n['name']=='bg')['gears'][0]['values']
namebg=next(n for n in cardSource['children'] if n['name']=='n40')['gears'][0]['values']
appearances=[]
for row in heroes:
 quality=str(row['HeroQuality']['value']);identity=row['ID']
 values={}
 for field in ['BodyIcon','HalfIcon']:
  path=ROOT/row['localSourceObjects'][field][0]['path'];meta=json.loads(path.with_suffix('.json').read_text(encoding='utf8'))
  values[field]=asset(meta['package_id'],meta['metadata']['id'],[f'hero:{identity}/{field}'])
  if field=='BodyIcon':values['bodyNativeSize']=meta['sprite']['original_size']
 values.update(id=identity,cardFrame=urlasset(frame[quality],[f'hero:{identity}/quality']),
  nameBacking=urlasset(namebg[quality],[f'hero:{identity}/nameBacking']))
 appearances.append(values)
# Common materials contain targets across separate authored prefabs; each importer ignores absent targets.
for name in ['UIBattleDeployment','UIBattleDeploymentSlot','UIBattleDeploymentHero']:
 data=json.loads((OUT/(name+'.json')).read_text(encoding='utf8'));names=set()
 def walk(n):
  names.add(n['id'])
  for c in n['children']:walk(c)
 walk(data['nodes'][0]);assets=[]
 for a in ASSETS.values():
  targets=[n for n in a['usedBy'] if n in names]
  if targets:assets.append(dict(a,usedBy=targets))
 (OUT/(name+'.materials.json')).write_text(json.dumps(dict(schemaVersion='1',uiName=name,assets=assets),indent=2),encoding='utf8')
(OUT/'imports.json').write_text(json.dumps(list(IMPORTS.values()),indent=2),encoding='utf8')
(OUT/'bindings.json').write_text(json.dumps(dict(appearances=appearances,roots=list(ROOTS.values()),geometry=GEOMETRY,
 sourcePage='ui://e31fc1kb878fbk34e8',sourceSlot='ui://e31fc1kb878fbk34ee',sourceCard='ui://g1d8o2bxu8iy2g',
 sourcePackages=du.PACKAGES,adaptation=dict(reference=[1080,1920],scale=1.5,viewportTop=937.5,
 viewportBottom=370.5,footerHeight=211.5,sourceHeight=2340,compressedOnlyMiddle=420)),indent=2),encoding='utf8')
print(json.dumps(dict(prefabs=3,imports=len(IMPORTS),appearances=len(appearances),output=str(OUT))))
