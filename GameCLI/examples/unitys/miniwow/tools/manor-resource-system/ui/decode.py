"""Resolve the supplied Manor and Lord packages using the project's FairyGUI readers."""
from pathlib import Path
import sys, json, hashlib
import UnityPy
here=Path(__file__).resolve().parent
root=here.parents[2]
sys.path.insert(0,str(root/'tools/first-battle/fidelity/exact'))
import decode_ui as ui
from fairy_catalog import parse, Reader
from opening.audit_original_ui import package
tmp=here/'cache'
src=root/'client/Library/GameCLI/Continuous/cache106'
atlas='extracted-resources/assets/data/ui/atlas/'
sha=lambda p:hashlib.sha256(p.read_bytes()).hexdigest()
bundle={}
for name in ('manor','lord'):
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



def table(name):
    return json.loads((root/f'research/config-study/tables/tb{name}.json').read_text(encoding='utf-8-sig'))

components={}
images={}
urls={}
unresolved=set()
selected=set()
by_name={p['name']:pid for pid,p in ui.PACKAGES.items()}
by_url={f"ui://{ui.PACKAGES[pid]['name']}/{r['name']}":r for pid,rows in ui.ITEMS.items() for r in rows.values()}

def include(row):
    pid=row['package']
    item=row['id']
    if (pid,item) in selected:
        return
    selected.add((pid,item))
    if row['kind']!=3:
        return
    c=layout(row)
    name=row['name']
    if name in components:
        name=ui.PACKAGES[pid]['name']+'/'+name
    components[name]=c
    if name=='MainPage':
        c['children']=[n for n in c['children'] if n['name']=='WorldBtn']
        assert c['children']
    for n in c['children']:
        if n['source']:
            link('ui://'+n['package']+n['source'])
        link(n.get('loader',{}).get('url'))
        link(n.get('template'))
        for e in n.get('listItems',[]):
            for key in ('icon','url','selectedIcon'):
                link(e.get(key))
        for v in n.get('override',[]):
            link(v)
        if name in ('FatigueCom','StoneOutputLabel'):
            for _,_,url in n.get('properties',[]):
                link(url)
        for g in n['gears']:
            if g['kind']==7:
                for v in [g['default'],*g['values'].values()]:
                    link(v)

def link(url):
    if url and url.startswith('ui://'):
        row=by_url.get(url) or ui.ITEMS.get(url[5:13],{}).get(url[13:])
        if row:
            urls[url]=row['name']
            include(row)
        else:
            unresolved.add(url)

for page in """ManorMainPage ManorResDetailPage ManorResWorkerPage ManorResourceCom ManorQueuePage ManorRecallPage
ManorResRefreshPage ManorUpLvPage ManorLvDetailPage ManorRewardPage ManorFatiguePage ManorAttrBuffPage
ManorWorkerBagPage ManorWorkerInfoPage""".split():
    link('ui://Manor/'+page)
link('ui://Main/MainPage')
link('ui://Common/CommonCheckBox')
link('ui://Common/CommonDescBubble')
link('ui://Manor/dot')
link('ui://Common/ManorResourceNoticeCom')
for row in ui.ITEMS[by_name['Lord']].values():
    if row['kind']==3 and row['name'].startswith('Aura'):
        include(row)
for t in ('manorworkers','manorresource','manorclothes','manorfunction'):
    for row in table(t):
        if t=='manorfunction' and row['ID']['name'] not in ('Aura','Worker'):
            continue
        link(row['Icon'])
        link(row.get('Head'))
materials={n['Id'] for row in table('aura') for n in row['UpgradeNeed']}
materials.update(n['ItemID'] for row in table('manorresource') for n in row['DropItemNum'])
materials.update([83028,70001,81001,83035,70062,70064,84001])
plunder='--plunder' in sys.argv
if plunder:
    link('ui://Manor/newterr_icon_8')
    for page in ('ManorLootPage','ManorCollectHelpPage','ManorCheckPage','ManorPowerCardPage',
                 'ManorLogPage','ManorCardAnimPage'):
        link('ui://Manor/'+page)
        assert page in components
    materials.update([83023,83024,83025])
    for row in table('manorresource'):
        link(row['LootIcon'])
        link(row['SpecialIcon'])
for row in table('item'):
    if row['Id'] in materials:
        link(row['Icon'])
        link(row['SmallIcon'])
