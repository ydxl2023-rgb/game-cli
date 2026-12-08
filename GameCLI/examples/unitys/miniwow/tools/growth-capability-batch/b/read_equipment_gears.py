"""Read authored FGUI object rectangles; do not infer final runtime layout from base coordinates."""
from pathlib import Path
import sys,json,hashlib
root=Path(__file__).resolve().parents[3]
sys.path.insert(0,str(root/'tools'))
from fairy_catalog import Reader

def package(file, names):
    data=file.read_bytes();r=Reader(data)
    assert r.read('I')==0x46475549
    version=r.read('I');assert r.read('B')==0
    package_id=r.string();package_name=r.string();r.pos+=20;start=r.pos
    assert r.seek(start,4)
    r.strings=[r.string() for _ in range(r.read('I'))]
    if r.seek(start,5):
        for _ in range(r.read('I')):
            index=r.read('H');length=r.read('I');r.strings[index]=r.string(length)
    r.seek(start,1);items={};raw={}
    for _ in range(r.read('H')):
        length=r.read('I');end=r.pos+length
        item=dict(type=r.read('B'),id=r.s(),name=r.s(),sourcePath=r.s(),file=r.s(),exported=bool(r.read('B')),width=r.read('i'),height=r.read('i'))
        items[item['id']]=item
        if item['type']==0:
            item['scaleOption']=r.read('B')
            if item['scaleOption']==1:
                item['scale9Grid']=[r.read('i') for _ in range(4)]
        if item['type']==3:
            item['extension']=r.read('B');length=r.read('I');raw[item['id']]=data[r.pos:r.pos+length]
        r.pos=end
    result=[]
    for item in items.values():
        if item['type'] != 3 or names is not None and item['name'] not in names:continue
        c=Reader(raw[item['id']]);c.strings=r.strings
        children=[]
        if c.seek(0,0):
            c.pos+=8
            if c.read('B'): c.pos+=16
            if c.read('B'): item['pivot']=[c.read('f'),c.read('f'),bool(c.read('B'))]
        assert c.seek(0,2)
        for _ in range(c.read('H')):
            length=c.read('H');begin=c.pos;end=begin+length
            assert c.seek(begin,0)
            node=dict(type=c.read('B'),sourceId=c.s(),packageId=c.s(),id=c.s(),name=c.s(),x=c.read('i'),y=c.read('i'))
            if c.read('B'):node['size']=[c.read('i'),c.read('i')]
            elif node['sourceId'] in items:node['size']=[items[node['sourceId']]['width'],items[node['sourceId']]['height']]
            if c.read('B'):node['sizeConstraints']=[c.read('i') for _ in range(4)]
            if c.read('B'):node['scale']=[c.read('f'),c.read('f')]
            if c.read('B'):node['skew']=[c.read('f'),c.read('f')]
            if c.read('B'):node['pivot']=[c.read('f'),c.read('f'),bool(c.read('B'))]
            node.update(alpha=c.read('f'),rotation=c.read('f'),visible=bool(c.read('B')),touchable=bool(c.read('B')))
            if node['sourceId'] in items:node['sourceName']=items[node['sourceId']]['name']
            if node['type']==9 and c.seek(begin,6) and c.read('B')==12:
                node['buttonOverrides']=[c.s() for _ in range(4)]
            if node['type']==0 and c.seek(begin,5) and c.read('B'):
                node['color']=[c.read('B') for _ in range(4)]
            if node['type'] in [6,7,8] and c.seek(begin,5):
                node['font']=c.s();node['fontSize']=c.read('H')
                node['fontColor']=[c.read('B') for _ in range(4)]
                node['textAlign']=c.read('B');node['verticalAlign']=c.read('B')
                if c.seek(begin,6):node['text']=c.s()
            if node['type']==10 and c.seek(begin,8):
                node['defaultItem']=c.s()
                node['listItems']=[]
                for _ in range(c.read('H')):
                    item_length=c.read('H');item_end=c.pos+item_length
                    node['listItems'].append(dict(zip(
                        ['url','title','selectedTitle','icon','selectedIcon','name'],[c.s() for _ in range(6)])))
                    c.pos=item_end
            if node['type']==4 and c.seek(begin,5):node['loaderUrl']=c.s()
            gears=[]
            if c.seek(begin,2):
                for gear_index in range(c.read('h')):
                    gear_length=c.read('h');gear_end=c.pos+gear_length;gear_type=c.read('B')
                    if gear_type==7:
                        controller=c.read('h');statuses=[]
                        for _ in range(c.read('h')):
                            page=c.s()
                            if page is not None:statuses.append([page,c.s()])
                        default=c.s() if c.read('B') else None
                        gears.append(dict(controller=controller,statuses=statuses,default=default))
                    c.pos=gear_end
            if gears:node['iconGears']=gears
            children.append(node);c.pos=end
        result.append(dict(**item,children=children))
    return dict(package=package_name,packageId=package_id,version=version,source=str(file.relative_to(root)),sha256=hashlib.sha256(data).hexdigest(),components=result,images=[i for i in items.values() if i['type']==0],limits='Base authored properties only. Relations, controller gears, transitions and viewport adaptation are not applied.')


if __name__ == '__main__':
 d=package(root/'extracted-resources/assets/data/ui/atlas/common/common_fui.bytes',['CommonEquipment','CommonItem']); (Path(__file__).parent/'equipment-gears.json').write_text(json.dumps(d,indent=2,ensure_ascii=True),encoding='utf8'); print(json.dumps([(c['name'],[(r['name'],r.get('loaderUrl'),r.get('iconGears')) for r in c['children'] if r.get('loaderUrl') or r.get('iconGears')]) for c in d['components']],ensure_ascii=True))
