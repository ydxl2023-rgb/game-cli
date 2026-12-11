"""Check formal sprite files and exact source pixels without invoking the shared Unity Editor."""
from pathlib import Path
import hashlib
import json
import re
from PIL import Image

ROOT=Path(__file__).resolve().parents[4]
HERE=Path(__file__).resolve().parent
pairs=[
('Common/Icons/big_gold.png','CommonIcon/big_gold.png'),
('Common/Icons/small_gold.png','CommonIcon/small_gold.png'),
('Home/Story/common_bg_13.png','Common/images/common_bg_13.png'),
('Common/Icons/common_bg_21.png','Common/images/common_bg_21.png'),
*((f'Common/Icons/Equipment_{key}.png',f'EquipmentIcon/Equipment_{key}.png') for key in range(110001,110006)),
('Common/Icons/shop_title_1.png','Common/images/shop_title_1.png'),
('Common/Icons/HeroStarTier1.png','Common/images/common_icon_10.png')]
records=[]
for target,original in pairs:
    target=ROOT/'client/Assets/Data/Widgets'/target
    original=ROOT/'extracted-resources/fairygui'/original
    if not original.exists():
        candidates=list((ROOT/'extracted-resources/fairygui').rglob(original.name))
        assert len(candidates)==1, candidates
        original=candidates[0]
    meta=target.with_suffix('.png.meta').read_text(encoding='utf8')
    source_meta=json.loads(original.with_suffix('.json').read_text(encoding='utf8'))
    with Image.open(original) as source:
        raw=source.convert('RGBA')
        padded=Image.new('RGBA',tuple(source_meta['sprite']['original_size']))
        padded.alpha_composite(raw,tuple(source_meta['sprite']['offset']))
    with Image.open(target) as formal:
        formal=formal.convert('RGBA')
        canonical=Image.alpha_composite(Image.new('RGBA',formal.size),formal)
        padded_match=formal.size==padded.size and canonical.tobytes()==padded.tobytes()
        raw_match=formal.size==raw.size and formal.tobytes()==raw.tobytes()
        assert padded_match or raw_match, target
        size=list(formal.size)
    entry={'target':str(target.relative_to(ROOT)),'source':str(original.relative_to(ROOT)),
           'guid':re.search(r'^guid: (\w+)',meta,re.M)[1],
           'sha256':hashlib.sha256(target.read_bytes()).hexdigest(),
           'sourceSha256':hashlib.sha256(original.read_bytes()).hexdigest(),
           'pixelsMatchPaddedOriginal':padded_match,'pixelsMatchPackedOriginal':raw_match,'size':size,
           'sourceOriginalSize':source_meta['sprite']['original_size'],'sourceOffset':source_meta['sprite']['offset'],
           'textureType':int(re.search(r'^  textureType: (\d+)',meta,re.M)[1]),
           'spriteMode':int(re.search(r'^  spriteMode: (\d+)',meta,re.M)[1])}
    assert entry['textureType']==8 and entry['spriteMode']==1
    records.append(entry)
(HERE/'shared-sprite-check.json').write_text(json.dumps({'scope':'Filesystem, original pixels and native importer metadata only; actual Sprite resolution is checked by M dry-run AssetDatabase', 'sprites':records},ensure_ascii=False,indent=2),encoding='utf8')
layout=[{'path':r['target'].removeprefix('client\\').replace('\\','/'),
         'originalSize':r['sourceOriginalSize'],'offset':r['sourceOffset'],
         'packedSize':r['size'],'guid':r['guid'],'sha256':r['sha256']} for r in records]
(HERE.parent/'sprite-layout.json').write_text(json.dumps(layout,indent=2),encoding='utf8')
fonts=[]
for name in ('fangzhenglanting','hanyijingkai'):
    target=ROOT/'client/Assets/Data/Widgets/Common/Fonts'/(name+'.ttf')
    original=ROOT/'extracted-resources/assets/data/fonts'/(name+'.ttf')
    a=hashlib.sha256(target.read_bytes()).hexdigest()
    b=hashlib.sha256(original.read_bytes()).hexdigest()
    assert a==b
    fonts.append({'path':str(target.relative_to(ROOT)),'source':str(original.relative_to(ROOT)),
                  'sha256':a,'matchesOriginal':True,
                  'guid':re.search(r'^guid: (\w+)',target.with_suffix('.ttf.meta').read_text(encoding='utf8'),re.M)[1]})
(HERE/'font-check.json').write_text(json.dumps(fonts,indent=2),encoding='utf8')
print(json.dumps({'sprites':len(records),'allNativeSpriteMetadata':True,'packedOnly':[r['target'] for r in records if not r['pixelsMatchPaddedOriginal']]}))
