"""Resolve the supplied ManorWarLevel and Manor packages using the project's FairyGUI readers."""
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
for name in ('manorwarlevel','manor','dungeon'):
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
for name in ('main','common','commonicon','functionicon','equipmenticon','hero','charactericon','commonbattle','groupbattle','skillicon','bufficon'):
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
            if child['kind']==3 and b.seek(start,5):
                kind=b.read('B')
                if kind:
                    child['shape']=dict(kind=kind,line=b.read('i'),stroke=[b.read('B') for _ in range(4)],
                                        fill=[b.read('B') for _ in range(4)])
            if b.seek(start,2):
                assert b.read('h')==len(child['gears'])
                for gear in child['gears']:
                    length=b.read('H')
                    end=b.pos+length
                    gear_kind=b.read('B')
                    if gear_kind==6:
                        assert b.read('h')==gear['controller']
                        gear['values']={}
                        for _ in range(b.read('h')):
                            page=b.s()
                            if page is not None:
                                gear['values'][page]=b.s()
                        gear['default']=b.s() if b.read('B') else None
                    if gear_kind==8:
                        assert b.read('h')==gear['controller']
                        gear['pages']=[b.s() for _ in range(b.read('h'))]
                        gear['condition']=b.read('B')
                    b.pos=end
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
        if n.get('properties'):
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

pages = [r['name'] for r in ui.ITEMS[by_name['ManorWarLevel']].values()
         if r['kind']==3 and r['name'].endswith('Page')]
print(pages)
for page in pages:
    link('ui://ManorWarLevel/' + page)
for path in ('Common/RewardPage','Manor/ManorMainPage',
             'Main/MainPage','Common/CommonCheckBox2','Common/TipsBar','Manor/ManorAttrBuffPage'):
    link('ui://' + path)
materials={item['Id'] for row in table('manorbattle') for item in row['RewardItem']}
for row in table('item'):
    if row['Id'] in materials:
        link(row['Icon'])
        link(row['SmallIcon'])
print('unresolved', unresolved)
print('selected', len(selected), 'components', len(components))
from prepare_map_explorer_assets import movie_clips
from collections import defaultdict
identities=defaultdict(list)
for pid,rows in ui.ITEMS.items():
    for identity,item in rows.items():
        if (pid,identity) in selected:
            identities[item['name']].append((pid,identity))
print('conflicts', {k:v for k,v in identities.items() if len(v)>1})
keys={(c['package'],c['id']):name for name,c in components.items()}
for name,refs in identities.items():
    for pid,item in refs:
        if ui.ITEMS[pid][item]['kind']==0:
            keys[pid,item]=name if pid==refs[0][0] else ui.PACKAGES[pid]['name']+'/'+name
for component in components.values():
    for n in component['children']:
        ref=n['package'],n['source']
        if ref in keys:
            n['sourceName']=keys[ref]
for url in urls:
    item=by_url.get(url) or ui.ITEMS[url[5:13]][url[13:]]
    urls[url]=keys.get((item['package'],item['id']),item['name'])
clips={}
for pid,info in ui.PACKAGES.items():
    key=info['name'].lower()
    path=(tmp if key in bundle else root)/atlas/key/(key+'_fui.bytes')
    sprites={a['item_id']:a for a in parse(path)['sprites']}
    def register(name,sprite,border,dest):
        srcfile=path.parent/(key+'_'+ui.ITEMS[pid][sprite['atlas_id']]['file'])
        assert srcfile.is_file(),srcfile
        assert name not in images and not sprite['rotated'],name
        images[name]=dict(**sprite,src=srcfile.relative_to(root).as_posix(),destination=dest,border=border,package=key)
    for item in package(path,[])['images']:
        if (pid,item['id']) not in selected:
            continue
        name=item['name']
        sprite=sprites[item['id']]
        dest='Assets/Data/Widgets/Common/Icons/'+name+'.png'
        if key in bundle:
            dest=f"Assets/Data/Widgets/{info['name']}/Images/{name}.png"
        border=[0]*4
        if 'scale9Grid' in item:
            x,y,w,h=item['scale9Grid']
            border=[x,item['height']-y-h,item['width']-x-w,y]
        register(keys[pid,item["id"]],sprite,border,dest)
    for identity,clip in movie_clips(path).items():
        if (pid,identity) not in selected:
            continue
        clips[clip['name']]=clip
        for frame in clip['frames']:
            name=clip['name']+'_'+str(frame['index']).zfill(2)
            sprite=sprites[frame['spriteId']].copy()
            assert sprite['rect'][2:]==frame['rect'][2:], frame
            sprite.update(offset=frame['rect'][:2],original_size=[clip['width'],clip['height']])
            frame['image']=name
            register(name,sprite,[0]*4,'Assets/Data/Widgets/ManorWarLevel/Frames/'+name+'.png')
for name in ('newterr_bg_47',):
    path,=src.glob('assets_data_ui_background_'+name+'_*.bundle')
    obj,=[o for o in UnityPy.load(str(path)).objects if o.type.name=='Texture2D']
    assert obj.peek_name()==name
    out=tmp/(name+'.png')
    obj.read().image.save(out)
    bundle[name]=dict(file=path.name,sha256=sha(path),objects={name:obj.path_id})
    images[name]=dict(src=out.relative_to(root).as_posix(),border=[0]*4,
                      destination='Assets/Data/Widgets/ManorWarLevel/Images/'+out.name)
assert not unresolved
heads={str(h['ID']):'Assets/Data/Widgets/Common/Icons/'+h['HeadIcon'].rsplit('/',1)[1]+'.png'
       for h in table('hero')}
assert all((root/'client'/v).is_file() for v in heads.values())
attribute_types={r["ID"]["value"]:r for r in table("totalattribute")}
used={a["AttributeID"] for row in table("manorbattle") for a in row["Attribute"]}
attributes={}
for row in table('attribute'):
    if row["ID"] in used:
        info=attribute_types[row["AttributeType"]["value"]]
        attributes[row["ID"]]=dict(label=info["Name"],percent=info["DataType"]["name"]!="Absolute")
assert set(attributes)==used
quality=components["CommonItem"]["children"][0]["gears"][0]["values"]
rewards={r["Id"]:dict(icon=urls[r["Icon"]],border=urls[quality[str(r["Quality"]["value"])]])
         for r in table("item") if r["Id"] in materials}
assert set(rewards)==materials
maps=sorted({row["Map"] for row in table("manorbattle")})
assert all((root/'client/Assets/Data/Widgets/Explore/Scenes'/f"{m.split('/')[-1]}.prefab").exists() for m in maps)
result=dict(rewards=rewards,attributes=attributes,maps=maps,headIcons=heads,bundle=bundle,packages=ui.PACKAGES,components=components,urls=urls,images=images,
            pages=pages,clips=clips,
            sourceHashes={src:sha(root/src) for src in sorted({a['src'] for a in images.values()})})
(here/'source.json').write_text(json.dumps(result,ensure_ascii=False,indent=1)+'\n',encoding='utf-8')
print(len(images),len(clips))
