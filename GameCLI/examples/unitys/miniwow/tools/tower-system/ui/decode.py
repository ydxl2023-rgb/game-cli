"""Resolve the supplied PlayMode and Dungeon packages using the project's FairyGUI readers."""
from pathlib import Path
import sys, json, hashlib
import UnityPy
here=Path(__file__).resolve().parent
root=here.parents[2]
sys.path.insert(0,str(root/'tools/first-battle/fidelity/exact'))
import decode_ui as ui
from fairy_catalog import parse, Reader
from opening.audit_original_ui import package
tmp=root/'client/Library/GameCLI/TowerSource'
src=root/'client/Library/GameCLI/Continuous/cache106'
atlas='extracted-resources/assets/data/ui/atlas/'
sha=lambda p:hashlib.sha256(p.read_bytes()).hexdigest()
bundle={}
for name in ('playmode','dungeon'):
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
            if row['name']=='DungeonResultPage' and child['name']=='n11':
                assert b.seek(start,2) and b.read('h')==1
                b.read('H')
                assert b.read('B')==2 and b.read('h')==0
                def size():
                    return [b.read('i'),b.read('i'),b.read('f'),b.read('f')]
                gear=child['gears'][0]
                gear['values']={}
                for _ in range(b.read('h')):
                    page=b.s()
                    if page is not None:
                        gear['values'][page]=size()
                gear['default']=size() if b.read('B') else None
            if child['kind']==9 and b.seek(start,4):
                b.read('h')
                child['controllers']={b.s():b.s() for _ in range(b.read('h'))}
                child['properties']=[[b.s(),b.read('h'),b.s()] for _ in range(b.read('h'))]
            if child['kind']==9 and b.seek(start,6):
                t=b.read('B')
                if t in (11,12):
                    child['override']=[b.s() for _ in range(4 if t==12 else 2)]
            b.pos=start+n
    return c
components={}
for pid,rows in ui.ITEMS.items():
    pkg=ui.PACKAGES[pid]['name']
    for row in rows.values():
        if row['kind']==3 and (pkg in ('PlayMode','Dungeon') or row['name'] in ('MainPage','ShopBuyPage')):
            components[row['name']]=layout(row)
def table(name):
    return json.loads((root/f'research/config-study/tables/tb{name}.json').read_text(encoding='utf-8-sig'))



common=ui.ITEMS['g1d8o2bx']
for row in common.values():
    if row['name'] in ('HeroMainCom','CommonPopupBig','CommonPopupMiddle','BackButton','CommonButton','CommonItem',
                       'CommonRes','CommonButtonBig','CommonButtonMiddle','CommonButton2','CommonSlider','RewardPanel',
                       'CommonWindowTabButton','CloseButton','CommonSlider_grip','HeroPowerLabel','HeroLevel','HeroTrade',
                       'TipsBar','CommonInfoPage','HeroHead','TransitionPage','CommonInfoContent','RewardPage','ItemTier'):
        components[row['name']]=layout(row)
components['MainPage']['children']=[a for a in components['MainPage']['children'] if a['name']=='Tabs']

from prepare_map_explorer_assets import movie_clips
clips = movie_clips(tmp/atlas/'dungeon/dungeon_fui.bytes')
flame = next(c for c in clips.values() if c['name']=='Anim_Fire')
modes=table('playmode')
jumps=table('global')[0]['DungeonJumps']
heroHeads={r['ID']:r['HeadIcon'].split('/')[-1] for r in table('hero')}
bodies={r['ID']:r['BodyIcon'].split('/')[-1] for r in table('hero')}
urls={}
needed=set(heroHeads.values())|set(bodies.values())|{j['Icon'].split('/')[-1] for j in jumps}
for row in table('item'):
    if row['Id'] in (70043,70047,70008,71064,71065,71066) or 'shengyin_' in row['Icon']:
        needed.update([row['SmallIcon'].split('/')[-1],row['Icon'].split('/')[-1]])
needed.update(['small_Statue_Item_2','common_bg_24','common_title_25_1','wanfa_bg_1'])
def image(url):
    if url and url.startswith('ui://'):
        r=ui.ITEMS.get(url[5:13],{}).get(url[13:])
        if r and r['kind']==0:
            urls[url]=r['name']
            needed.add(r['name'])
for c in components.values():
    for n in c['children']:
        if n['kind']==0: needed.add(n['sourceName'])
        image(n.get('loader',{}).get('url'))
        for v in n.get('override',[]): image(v)
        for g in n['gears']:
            if g['kind']==7:
                for v in [g['default'],*g['values'].values()]: image(v)
images={}
for pid,info in ui.PACKAGES.items():
    key=info['name'].lower()
    path=(tmp if key in bundle else root)/atlas/key/(key+'_fui.bytes')
    sprites={a['item_id']:a for a in parse(path)['sprites']}
    items=package(path,[])['images']
    if key=='dungeon':
        for f in flame['frames']:
            items.append(dict(id=f['spriteId'],name='Anim_Fire_'+str(f['index'])))
    for item in items:
        name=item['name']
        if name in images or (name not in needed and not name.startswith('Anim_Fire_')):continue
        sprite=sprites[item['id']]
        srcfile=path.parent/(key+'_'+ui.ITEMS[pid][sprite['atlas_id']]['file'])
        assert srcfile.is_file(),srcfile
        dest='Assets/Data/Widgets/Common/Icons/'+name+'.png'
        if key in bundle:dest='Assets/Data/Widgets/'+('Tower' if key=='dungeon' else 'Arena')+'/Images/'+name+'.png'
        border=[0]*4
        if 'scale9Grid' in item:
            x,y,w,h=item['scale9Grid']
            border=[x,item['height']-y-h,item['width']-x-w,y]
        images[name]=dict(**sprite,src=srcfile.relative_to(root).as_posix(),destination=dest,border=border,package=key)
print('unresolved',needed-images.keys(),'rotated',[k for k,v in images.items() if v['rotated']])
assert not needed-images.keys() and not any(v["rotated"] for v in images.values())
for name in ['dungeon_map_1','dungeon_map_1_1']:
    prefix='assets_data_ui_background_'+name+'_'
    bg,=[p for p in src.glob(prefix+'*.bundle') if len(p.stem)==len(prefix)+32]
    obj=next(a for a in UnityPy.load(str(bg)).objects if a.type.name=='Texture2D')
    path=tmp/(name+'.png')
    obj.read().image.save(path)
    bundle[name]=dict(file=bg.name,sha256=sha(bg),objects={name:obj.path_id})
    images[name]=dict(src=path.relative_to(root).as_posix(),destination='Assets/Data/Widgets/Tower/Images/'+name+'.png',border=[0]*4)
result=dict(packages=ui.PACKAGES,bundle=bundle,components=components,urls=urls,images=images,
            flame=flame,heroHeads=heroHeads,bodies=bodies,modes=modes,jumps=jumps)
(here/'source.json').write_text(json.dumps(result,ensure_ascii=False,indent=1)+'\n',encoding='utf-8')
print(len(images),list(components),str(flame)[:480])
