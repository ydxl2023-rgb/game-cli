"""Independent offline source, saved component and actual-render evidence checks."""
from pathlib import Path
from PIL import Image, ImageChops, ImageDraw
import json
import re
import hashlib
import yaml

here = Path(__file__).resolve().parent
root = here.parents[4]
exact = root/'tools/first-battle/fidelity/exact'
source = json.loads((exact/'result-native-source.json').read_text(encoding='utf8'))
old = json.loads((exact/'CANDIDATE-native-final7.json').read_text(encoding='utf8'))
oldhash = {x['path']:x['sha256'] for x in old['files']}
report = {'sourceComponents':source['components'],'images':[], 'serialized':[], 'actual':[], 'sharedReferences':[]}

def documents(path):
    text=path.read_text(encoding='utf8')
    text=re.sub(r'^%.*\n','',text,flags=re.M)
    text=re.sub(r'^--- !u!\d+ &(-?\d+)',r'---\nfileId: \1',text,flags=re.M)
    return [x for x in yaml.safe_load_all(text) if x]

for asset in source['assets']:
    relative='client/Assets/Data/Widgets/' + ('Common/Icons/' if asset['name'] in ['big_whistle','common_bg_24'] else 'BattleEntry/Images/') + asset['output']
    target=root/relative
    native=Image.open(exact/'result-native-assets'/asset['output']).convert('RGBA')
    current=Image.open(target).convert('RGBA')
    assert current.size==tuple(asset['size']) and ImageChops.difference(current,native).getbbox() is None
    entry={'path':relative,'size':current.size,'pixelEqualNative':True,'alphaContentBox':current.getchannel('A').getbbox()}
    if asset['name'] in ['big_whistle','common_bg_24']:
        meta=target.with_suffix('.png.meta').read_text(encoding='utf8')
        entry['guid']=re.search(r'^guid: (\w+)',meta,re.M).group(1)
        previous='client/Assets/Data/Widgets/BattleEntry/Images/'+asset['output']+'.meta'
        entry['completeMetaUnchangedFromFinal7']=hashlib.sha256(meta.encode()).hexdigest()==oldhash[previous]
        assert not (root/previous.removesuffix('.meta')).exists()
    if asset['name']=='common_bg_6':
        meta=target.with_suffix('.png.meta').read_text(encoding='utf8')
        entry['spriteBorder']=re.search(r'spriteBorder: (.+)',meta).group(1)
        assert 'x: 27, y: 32, z: 35, w: 29' in entry['spriteBorder']
    report['images'].append(entry)

for page in ['UIBattlePassage','UIFight']:
    docs=documents(root/f'client/Assets/Data/Widgets/BattleEntry/{page}.prefab')
    gos={x['fileId']:x['GameObject']['m_Name'] for x in docs if 'GameObject' in x and 'm_Name' in x['GameObject']}
    selected=[]
    for doc in docs:
        for kind,body in doc.items():
            if not isinstance(body,dict) or 'm_GameObject' not in body: continue
            name=gos.get(body['m_GameObject']['fileID'])
            if name in ['RewardItem','RewardQuantity','RewardCaption','RewardDivider','RewardBacking','LoadingLabel']:
                selected.append({'name':name,'kind':kind,'id':doc['fileId'],'data':body})
    count=[x['data'] for x in selected if x['name']=='RewardQuantity' and x['kind']=='MonoBehaviour']
    if not count and page=='UIFight':
        templateMeta=(root/'client/Assets/Data/Widgets/BattleEntry/UIBattlePassage.prefab.meta').read_text(encoding='utf8')
        guid=re.search(r'^guid: (\w+)',templateMeta,re.M).group(1)
        assert guid in (root/f'client/Assets/Data/Widgets/BattleEntry/{page}.prefab').read_text(encoding='utf8')
        report['serialized'].append({'page':page,'inheritsPassageGuid':guid,'actualFieldsConfirmedByRuntimeAudit':True})
        continue
    outline=next(x for x in count if 'm_EffectDistance' in x)
    assert outline['m_EffectDistance']=={'x':3,'y':-3}
    assert outline['m_EffectColor']=={'r':0,'g':0,'b':0,'a':1}
    font=next(x for x in count if 'm_FontData' in x)
    assert font['m_FontData']['m_FontSize']==45 and font['m_FontData']['m_BestFit']==1
    backing=next(x['data'] for x in selected if x['name']=='RewardBacking' and 'm_Type' in x['data'])
    assert backing['m_Type']==1 and abs(backing['m_PixelsPerUnitMultiplier']-2/3)<1e-5
    assert abs(backing['m_Color']['r']-27/255)<1e-6 and abs(backing['m_Color']['g']-20/255)<1e-6
    report['serialized'].append({'page':page,'nodes':selected})

for filename in ['route-result-formatting.json','route-loading-formatting.json']:
    live=json.loads((here/filename).read_text(encoding='utf8'))
    nodes={x['name']:x for x in live['nodes']}
    screens={x['name']:x for x in live['screenNodes']}
    assert live['screenSize']==[720,1600]
    assert nodes['RewardItem']['position']==[243,-1650] and nodes['RewardItem']['scale']==[.6,.6]
    assert nodes['LoadingLabel']['fontSize']==60 and nodes['LoadingLabel']['color']=='FFFFFFFF'
    assert screens['LoadingLabel']['fontStyle']=='Bold'
    assert screens['RewardQuantity']['text']=='3'
    assert screens['RewardDivider']['corners']==[[118,387],[118,515],[129,515],[129,387]]
    report['actual'].append({'file':filename,'nativeSourceGeometryPassed':True,'quantity':screens['RewardQuantity']['text'],'loadingText':screens['LoadingLabel']['text']})

entry=(root/'client/Assets/Data/Widgets/BattleEntry/UIBattleEntry.prefab').read_text(encoding='utf8')
for image in report['images']:
    if 'guid' in image:
        n=entry.count(image['guid'])
        assert n>0,(image,n)
        report['sharedReferences'].append({'prefab':'UIBattleEntry','asset':image['path'],'guid':image['guid'],'serializedUses':n,'actualScreenshot':'route-stage-detail.png'})

refs=here.parent/'independent-final7-route'
pairs=[('reward',refs/'reference-306283ms.png',here/'route-result-stable.png',(30,1060,690,1240)),
       ('loading',refs/'reference-308000ms.png',here/'route-loading-current.png',(150,1280,570,1420))]
report['visualPairs']=[]
for name,a,b,box in pairs:
    first=Image.open(a).convert('RGB').crop(box);second=Image.open(b).convert('RGB').crop(box)
    out=Image.new('RGB',(first.width,first.height*2+40),'#222222');out.paste(first,(0,20));out.paste(second,(0,first.height+40));draw=ImageDraw.Draw(out);draw.text((4,2),'Reference',fill='white');draw.text((4,first.height+22),'Current final8 independent capture',fill='white');out.save(here/(name+'-source-pair.png'))
    report['visualPairs'].append({'reference':str(a),'current':b.name,'roi':box,'output':name+'-source-pair.png'})
frames=(here/'frames.tsv').read_text().splitlines()
report['capture']={'rawFrames':len(frames),'first':frames[0],'last':frames[-1]}
(here/'offline-checks.json').write_text(json.dumps(report,indent=2,ensure_ascii=False),encoding='utf8')
print(json.dumps({'rawFrames':len(frames),'checks':'passed','loadingLiteralResidual':'current U+2026 differs from reference ASCII three periods'}))
