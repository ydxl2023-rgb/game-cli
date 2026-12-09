"""Prepare a separate ItemTier UI repair without mutating the frozen 062 input."""
from pathlib import Path
import json,copy,hashlib
HERE=Path(__file__).resolve().parent
ROOT=HERE.parents[2]
SOURCE=HERE/'ui-input'
OUT=HERE/'ui-input-v7'
def main():
 OUT.mkdir(exist_ok=True)
 row=json.loads((SOURCE/'UIBlacksmithHero.json').read_text(encoding='utf-8'))
 def walk(node):
  yield node
  for child in node['children']:yield from walk(child)
 visible=next(node for node in walk(row['nodes'][0]) if node['name']=='EquipmentVisible')
 label=next(node for node in visible['children'] if node['name']=='EquipmentTier')
 visible['children'].remove(label)
 label['rect']=dict(x=438,y=87.75,width=69,height=37)
 label['text'].update(fontSize=22,alignment='center',color='#724616')
 visible['children'].append(dict(id='EquipmentTierGroup',name='EquipmentTierGroup',element='Container',rect=dict(x=438,y=87.75,width=69,height=42),children=[dict(id='EquipmentTierBackground',name='EquipmentTierBackground',element='Image',rect=dict(x=438,y=87.75,width=69,height=42),children=[]),label]))
 materials=json.loads((SOURCE/'UIBlacksmithHero.materials.json').read_text(encoding='utf-8'))
 materials['assets'].append(dict(id='OriginalItemTierBackground',file=str((ROOT/'extracted-resources/fairygui/Common/images/shop_title_1.png').resolve()),path='Assets/Data/Widgets/Common/Icons/shop_title_1.png',usedBy=['EquipmentTierBackground']))
 (OUT/'UIBlacksmithHero.json').write_text(json.dumps(row,ensure_ascii=False,indent=2),encoding='utf-8')
 (OUT/'UIBlacksmithHero.materials.json').write_text(json.dumps(materials,ensure_ascii=False,indent=2),encoding='utf-8')
 meta=json.loads((ROOT/'extracted-resources/fairygui/Common/images/shop_title_1.json').read_text(encoding='utf-8'))
 original=ROOT/'extracted-resources/fairygui/Common/images/shop_title_1.png'
 installed=ROOT/'client/Assets/Data/Widgets/Common/Icons/shop_title_1.png'
 if original.read_bytes()!=installed.read_bytes():raise ValueError('Original ItemTier image differs from installed resource')
 mapping=dict(source=str(original.relative_to(ROOT)),sourceAssetID=meta['id'],packageId=meta['package_id'],itemId=meta['metadata']['id'],sha256=hashlib.sha256(original.read_bytes()).hexdigest(),destination=str(installed.relative_to(ROOT/'client')),existingGuid=next(line.split(':',1)[1].strip() for line in installed.with_suffix('.png.meta').read_text(encoding='utf-8').splitlines() if line.startswith('guid:')),reuseExisting=True,uses=['UIBlacksmithHero/EquipmentTierBackground'])
 (OUT/'resource-map.json').write_text(json.dumps(mapping,indent=2),encoding='utf-8')
 (OUT/'inputs-sha256.json').write_text(json.dumps({name:hashlib.sha256((OUT/name).read_bytes()).hexdigest() for name in ['UIBlacksmithHero.json','UIBlacksmithHero.materials.json','resource-map.json']},indent=2),encoding='utf-8')
 print(json.dumps(dict(output=str(OUT),resourceGuid=mapping['existingGuid'])))
if __name__=='__main__':main()
