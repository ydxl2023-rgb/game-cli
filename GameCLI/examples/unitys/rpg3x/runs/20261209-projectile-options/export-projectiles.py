from pathlib import Path
import re,json
root=Path(__file__).resolve().parents[2]
source=Path('D:/Works/rpg3x/master/v0/client/client/Assets')
index={}
for meta in source.rglob('*.meta'):
    if not meta.is_file():continue
    match=re.search(r'^guid: (\w+)',meta.read_text(errors='ignore'),re.M)
    if match:index[match.group(1)]=Path(str(meta)[:-5])
bullet_guid=next(key for key,path in index.items() if path.name=='XBulletComponent.cs')
file=root/'client/Assets/Data/SkillTimelines/catalog.json'
catalog=json.loads(file.read_text());battle=catalog['battlePresentation'];definitions={}
for key,path in battle['bullets'].items():
    original=source/path.removeprefix('Assets/Data/')
    text=original.read_text()
    block=next(block for block in text.split('--- !u!') if 'guid: '+bullet_guid in block)
    definition={}
    for name,default in [('speed',10),('lifetime',10),('gravity',0),('trace',True),('height',1),('euler',True)]:
        match=re.search(r'^  '+name+r': (.*)$',block,re.M)
        value=float(match.group(1)) if match else default
        definition['minimumHeight' if name=='height' else name]=bool(value) if isinstance(default,bool) else value
    for name in ['fireEffect','hitEffect']:
        match=re.search(name+r'Prefab:.*guid: (\w+)',block)
        definition[name+'Path']='Assets/Data/'+index[match.group(1)].relative_to(source).as_posix() if match else None
    object_id=re.search(r'm_GameObject: \{fileID: (\d+)\}',block).group(1)
    components=[part for part in text.split('--- !u!') if 'm_GameObject: {fileID: '+object_id+'}' in part]
    transform=next(part for part in components if part.startswith('4 &'))
    scale=re.search(r'm_LocalScale: \{x: ([^,]+), y: ([^,]+), z: ([^}]+)',transform)
    collider=next((part for part in components if part.startswith('65 &')),None)
    size=re.search(r'm_Size: \{x: ([^,]+), y: ([^,]+), z: ([^}]+)',collider) if collider else None
    extents=[float(value) for value in size.groups()] if size else [1,1,1]
    scales=[abs(float(value)) for value in scale.groups()]
    definition['radius']=max(size*scale for size,scale in zip(extents,scales))*0.5
    definitions[key]=definition
battle['projectiles']=definitions
battle['projectileSpeeds']={key:value['speed'] for key,value in definitions.items()}
battle['projectileLifetimes']={key:value['lifetime'] for key,value in definitions.items()}
file.write_text(json.dumps(catalog,indent=2,ensure_ascii=False)+'\n')
(root/'runs/20261209-projectile-options/source-projectiles.json').write_text(json.dumps(definitions,indent=2))
print(json.dumps(definitions,indent=2))
