"""Resolve original images by digest, reusing the tax authoring geometry and existing sprites."""
import json
from pathlib import Path
import hashlib, sys, openpyxl

here=Path(__file__).resolve().parent
root=here.parents[1]
widgets=root/'client/Assets/Data/Widgets'
source=json.loads((here.parent/'dungeon-tax-batch/b/source-tax-ui.json').read_bytes())
original={r['name']:r for r in next(c for c in source['components'] if c['name']=='TaxMainPage')['children']}
bookpath=root/'config/IdleProductionUI.xlsx'

def import_source():
    paths={}
    for name,package in [('guaji_bg_3','Tax'),('common_bg_26_3','Common'),('small_gold','CommonIcon'),
                         ('common_button_10','Common'),('common_icon_12','Common'),('common_bg_6','Common'),('common_bg_9_1','Common'),('common_title_21','Common')]:
        src=next((root/'extracted-resources/fairygui'/package).rglob(name+'.png'))
        raw=src.read_bytes()
        matches=sorted((p for p in widgets.rglob(src.name) if p.read_bytes()==raw),key=lambda p:('Common' not in p.parts,len(str(p))))
        target=matches[0] if matches else widgets/'Tax/Tax/Images'/src.name
        paths[name]=dict(source=src.relative_to(root).as_posix(),path=target.relative_to(root/'client').as_posix(),
                         sha256=hashlib.sha256(raw).hexdigest())
    nodes={}
    for key in ['infoBtn','n22','n26','n7','timeTxt','n29','idleTxt','n31','upTxt']:
        r=original[key]
        node=dict(rect=[r['x'],r['y'],*r.get('size',r.get('sourceSize'))])
        if 'textFormat' in r:
            fmt=r['textFormat']
            node.update(text=r.get('text') or '',size=fmt['size'],color='#'+bytes(fmt['color'][:3]).hex())
        else:
            node['image']='common_button_10' if key=='infoBtn' else r['sourceName']
        nodes[key]=node

    book=openpyxl.Workbook()
    images=book.active
    images.title='Images'
    images.append(['ID','Sprite','Source','AssetPath','SHA256'])
    for i,(name,row) in enumerate(paths.items(),1):
        images.append([i,name,row['source'],row['path'],row['sha256']])
    page=book.create_sheet('TaxMainPage')
    page.append(['ID','Child','X','Y','Width','Height','SpriteID','Text','Size','Color'])
    for i,(name,row) in enumerate(nodes.items(),1):
        sprite=list(paths).index(row['image'])+1 if 'image' in row else None
        page.append([i,name,*row['rect'],sprite,row.get('text'),row.get('size'),row.get('color')])
    page.freeze_panes=images.freeze_panes='C2'
    for sheet in book:
        for col in sheet.columns:
            sheet.column_dimensions[col[0].column_letter].width=min(84,max(len(str(c.value)) for c in col)+5)
    book.save(bookpath)

if '--import-source' in sys.argv:
    import_source()
book=openpyxl.load_workbook(bookpath,read_only=True)
paths,ids,nodes={},{},{}
for i,name,src,target,digest in list(book['Images'].values)[1:]:
    assert type(i)==int and i not in ids and name not in paths
    assert hashlib.sha256((root/src).read_bytes()).hexdigest()==digest
    ids[i]=name
    paths[name]=dict(source=src,path=target,sha256=digest)
for i,name,x,y,w,h,sprite,text,size,color in list(book['TaxMainPage'].values)[1:]:
    assert type(i)==int and name not in nodes and name in original
    row=dict(rect=[x,y,w,h])
    if sprite:
        row['image']=ids[sprite]
    else:
        row.update(text=text or '',size=size,color=color)
    nodes[name]=row
(here/'widgets.json').write_text(json.dumps(dict(images=paths,nodes=nodes),ensure_ascii=False,indent=2),encoding='utf8')
