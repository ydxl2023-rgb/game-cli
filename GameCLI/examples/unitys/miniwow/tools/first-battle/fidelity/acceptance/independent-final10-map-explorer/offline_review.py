"""Offline source pixels, native clip records, serialized bindings and runtime evidence checks."""
from pathlib import Path
from PIL import Image, ImageChops, ImageDraw
import hashlib
import importlib.util
import json
import re
import yaml

here=Path(__file__).resolve().parent
root=here.parents[4]
exact=root/'tools/first-battle/fidelity/exact'
source=json.loads((exact/'map-explorer-assets/sources.json').read_text(encoding='utf8'))
binding=json.loads((exact/'map-explorer-assets/binding.json').read_text(encoding='utf8'))
manifest=json.loads((exact/'CANDIDATE-native-final10.json').read_text(encoding='utf8'))
hashes={x['path']:x['sha256'] for x in manifest['files']}
result={'staticPixels':[],'nativeClips':[],'liveGeometry':[],'serialized':{},'actualPhases':[]}

def assert_frozen(path):
    relative=path.relative_to(root).as_posix()
    assert hashlib.sha256(path.read_bytes()).hexdigest()==hashes[relative],relative

def equal_pixels(native,target,label):
    actual=Image.open(target).convert('RGBA')
    assert actual.size==native.size and ImageChops.difference(actual,native).getbbox() is None,label
    assert_frozen(target)
    result['staticPixels'].append({'label':label,'path':target.relative_to(root).as_posix(),'size':actual.size,'pixelEqualNative':True})

for asset in source['assets']:
    path=root/asset['source'];meta=json.loads(path.with_suffix('.json').read_text(encoding='utf8'))
    assert hashlib.sha256(path.read_bytes()).hexdigest()==asset['sourceSha256']
    native=Image.new('RGBA',tuple(meta['sprite']['original_size']))
    native.alpha_composite(Image.open(path).convert('RGBA'),tuple(meta['sprite']['offset']))
    shared='/Common/' in asset['source'] or '/CommonIcon/' in asset['source'] or asset['node']['sourceName']=='common_bg_27'
    target=root/'client/Assets/Data/Widgets'/('Common/Icons' if shared else 'BattleEntry/MapExplorer')/asset['output']
    equal_pixels(native,target,asset['node']['name'])

for portrait in binding['portraits']:
    path=root/portrait['source'];meta=json.loads(path.with_suffix('.json').read_text(encoding='utf8'))
    native=Image.new('RGBA',tuple(meta['sprite']['original_size']))
    native.alpha_composite(Image.open(path).convert('RGBA'),tuple(meta['sprite']['offset']))
    assert native.size==(226,226)
    equal_pixels(native,root/'client/Assets/Data/Widgets/Common/Icons'/portrait['output'],'rawPortrait'+str(portrait['heroId']))

segment=source['actionPower']['nativeItem'];path=root/segment['source'];meta=json.loads(path.with_suffix('.json').read_text(encoding='utf8'))
native=Image.new('RGBA',tuple(meta['sprite']['original_size']));native.alpha_composite(Image.open(path).convert('RGBA'),tuple(meta['sprite']['offset']))
equal_pixels(native,root/'client/Assets/Data/Widgets/BattleEntry/MapExplorer/action_power_segment.png','nativeActionPower')

spec=importlib.util.spec_from_file_location('native_clip_reader',exact/'prepare_map_explorer_assets.py')
reader=importlib.util.module_from_spec(spec);spec.loader.exec_module(reader)
decoded=reader.movie_clips() # Pure native byte reader; main/import/write is never called.
for clip in source['clips']:
    original=decoded[clip['node']['source']];stored=clip['native']
    assert original['intervalMs']==stored['intervalMs'] and original['swing']==stored['swing'] and original['repeatDelayMs']==stored['repeatDelayMs']
    assert len(original['frames'])==len(stored['frames'])
    for a,b in zip(original['frames'],stored['frames']):
        for field in ['rect','addDelayMs','spriteId']:assert a[field]==b[field]
        native=Image.new('RGBA',(original['width'],original['height']))
        if b['spriteId'] is not None:native.alpha_composite(Image.open(root/b['source']).convert('RGBA'),tuple(b['rect'][:2]))
        equal_pixels(native,root/'client/Assets/Data/Widgets/BattleEntry/MapExplorer'/b['output'],b['output'])
    result['nativeClips'].append({'name':original['name'],'intervalMs':original['intervalMs'],'frames':len(original['frames']),
        'additionalDelays':[[i,x['addDelayMs']] for i,x in enumerate(original['frames']) if x['addDelayMs']],
        'swing':original['swing'],'repeatDelayMs':original['repeatDelayMs']})

