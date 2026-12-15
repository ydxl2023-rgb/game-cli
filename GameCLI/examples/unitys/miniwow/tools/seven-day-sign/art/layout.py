"""Decode source controls, original gear overrides and only the sprites consumed by sign-in."""
from pathlib import Path
from hashlib import sha256
import json
import sys
from PIL import Image

art = Path(__file__).resolve().parent
root = art.parents[2]
sys.path.insert(0,str(root/'tools/first-battle/fidelity/exact'))
import decode_ui as d
from opening.audit_original_ui import package

def digest(file):
    return sha256(file.read_bytes()).hexdigest()

def read(name):
    path=root/'extracted-resources/assets/data/ui/atlas'/name/(name+'_fui.bytes')
    d.load_package(name)
    return package(path,None)

packs={p['package']:p for p in map(read,['activity','common','main','commonicon','functionicon'])}
images={}
def sprite(pkg,name,folder='Common/Icons',alias=None):
    pack=packs[pkg]
    data=next(row for row in pack['images'] if row['name']==name)
    src=next((root/'extracted-resources/fairygui'/pkg).rglob(name+'.png'))
    border=[0,0,0,0]
    if 'scale9Grid' in data:
        x,y,w,h=data['scale9Grid']
        border=[x,data['height']-y-h,data['width']-x-w,y]
    target='Assets/Data/Widgets/'+folder+'/'+(alias or name)+'.png'
    current=root/'client'/target
    packed=json.loads(src.with_suffix('.json').read_bytes())['sprite']
    assert not packed['rotated']
    if current.exists():
        assert list(Image.open(current).size)==packed['original_size'], name
    if name in ('common_button_5','common_icon_12','common_bg_20'):
        target='Assets/Data/Widgets/Common/Icons/Common_'+name+'.png'
        current=root/'client'/target
    images[name]=dict(source=src.relative_to(root).as_posix(),destination=target,sha256=digest(src),
                      package=pack['packageId'],item=data['id'],border=border,sprite=packed,existingSha=digest(current) if name=="hub_button_29" else None)

for n in ['sevenday_bg_'+str(i) for i in range(1,8)]+['card_5_0','hub_bg_1_0']:
    sprite('Activity',n,'SevenDaySign/Images')
for n in ['common_button_5','common_button_1_0','common_button_10','common_icon_4_0','common_icon_12',
          'common_bg_20','hero_head_01','expl_button_6']:
    sprite('Common',n)
sprite('Main','hub_button_29',alias='Main_hub_button_29')
sprite('FunctionIcon','Function_7','Home/Unlock')
sprite('CommonIcon','icon_samll_item_3020045')
components={}
for p in d.ITEMS.values():
    for row in p.values():
        if row['name'] not in ['SignSevenDayPage','SevenDayMiddleCom','SevenDayBigCom','SevenDayHeroDetailButton',
            'ActivityButton','CommonButtonBig','CommonItem','HeroHead','HeroHeadMask','BagImgCom','RedDot']:
            continue
        info=d.component(row)
        components[row['name']]=info
        r=d.Reader(row['raw'])
        r.strings=row['strings']
        r.seek(0,2)
        assert r.read('h')==len(info['children'])
        for child in info['children']:
            length=r.read('H')
            start=r.pos
            if child['kind']==9 and r.seek(start,4):
                r.read('h')
                child['overrides']=[(r.s(),r.s()) for _ in range(r.read('h'))]
            if r.seek(start,2):
                for _ in range(r.read('h')):
                    end=r.read('H')+r.pos
                    kind=r.read('B')
                    controller=r.read('h')
                    if kind==3:
                        values={}
                        for _ in range(r.read('h')):
                            page=r.s()
                            if page is not None:
                                values[page]=dict(alpha=r.read('f'),rotation=r.read('f'),gray=r.read('B'),touchable=r.read('B'))
                        child['look']=values
                    r.pos=end
            r.pos=start+length
result=dict(packages={name:dict(path=p['source'],sha256=p['sha256']) for name,p in packs.items()},
    components=components,images=images)
(art/'original.json').write_text(json.dumps(result,ensure_ascii=False,indent=2),'utf8')
print(len(images),list(components))
