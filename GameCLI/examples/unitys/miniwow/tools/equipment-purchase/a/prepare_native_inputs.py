"""Prepare only selected original source PNGs for M's later native asset import."""
from pathlib import Path
import hashlib
import json
from PIL import Image

ROOT=Path(__file__).resolve().parents[3]
HERE=Path(__file__).resolve().parent
folder=HERE/'ui-assets'
folder.mkdir(exist_ok=True)
inventory=json.loads((HERE/'resource-inventory.json').read_text(encoding='utf8'))
names={'shop_bg_8','shop_icon_10','common_title_22_0','common_title_23'}
imports=[]
for row in inventory:
    path=ROOT/row['path']
    if path.stem not in names:
        continue
    with Image.open(path) as image:
        padded=Image.new('RGBA',tuple(row['sprite']['original_size']))
        padded.alpha_composite(image.convert('RGBA'),tuple(row['sprite']['offset']))
        padded.save(folder/path.name)
    imports.append({'name':path.stem,'input':'../tools/equipment-purchase/a/ui-assets/'+path.name,
                    'destination':'Assets/Data/Widgets/Blacksmith/Purchase/Images/'+path.name,
                    'sha256':hashlib.sha256((folder/path.name).read_bytes()).hexdigest()})
(HERE/'imports.json').write_text(json.dumps(imports,indent=2),encoding='utf8')
path=ROOT/'extracted-resources/fairygui/Common/images/common_bg_13_1.png'
with Image.open(path) as image:
    image.transpose(Image.Transpose.FLIP_LEFT_RIGHT).save(folder/'common_bg_13_1_flipped.png')
imports.append({'name':'common_bg_13_1_flipped','input':'../tools/equipment-purchase/a/ui-assets/common_bg_13_1_flipped.png',
                'destination':'Assets/Data/Widgets/Blacksmith/Purchase/Images/common_bg_13_1_flipped.png',
                'sha256':hashlib.sha256((folder/'common_bg_13_1_flipped.png').read_bytes()).hexdigest(),
                'derivation':'Original BuyEquipmentBubble.n2 flip1, original untrimmed PNG mirrored horizontally'})
(HERE/'imports.json').write_text(json.dumps(imports,indent=2),encoding='utf8')
products=json.loads((ROOT/'client/Assets/Data/Jsons/Excels/BlacksmithRecipeConfig.bytes').read_text(encoding='utf8'))['data']
original=json.loads((ROOT/'research/config-study/tables/tbheroequip.json').read_text(encoding='utf8'))
selected=[]
for row in original:
    if str(row['ID']) not in products:
        continue
    assert row['Quality']['value']==0 and row['Star']==1, 'This native template covers the current ordinary one-star equipment only.'
    selected.append({'recipeId':row['ID'],'quality':row['Quality'],'tier':row['Tier'],'stars':row['Star'],
                     'sourceIcon':row['Icon'],'iconPath':products[str(row['ID'])]['IconPath']})
(HERE/'equipment-source.json').write_text(json.dumps(selected,ensure_ascii=False,indent=2),encoding='utf8')
