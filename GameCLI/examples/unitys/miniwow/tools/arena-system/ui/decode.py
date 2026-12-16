"""Resolve the supplied PlayMode and PvPArena packages using the project's FairyGUI readers."""
from pathlib import Path
import sys, json, hashlib
import UnityPy
here=Path(__file__).resolve().parent
root=here.parents[2]
sys.path.insert(0,str(root/'tools/first-battle/fidelity/exact'))
import decode_ui as ui
from fairy_catalog import parse, Reader
from opening.audit_original_ui import package
tmp=root/'client/Library/GameCLI/ArenaSource'
src=root/'client/Library/GameCLI/Continuous/cache106'
atlas='extracted-resources/assets/data/ui/atlas/'
sha=lambda p:hashlib.sha256(p.read_bytes()).hexdigest()
bundle={}
for name in ('playmode','pvparena'):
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
for name in ('main','common','commonicon','functionicon','shop','hero','charactericon','commonbattle'):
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
        if row['kind']==3 and (pkg in ('PlayMode','PvPArena') or row['name'] in ('MainPage','ShopBuyPage')):
            components[row['name']]=layout(row)
def table(name):
    return json.loads((root/f'research/config-study/tables/tb{name}.json').read_text(encoding='utf-8-sig'))

def export():
    common=ui.ITEMS['g1d8o2bx']
    for row in common.values():
        if row['name'] in ('HeroMainCom','CommonPopupBig','CommonPopupMiddle','BackButton','CommonButton',
                           'PlayerHead','CommonItem','CommonRes','CommonButtonBig','CommonButtonMiddle',
                           'CommonButton2','CommonSlider','RewardPanel','CommonWindowTabButton','CloseButton',
                           'CommonSlider_grip','HeroPowerLabel','HeroLevel','HeroTrade','TipsBar'):
            components[row['name']]=layout(row)
    components['MainPage']['children']=[a for a in components['MainPage']['children'] if a['name']=='Tabs']
    for key in list(components):
        if key.startswith('TurfWar') or key=='MonsterHead':
            del components[key]
    urls={}
    needed={'jjc_title_1','jjc_title_2','jjc_title_3','Function_26','Function_7','big_gongming_2'}
    def image(url):
        if url and url.startswith('ui://'):
            r=ui.ITEMS.get(url[5:13],{}).get(url[13:])
            if r and r['kind']==0:
                urls[url]=r['name']
                needed.add(r['name'])
    for c in components.values():
        for n in c['children']:
            if n['kind']==0:
                needed.add(n['sourceName'])
            image(n.get('loader',{}).get('url'))
            for v in n.get('override',[]): image(v)
            for g in n['gears']:
                if g['kind']==7 and c['name']!='PvPArenaAdjustPage':
                    for v in [g['default'],*g['values'].values()]: image(v)
    modes=table('playmode')
    for m in modes: needed.add(m['Banner'].split('/')[-1])
    heads={r['ID']:r['Icon'].split('/')[-1] for r in table('head') if r['ID'] in range(3001,3005)}
    frames={r['ID']:r['Icon'].split('/')[-1] for r in table('border') if r['ID'] in range(1001,1005) and r['Icon']}
    heroHeads={r['ID']:r['HeadIcon'].split('/')[-1] for r in table('hero')}
    materials={r['Id']:r['SmallIcon'].split('/')[-1] for r in table('item') if r['Id'] in (70001,70008,70042)}
    for v in (heads,frames,heroHeads,materials): needed.update(v.values())
    images={}
    for pid,info in ui.PACKAGES.items():
        key=info['name'].lower()
        path=(tmp if key in bundle else root)/atlas/key/(key+'_fui.bytes')
        sprites={a['item_id']:a for a in parse(path)['sprites']}
        for item in package(path,[])['images']:
            name=item['name']
            if name not in needed or name in images: continue
            sprite=sprites[item['id']]
            srcfile=path.parent/(key+'_'+ui.ITEMS[pid][sprite['atlas_id']]['file'])
            assert srcfile.is_file(),srcfile
            dest='Assets/Data/Widgets/Common/Icons/'+name+'.png'
            if key in bundle:
                dest='Assets/Data/Widgets/Arena/Images/'+name+'.png'
            border=[0]*4
            if 'scale9Grid' in item:
                x,y,w,h=item['scale9Grid']
                border=[x,item['height']-y-h,item['width']-x-w,y]
            images[name]=dict(**sprite,src=srcfile.relative_to(root).as_posix(),destination=dest,border=border,package=key)
    print('unresolved',needed-images.keys())
    assert not needed-images.keys()
    bg=next(src.glob('assets_data_ui_background_jjc_bg_6_*.bundle'))
    obj=next(a for a in UnityPy.load(str(bg)).objects if a.type.name=='Texture2D')
    path=tmp/'jjc_bg_6.png'
    obj.read().image.save(path)
    bundle['background']=dict(file=bg.name,sha256=sha(bg),objects={'jjc_bg_6':obj.path_id})
    images['jjc_bg_6']=dict(src=path.relative_to(root).as_posix(),destination='Assets/Data/Widgets/Arena/Images/jjc_bg_6.png',border=[0]*4)
    result=dict(packages=ui.PACKAGES,bundle=bundle,components=components,urls=urls,images=images,
                heads=heads,frames=frames,heroHeads=heroHeads,materials=materials,modes=modes)
    (here/'source.json').write_text(json.dumps(result,ensure_ascii=False,indent=1)+'\n',encoding='utf-8')
    print('images',len(images),'components',len(components))

if __name__=='__main__':
    export()