for pid,info in ui.PACKAGES.items():
    key=info['name'].lower()
    path=(tmp if key in bundle else root)/atlas/key/(key+'_fui.bytes')
    sprites={a['item_id']:a for a in parse(path)['sprites']}
    for item in package(path,[])['images']:
        if (pid,item['id']) not in selected:
            continue
        name=item['name']
        sprite=sprites[item['id']]
        srcfile=path.parent/(key+'_'+ui.ITEMS[pid][sprite['atlas_id']]['file'])
        assert srcfile.is_file(),srcfile
        dest='Assets/Data/Widgets/Common/Icons/'+name+'.png'
        if key in bundle:
            dest='Assets/Data/Widgets/Manor/Images/'+name+'.png'
        border=[0]*4
        if 'scale9Grid' in item:
            x,y,w,h=item['scale9Grid']
            border=[x,item['height']-y-h,item['width']-x-w,y]
        assert name not in images,name
        images[name]=dict(**sprite,src=srcfile.relative_to(root).as_posix(),destination=dest,border=border,package=key)

def original(pattern):
    path,=src.glob(pattern+'.bundle')
    bundle[pattern]=dict(file=path.name,sha256=sha(path))
    return UnityPy.load(str(path))

def texture(obj):
    name=obj.peek_name()
    path=tmp/(name+'.png')
    obj.read().image.save(path)
    images[name]=dict(src=path.relative_to(root).as_posix(),destination='Assets/Data/Widgets/Manor/Images/'+path.name,
                      border=[0]*4,pathId=str(obj.path_id))

for obj in original('assets_data_ui_background_zhufu_bg_1_*').objects:
    if obj.type.name=='Texture2D':
        texture(obj)
for obj in original('assets_data_scenes_manor_textures_*').objects:
    if obj.type.name=='Texture2D' and obj.peek_name() in ('s_ld_01_bg','s_ld_01_xian_1','s_ld_01_xian_2'):
        texture(obj)
scene=original('assets_data_scenes_manor_466*')
objects={o.path_id:o for o in scene.objects}
nodes={i:o.read() for i,o in objects.items() if o.type.name=='Transform'}
def node_name(node):
    return objects[node.m_GameObject.path_id].peek_name()
def xyz(v):
    return [round(v.x,6),round(v.y,6),round(v.z,6)]
camera=next(o for o in scene.objects if o.type.name=='Camera').read_typetree()
assert camera['orthographic']
lines=[]
for i in range(6):
    way=next(t for t in nodes.values() if node_name(t)=='xian_'+str(i))
    line=dict(index=i)
    for child in way.m_Children:
        t=nodes[child.path_id]
        key=node_name(t)
        if key in ('start','end'):
            line[key]=xyz(t.m_LocalPosition)
            line[key+'Scale']=xyz(t.m_LocalScale)
    assert 'start' in line and 'end' in line
    lines.append(line)
models=[]
workers=table('manorworkers')
if plunder:
    workers.append(dict(Model='lingdi_dafeika_1',ID=83024))
for row in workers:
    name=row['Model'].split('/')[0]
    env=original('assets_data_spines_'+name+'_*')
    out=tmp/'models'/name
    out.mkdir(parents=True,exist_ok=True)
    for obj in env.objects:
        if obj.type.name=='TextAsset':
            payload=obj.read().m_Script.encode('utf8','surrogateescape')
            filename=obj.peek_name()+('.bytes' if obj.peek_name().endswith('.skel') else '.txt')
            (out/filename).write_bytes(payload)
        elif obj.type.name=='Texture2D':
            obj.read().image.save(out/(obj.peek_name()+'.png'))
    assert (out/(name+'.png')).exists()
    clips=(b'cam_a',b'cam_b') if name=='lingdi_dafeika_1' else (b'walk_f',)
    assert all(clip in (out/(name+'.skel.bytes')).read_bytes() for clip in clips),name
    models.append(dict(id=row['ID'],name=name))
attrs={r['ID']:r['AttributeType']['value'] for r in table('attribute')}
types={r['ID']['value']:r['DataType']['name'] for r in table('totalattribute')}
percent=[k for k in table('global')[0]['AuraAttrs'] if types[attrs[k]]=='Percent']
assert not unresolved
result=dict(bundle=bundle,packages=ui.PACKAGES,components=components,urls=urls,images=images,lines=lines,
            models=models,orthographicSize=camera['orthographic size'],percent=percent)
if plunder:
    original_data=json.loads((here/'source.json').read_text(encoding='utf-8'))
    result={section:{key:value for key,value in result[section].items() if key not in original_data[section]}
            for section in ('bundle','components','images','urls')}
    result['previews']={urls[row['Icon']]:urls[row['LootIcon'] or row['Icon']] for row in table('manorresource')}
    assert all(result['previews'][urls[r['Icon']]]==urls[r['LootIcon'] or r['Icon']] for r in table('manorresource'))
    output=here.parents[1]/'manor-plunder-cheer/ui/source.json'
    output.parent.mkdir(parents=True,exist_ok=True)
else:
    output=here/'source.json'
output.write_text(json.dumps(result,ensure_ascii=False,indent=1)+'\n',encoding='utf-8')
print(len(components),len(images),len(lines),len(models))
