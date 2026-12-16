"""Resolve the supplied Lord packages using the project's FairyGUI readers."""
from pathlib import Path
import sys, json, hashlib
import UnityPy
here=Path(__file__).resolve().parent
root=here.parents[2]
sys.path.insert(0,str(root/'tools/first-battle/fidelity/exact'))
import decode_ui as ui
from fairy_catalog import parse, Reader
from opening.audit_original_ui import package
tmp=root/'client/Library/GameCLI/StatueSource'
src=root/'client/Library/GameCLI/Continuous/cache106'
atlas='extracted-resources/assets/data/ui/atlas/'
sha=lambda p:hashlib.sha256(p.read_bytes()).hexdigest()
bundle={}
for name in ('lord',):
    path=next(src.glob('assets_data_ui_atlas_'+name+'_*.bundle'))
    out=tmp/atlas/name
    out.mkdir(exist_ok=True,parents=True)
    bundle[name]=dict(file=path.name,sha256=sha(path),objects={})
    for obj in UnityPy.load(str(path)).objects:
        key=obj.peek_name().lower()
        if obj.type.name=='TextAsset':
            (out/(key+'.bytes')).write_bytes(obj.read().m_Script.encode('utf8','surrogateescape'))
        elif obj.type.name=='Texture2D':
            obj.read().image.save(out/(key+'.png'))
        bundle[name]['objects'][key]=obj.path_id
    ui.ROOT=tmp
    ui.load_package(name)
ui.ROOT=root
for name in ('main','common','commonicon','functionicon','equipmenticon','hero','charactericon','commonbattle'):
    ui.load_package(name)

def layout(row):
    c=ui.component(row)
    b=Reader(row['raw'])
    b.strings=row['strings']
    if b.seek(0,2):
        assert b.read('h')==len(c['children'])
        for child in c['children']:
            n=b.read('H')
            start=b.pos
            if child['kind']==9 and b.seek(start,4):
                b.read('h')
                child['controllers']={b.s():b.s() for _ in range(b.read('h'))}
                child['properties']=[[b.s(),b.read('h'),b.s()] for _ in range(b.read('h'))]
            if child['kind']==9 and b.seek(start,6):
                t=b.read('B')
                if t in (11,12):
                    child['override']=[b.s() for _ in range(4 if t==12 else 2)]
                if t==13:
                    child['options']=[]
                    for _ in range(b.read('h')):
                        length=b.read('H')
                        end=b.pos+length
                        child['options'].append(b.s())
                        b.pos=end
            b.pos=start+n
    return c

components={}
for pid,rows in ui.ITEMS.items():
    pkg=ui.PACKAGES[pid]['name']
    for row in rows.values():
        if row['kind']==3 and pkg in ('Main','Lord','Common'):
            components[row['name']]=layout(row)
(tmp/'all.json').write_text(json.dumps(components,ensure_ascii=False),encoding='utf-8')

def lookup(url):
    return ui.ITEMS.get(url[5:13],{}).get(url[13:],{}) if url else {}
def table(name):
    return json.loads((root/f'research/config-study/tables/tb{name}.json').read_text(encoding='utf-8-sig'))
names='''MansionFuncBtnsPanel MansionFunctionBtn LordMainPage StatueMainCom StatueEquipAndRuneCom
StatueStrengthenCom StatueUpgradeCom StatueDetailCom StatueDetailButtonsCom StatueDetailBaseAttrsCom
StatueDetailAdditiveAttrsCom StatueDetailPage StatueChangePage DecomposeStatuePage AttributeCheckPage
AttributeCheckPanel1 CommonComponentTab StatueItem CommonStatue ItemTier DecomposeButton CommonButton
CommonButtonBig BackButton KindComboBox KindComboBox_popup KindComboBox_item ResCom SmallAttributeCom AttributeCom AttributeCell RedDot
MultiSelectStatueCom SelectEquipStatueCom TipsBar btnCloseDown StatuePreviewPage'''.split()
names+=[f'StatueSlotCom{i}' for i in range(1,6)]
components={k:components[k] for k in names}
urls={}
needed={x['Icon'].split('/')[-1] for x in table('totem')}
needed.update(['Function_22','Function_8','Statue_Item_1','common_title_25_1'])
def image(url):
    row=lookup(url)
    if row.get('kind')==0:
        urls[url]=row['name']
        needed.add(row['name'])
for key,c in components.items():
    for n in c['children']:
        if n['kind']==0:needed.add(n['sourceName'])
        image(n.get('loader',{}).get('url'))
        for e in n.get('listItems',[]):image(e.get('icon'))
        for v in n.get('override',[]):image(v)
        for g in n['gears']:
            if g['kind']==7:
                for v in [g['default'],*g['values'].values()]:image(v)
images={}
for pid,info in ui.PACKAGES.items():
    key=info['name'].lower()
    path=(tmp if key in bundle else root)/atlas/key/(key+'_fui.bytes')
    sprites={a['item_id']:a for a in parse(path)['sprites']}
    items=package(path,[])['images']
    for item in items:
        name=item['name']
        if (name=='Statue_Item_1' or name.startswith('shengyin_')) and key!='equipmenticon':continue
        if name.startswith('Function_') and key!='functionicon':continue
        if name in images or (name not in needed and not name.startswith('Anim_Fire_')):continue
        sprite=sprites[item['id']]
        srcfile=path.parent/(key+'_'+ui.ITEMS[pid][sprite['atlas_id']]['file'])
        assert srcfile.is_file(),srcfile
        dest='Assets/Data/Widgets/Common/Icons/'+name+'.png'
        if key in bundle:dest='Assets/Data/Widgets/Statue/Images/'+name+'.png'
        if name in ['Function_22','Function_8']:dest='Assets/Data/Widgets/Home/Unlock/'+name+'.png'
        border=[0]*4
        if 'scale9Grid' in item:
            x,y,w,h=item['scale9Grid']
            border=[x,item['height']-y-h,item['width']-x-w,y]
        images[name]=dict(**sprite,src=srcfile.relative_to(root).as_posix(),destination=dest,border=border,package=key)
print('unresolved',needed-images.keys(),'rotated',[k for k,v in images.items() if v['rotated']])
assert not needed-images.keys() and not any(v["rotated"] for v in images.values())

result=dict(bundle=bundle,components=components,urls=urls,images=images)
(here/'source.json').write_text(json.dumps(result,ensure_ascii=False,indent=1)+'\n',encoding='utf-8')
print(len(images))

