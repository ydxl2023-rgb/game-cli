"""Validate the Main/TaskButton source data and numeric profiles used in the HUD."""
from pathlib import Path
import hashlib,json,re,sys
from PIL import Image
import UnityPy
root=Path(__file__).resolve().parents[3]
sys.path.insert(0,str(root/'tools/first-battle/fidelity/exact'))
import decode_ui
cache=root/'client/Library/GameCLI/Continuous/cache106'
inputs=[]
def record(path):
    inputs.append((str(path.relative_to(root)),hashlib.sha256(path.read_bytes()).hexdigest()))
    return path
def bundle(prefix,ids):
    files=list(cache.glob(prefix+'_*.bundle'))
    assert len(files)==1
    env=UnityPy.load(str(record(files[0])))
    data={o.path_id:o.read_typetree() for o in env.objects if o.path_id in ids}
    assert set(ids)==set(data)
    return data
record(root/'extracted-resources/assets/data/ui/atlas/main/main_fui.bytes')
pid=decode_ui.load_package('main')
button=decode_ui.component(decode_ui.ITEMS[pid]['lhvt4v'])
assert button['name']=='TaskButton' and button['controllers'][0]['name']=='status'
assert (button['width'],button['height'])==(340,62)
normal,done,effect,desc,value=button['children'][:5]
assert normal['gears'][0]['pages']==['0','2','3']
assert done['sourceName']=='hub_bg_5_1' and done['gears']==effect['gears']==[dict(kind=0,controller=0,pages=['1'])]
assert effect['name']=='effect' and (effect['x'],effect['y'])==(0,1)
assert value['gears'][0]['values']['1'][0]==[79,236,24,255]
print('TaskButton',pid,'lhvt4v',effect,'progress',value['gears'][0]['values']['1'])
particles=bundle('assets_data_effects_prefabs_ef_ui_shaoguang_renwu_01',[-2550707583253671141,-12960987033888196,3254794591355455947,-366100688280517982,-5921101609753015904,4931805125316077502])
sweep=particles[-2550707583253671141]
initial=sweep['InitialModule']
grad=sweep['ColorModule']['gradient']['maxGradient']
assert initial['maxNumParticles']==1 and initial['startLifetime']['scalar']==1.5 and initial['startSize']['scalar']==2
assert grad['atime1']==30840 and [round(grad[f'key{i}']['a']*255) for i in range(3)]==[160,255,160]
assert particles[-366100688280517982]['m_LocalScale']['x']==156
assert round(particles[-5921101609753015904]['m_LocalPosition']['x'],3)==.073
mid=particles[4931805125316077502]['m_Materials'][0]['m_PathID']
mat=bundle('assets_data_effects_materials',[mid])[mid]
props=mat['m_SavedProperties']
colors=dict(props['m_Colors'])
assert mat['m_Name']=='ef_mat_aperture_28' and colors['_MaskRotate']['r']==100 and round(colors['_Ani2']['a'],2)==.55
assert dict(props['m_Floats'])['_MaskPower']==2
print(mat['m_Name'],mat['m_ValidKeywords'],colors['_MaskRotate'],colors['_Ani2'],initial['startColor']['maxColor'])
ids=[dict(props['m_TexEnvs'])[name]['m_Texture']['m_PathID'] for name in ('_MainTex','_Tex2')]
for key in (3254794591355455947,-12960987033888196):
    p=particles[key]
    ids.append(p['UVModule']['sprites'][0]['sprite']['m_PathID'])
    assert p['InitialModule']['startLifetime']['scalar']==20 and p['looping']
    print(key,'initial alpha',round(p['InitialModule']['startColor']['maxColor']['a']*255))
textures=bundle('assets_data_effects_textures',ids)
names=[textures[k]['m_Name'] for k in ids]
print(names)
assert names==['ef_ui_renwu_1','ef_tex_mask_13','ef_ui_shaoguang_renwu_01_1','ef_ui_shaoguang_renwu_01_2']
imgs=[Image.open(record(root/'extracted-resources/assets/data/effects/textures'/(name+'.png'))) for name in names]
code=root/'client/Assets/Scripts/Systems/Home/UI/HomeTaskHighlight.cs'
if not code.exists():
    code=root/'client/Library/GameCLI/Joint83030/highlight/HomeTaskHighlight.cs'
text=code.read_text(encoding='utf-8-sig')
def values(key):
    return list(map(int,re.findall(r'\d+',re.search(key+r'\s*=\s*\{([^}]+)\}',text).group(1))))
assert values('falloff')[:32]==[imgs[0].getpixel((x,16))[3] for x in range(0,256,8)]
assert values('mask')[:32]==[imgs[1].getpixel((32,y))[3] for y in range(0,64,2)]
assert values('border')==[imgs[2].getpixel((142,y))[3] for y in values('rows')]
assert imgs[3].getpixel((128,24))[3]==179
print('PASS material, two stationary layers, alpha profiles, 1.5 s lifetime, 100 degree mask at 0.55 cycles/s')
for file,sha in inputs:
    print(file,sha)
prefab=(root/'client/Assets/Data/Widgets/Home/UIHome.prefab').read_text(encoding='utf-8-sig')
guid=re.search(r'^guid: (\w+)',code.with_suffix('.cs.meta').read_text(),re.M).group(1)
assert prefab.count('m_Name: HomeTaskHighlight\n')==1 and prefab.count('guid: '+guid)==1
node=prefab.split('m_Name: HomeTaskHighlight\n')[1].split('--- !u!1 &')[0]
parent=re.search(r'm_Father: \{fileID: (\d+)\}',node).group(1)
plate=prefab.split('m_Name: TaskCompleted\n')[1].split('--- !u!1 &')[0]
assert ('--- !u!224 &'+parent+'\n') in plate and 'm_SizeDelta: {x: 510, y: 93}' in plate
assert all(s in node for s in ('m_RaycastTarget: 0','m_Maskable: 1','m_SizeDelta: {x: 0, y: 0}','m_AnchorMax: {x: 1, y: 1}','guid: '+guid))
hud=code.with_name('UIHome.cs').read_text(encoding='utf-8-sig')
assert '#4FEC18' in hud and 'taskCompleted.SetActive(task != null && task.status == TaskStatus.Completed)' in hud
print('PASS one serialized, stretched and nonblocking child, 510x93 plate, completed state and text color')
