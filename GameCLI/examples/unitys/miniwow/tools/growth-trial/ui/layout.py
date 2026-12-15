"""Decode source controls, original gear overrides and only the sprites consumed by growth trial."""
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
prior=json.loads((art/'original.json').read_bytes())['images'] if (art/'original.json').exists() else {}
def sprite(pkg,name,folder='Common/Icons',alias=None):
    if name in prior and not alias:
        images[name]=prior[name]
        return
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
    assert not packed["rotated"],name
    common=root/'client/Assets/Data/Widgets/Common/Icons'
    if pkg != 'Activity' and not alias:
        for key in [name,pkg+'_'+name]:
            path=common/(key+'.png')
            if path.is_file() and list(Image.open(path).size)==packed['original_size']:
                target=path.relative_to(root/'client').as_posix()
                current=path
                break
    images[alias or name]=dict(source=src.relative_to(root).as_posix(),destination=target,sha256=digest(src),
        package=pack['packageId'],item=data['id'],border=border,sprite=packed,
        existingSha=digest(current) if current.is_file() and pkg!='Activity' else None)
components={}
names=['TaskActivityPage','TaskCom','ActivityScorePage','ActivityScoreRewardCell','ScoreProgressBar','ScoreBox',
       'DayTab','TaskTypeTab','ActivityDaysCom','ActivityScoreCom','ScoreSignStateCom','ScoreSign','CommonInfoPage',
       'CommonPopupMiddle','CommonPopupBig','CommonButtonBig','CommonInfoContent','CloseButton','BagImgCom','CommonItemBubble','CommonItemJump']
for n in names:
        row=next(r for p in d.ITEMS.values() for r in p.values() if r['name']==n)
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
            if child['kind']==9 and r.seek(start,6) and r.read('B')==12:
                child['button']=[r.s() for _ in range(4)]
            r.pos=start+length
            if child['kind']==0 and child['name'] not in ('bg0','bg1','arrow'):
                if n=='CommonItemJump': continue
                pkg=next(k for k,p in packs.items() if p['packageId']==child['package'])
                sprite(pkg,child['sourceName'],'GrowthTrial/Images' if pkg=='Activity' else 'Common/Icons')
for name in ['common_button_1','common_button_2','common_button_5','common_button_7','common_button_10_6','expl_button_6']:
    sprite('Common',name)
sprite('Common','act_button_1',alias='Common_act_button_1')
for name in ['act_button_1','act_bg_2']:
    sprite('Activity',name,'GrowthTrial/Images')
src=root/'extracted-resources/assets/data/ui/background/act_bg_1.png'
images['act_bg_1']=dict(source=src.relative_to(root).as_posix(),destination='Assets/Data/Widgets/GrowthTrial/Images/act_bg_1.png',
 sha256=digest(src),border=[0]*4,sprite=None,existingSha=None)
result=dict(packages={name:dict(path=p['source'],sha256=p['sha256']) for name,p in packs.items()},
    components=components,images=images)
(art/'original.json').write_text(json.dumps(result,ensure_ascii=False,indent=2),'utf8')
print(len(images),list(components))
