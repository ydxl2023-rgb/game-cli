"""Check source-unit bounds and font advances without invoking the shared Unity Editor."""
from pathlib import Path
import json
from PIL import ImageFont

ROOT=Path(__file__).resolve().parents[4]
HERE=Path(__file__).resolve().parent
font=ImageFont.truetype(str(ROOT/'client/Assets/Data/Widgets/Common/Fonts/hanyijingkai.ttf'),39)
heroes=json.loads((ROOT/'client/Assets/Data/Jsons/Excels/BlacksmithHeroConfig.bytes').read_text(encoding='utf8'))['data']
recipes=json.loads((ROOT/'client/Assets/Data/Jsons/Excels/BlacksmithRecipeConfig.bytes').read_text(encoding='utf8'))['data']
values=[]
for hero in heroes.values():
    for after in recipes.values():
        if after['Trade'] not in (hero['Trade'],999):
            continue
        for before in [None]+[r for r in recipes.values() if r['Trade'] in (hero['Trade'],999)]:
            lines=[]
            for title,base,bonus in [('攻击','BaseAttack','Attack'),('生命','BaseHealth','Health'),('护甲','BaseArmor','Armor')]:
                a=hero[base]+(before[bonus] if before else 0)
                b=hero[base]+after[bonus]
                text=f'{title} {a}→{b}'
                lines.append({'text':text,'fontAdvancePixels':font.getlength(text)})
            values.append({'heroId':hero['ID'],'before':before['ID'] if before else None,'after':after['ID'],'lines':lines})
widest=max((line for item in values for line in item['lines']),key=lambda row:row['fontAdvancePixels'])
assert widest['fontAdvancePixels']<=315
bounds={'rootSourceSize':[305,160],'backingSourceRect':[64,39,240,120],
        'textSourceRect':[84,38,210,112],'fontSizeCanvas':39,'pillowFontMetrics':font.getmetrics(),
        'referenceRootScreenX1080':575.9,'backingRight1080':575.9+(64+240)*1.5,
        'textRight1080':575.9+(84+210)*1.5,'rootRight1080':575.9+305*1.5,
        'currentConfigCombinations':len(values),'widestCurrentConfigLine':widest,
        'scope':'Pillow font advance and static source geometry only; Unity TextGenerator line-height, actual projection/safe area and dynamic video remain R acceptance'}
(HERE/'geometry-check.json').write_text(json.dumps(bounds,ensure_ascii=False,indent=2),encoding='utf8')
print(json.dumps(bounds,ensure_ascii=False,indent=2))
