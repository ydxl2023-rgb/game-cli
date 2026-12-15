"""Record original FGUI geometry, trims and the selected same-version Spine assets."""
from pathlib import Path
import hashlib,json,sys
here=Path(__file__).resolve().parent
root=here.parents[2]
sys.path.insert(0,str(root/'tools/first-battle/fidelity/exact'))
import decode_ui as d
from fairy_catalog import parse
from opening.audit_original_ui import package
a=d.load_package("activity")
c=d.load_package("common")
d.ROOT=here
l=d.load_package("lord")
def decode(n,p):
    return d.component(next(x for x in d.ITEMS[p].values() if x["name"]==n))
def digest(p):
    return hashlib.sha256(p.read_bytes()).hexdigest()
data=dict(packages=d.PACKAGES,components={},images={},spines={})
for pid,names in [(a,['FirstChargePage','FirstChargeTab','FirstChargeSelectedTab','FirstChargeReward','ChargeButton']),
                  (c,['BlurBlackBG','CommonItem','CommonStatue','EggStar']),
                  (l,['StatuePreviewPage','StatueDetailCom','StatueDetailBaseAttrsCom','StatueDetailAdditiveAttrsCom','SmallAttributeCom'])]:
    for name in names:
        data['components'][name]=decode(name,pid)
for pid,keys in [(a,['shouc_bg_1','shouc_bg_2','shouc_bg_6','shouc_bg_7','card_5_0','shouc_button_1','shouc_title_1','shouc_title_1_1','shouc_title_2','shouc_title_2_1','shouc_title_3']),
                 (c,['common_button_10_5','common_bg_8_2','common_line_1','common_line_3','shop_title_1','common_icon_10',d.ITEMS[c]['ppaebk343j']['name']]),
                 (l,['lord_bg_9','lord_bg_10'])]:
    name=d.PACKAGES[pid]['name']
    path=(here if pid==l else root)/'extracted-resources/assets/data/ui/atlas'/name.lower()/(name.lower()+'_fui.bytes')
    sprite_rows=parse(path)['sprites']
    for img in package(path,[])['images']:
        key=img['name']
        if key not in keys:continue
        sprite=next(row for row in sprite_rows if row['item_id']==img['id'])
        assert not sprite['rotated'],key
        atlas=path.with_name(name.lower()+'_'+sprite['atlas_id']+'.png')
        if pid!=l: atlas=next((root/'extracted-resources/fairygui'/name).rglob(key+'.png'))
        target='Assets/Data/Widgets/FirstRecharge/Images/'+key+'.png'
        if pid==c:
            source=next((root/'extracted-resources/fairygui/Common').rglob(key+'.png'))
            installed=next((p for p in (root/'client/Assets/Data/Widgets').rglob(source.name) if digest(p)==digest(source)),None)
            if installed:target=installed.relative_to(root/'client').as_posix()
        row=dict(sprite,atlas=atlas.relative_to(root).as_posix(),path=target,sha256=digest(atlas))
        if 'scale9Grid' in img:
            x,y,w,h=img['scale9Grid']
            row['border']=[x,img['height']-y-h,img['width']-x-w,y]
        data['images'][key]=row
        print(key,target,sprite['offset'])
data['totemFrame']=d.ITEMS[c]['ppaebk343j']['name']
for name in ['e_ui_shouchong_1','e_ui_shouchong_icon_1']:
    prefix='extracted-resources/assets/data/spines/'+name+'/'+name
    scale=json.loads((root/(prefix+'_skeletondata.asset.json')).read_bytes())['scale']
    data['spines'][name]=dict(scale=scale,source=prefix,files={ext:digest(root/(prefix+ext)) for ext in ('.png','.skel.bytes','.atlas.txt')})
(here/'layout.json').write_text(json.dumps(data,ensure_ascii=False,indent=2),encoding='utf8')