prefab=root/'client/Assets/Data/Widgets/BattleEntry/UIBattleEntry.prefab';assert_frozen(prefab)
text=prefab.read_text(encoding='utf8');clean=re.sub(r'^%.*\n','',text,flags=re.M);clean=re.sub(r'^--- !u!\d+ &(-?\d+)',r'---\nfileId: \1',clean,flags=re.M)
docs=list(yaml.safe_load_all(clean));objects={d['fileId']:d for d in docs if d}
view_meta=(root/'client/Assets/Scripts/Systems/BattleEntry/BattleMapExplorerView.cs.meta').read_text(encoding='utf8');view_guid=re.search(r'^guid: (\w+)',view_meta,re.M).group(1)
views=[x['MonoBehaviour'] for x in docs if x and x.get('MonoBehaviour',{}).get('m_Script',{}).get('guid')==view_guid]
assert len(views)==6
listeners=[]
for view in views:
    assert all(len(view[k])==5 for k in ['qualities','professions','actionPower','clips'])
    for key in ['qualities','professions','actionPower','selectedDecorations']:
        assert all(x['fileID'] in objects for x in view[key])
    for clip in view['clips']:
        matching=next(c for c in source['clips'] if source['controllers'][2]['pages'][clip['state']][0]==c['node']['gears'][0]['pages'][0])
        times=[(matching['native']['intervalMs']+f['addDelayMs'])/1000 for f in matching['native']['frames']]
        assert len(clip['frames'])==len(times) and all(abs(a-b)<1e-6 for a,b in zip(clip['durations'],times))
    go=view['m_GameObject']['fileID']
    button=next(x['MonoBehaviour'] for x in docs if x and x.get('MonoBehaviour',{}).get('m_GameObject',{}).get('fileID')==go and 'm_OnClick' in x.get('MonoBehaviour',{}))
    calls=button['m_OnClick']['m_PersistentCalls']['m_Calls'];assert len(calls)==1 and calls[0]['m_MethodName']=='Select'
    listeners.append({'gameObject':go,'calls':len(calls),'method':calls[0]['m_MethodName']})
result['serialized']={'sixMarkerViews':True,'validFixedArrays':True,'nativeDurationsAllSix':True,'oneListenerPerMarker':listeners,'prefabSha256':hashlib.sha256(prefab.read_bytes()).hexdigest()}

for state in range(6):
    live=json.loads((here/f'map-explorer-independent-state-{state}.json').read_text(encoding='utf8'))
    active=[x for x in live['markers'] if x['active']]
    assert [x['heroId'] for x in active]==[125,129,133]
    assert [len(x['power']) for x in active]==[0,2,5]
    for index,marker in enumerate(active):
        assert marker['portraitPosition']==[-10.5,4.5] and marker['portraitSize']==[339,339] and marker['portraitScale']==[.47,.47]
        assert marker['size']==[135,139.5] and marker['pivot']==[.5,0]
        assert marker['quality']==[1] and marker['profession']==[index]
        assert marker['selection']==([True,True] if index==0 else [False,False])
    result['liveGeometry'].append({'state':state,'threeDetachedSamples':True,'sourceGeometryAndControllersPassed':True,'durableHash':live['durableHash']})

events=json.loads((here/'events.json').read_text(encoding='utf8'))
for phase in ['Leaving','Traveling','Executing','Returning','Completed']:
    records=[x['data'] for x in events if x['label']=='actual-introductory-journey' and x['data']['phase']==phase]
    expected={'Leaving':0,'Traveling':1,'Executing':1,'Returning':0,'Completed':0}[phase]
    assert records and all(len(r['actual'])==expected and sum(r['occupied'])==expected and sum(m['active'] for m in r['markers'])==expected for r in records)
    world=json.loads((here/f'map-explorer-world-{phase}.json').read_text(encoding='utf8'))
    result['actualPhases'].append({'phase':phase,'samples':len(records),'occupancy':expected,'energy':records[0]['energy'],'health':records[0]['health'],'world':world})
result['scope']={'realJourneys':1,'syntheticThreeHeroesAreNotDispatched':True,'durablePerHeroStaminaOwner':'incomplete','exactOriginalCurveSampler':'incomplete'}
(here/'offline-checks.json').write_text(json.dumps(result,ensure_ascii=False,indent=2),encoding='utf8')
print(json.dumps({'pixelAssets':len(result['staticPixels']),'nativeFrames':sum(x['frames'] for x in result['nativeClips']),'staticAndRuntimeChecks':'passed'}))
