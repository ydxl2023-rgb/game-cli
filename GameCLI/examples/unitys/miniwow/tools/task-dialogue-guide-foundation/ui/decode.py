"""Decode the original chapter page and its actual templates without writing Unity assets."""
from pathlib import Path
import hashlib
import json
import sys

here = Path(__file__).resolve().parent
root = here.parents[2]
sys.path.insert(0, str(root/'tools/first-battle/fidelity/exact'))
import decode_ui as decoder
from fairy_catalog import parse
from opening.audit_original_ui import package

atlas = root/'extracted-resources/assets/data/ui/atlas'
task = decoder.load_package('task')
common = decoder.load_package('common')
data = {'packages':decoder.PACKAGES, 'components':{}, 'images':{}}
for pid, names in [(task,['ChapterTaskPage','TaskItem','ChapterItem','ReceiveButton']),
                   (common,['BackButton','CommonButton','CommonItem','ItemTier','HeroStar','CommonItemBubble','CommonShowHeroBubble','CommonShowHeroAttrCom','CommonSkill'])]:
    for name in names:
        row = next(r for r in decoder.ITEMS[pid].values() if r['name']==name)
        data['components'][name] = decoder.component(row)
info = package(atlas/'task/task_fui.bytes',['TaskItem'])
arrow = next(c for c in info['components'][0]['children'] if c['name']=='JumpBtn')['buttonOverrides'][2]
assert arrow.startswith('ui://'+common)
data['arrow'] = decoder.ITEMS[common][arrow[13:]]['name']
gear=data['components']['HeroStar']['children'][0]['gears'][0]
data['star']=decoder.ITEMS[common][gear['default'][13:]]['name']
used = {node['sourceName'] for key, comp in data['components'].items() if key not in ('CommonItem','CommonSkill')
        for node in comp['children'] if node['kind']==0 and 'sourceName' in node} | {data['arrow'],data['star'],'common_bg_20','common_title_20'}
for image in package(atlas/'common/common_fui.bytes',[])['images']:
    key = image['name']
    if key not in used:
        continue
    source = next((root/'extracted-resources/fairygui/Common').rglob(key+'.png'))
    digest = hashlib.sha256(source.read_bytes()).hexdigest()
    paths = sorted((root/'client/Assets/Data/Widgets').rglob(source.name), key=lambda p: ('Common/Icons' not in p.as_posix(),str(p)))
    target = next((p for p in paths if hashlib.sha256(p.read_bytes()).hexdigest()==digest),None)
    fallback = 'Assets/Data/Widgets/Common/Icons/'+source.name
    if target is None and (root/'client'/fallback).exists():
        fallback = 'Assets/Data/Widgets/Task/Images/'+source.name
    entry = {'source':source.relative_to(root).as_posix(),'hash':digest,
             'path':target.relative_to(root/'client').as_posix() if target else fallback}
    if 'scale9Grid' in image:
        x,y,w,h=image['scale9Grid']
        entry['border']=[x,image['height']-y-h,image['width']-x-w,y]
    data['images'][key]=entry
sprites = parse(atlas/'task/task_fui.bytes')['sprites']
for item in info['images']:
    name = item['name']
    if name not in used:
        continue
    sprite = next(r for r in sprites if r['item_id']==item['id'])
    assert not sprite['rotated'] and sprite['atlas_id']=='atlas0'
    data['images'][name]={**sprite,'path':'Assets/Data/Widgets/Task/Images/'+name+'.png'}
assert used==data['images'].keys()
data['atlas']=(atlas/'task/task_atlas0.png').relative_to(root).as_posix()
data['atlasHash']=hashlib.sha256((root/data['atlas']).read_bytes()).hexdigest()
(here/'layout.json').write_text(json.dumps(data,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
for k,r in data['images'].items():
    print(k,r['path'],(root/'client'/r['path']).exists())
