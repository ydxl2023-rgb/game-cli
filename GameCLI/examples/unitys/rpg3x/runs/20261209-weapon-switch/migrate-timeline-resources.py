import json,re,shutil,hashlib
from pathlib import Path
root=Path(__file__).resolve().parents[2]
client=root/'client'
source=Path('D:/Works/rpg3x/master/v0/client/client/Assets')
def guid(path):
    match=re.search(r'^guid: (\w+)',path.read_text(errors='ignore'),re.M)
    return match.group(1) if match else None
index={guid(p):Path(str(p)[:-5]) for p in source.rglob('*.meta') if p.is_file()}
existing={}
for folder in [client/'Assets',client/'LocalPackages']:
    for p in folder.rglob('*.meta'):
        if p.is_file():existing[guid(p)]=str(p)[:-5]
catalog=json.loads((client/'Assets/Data/SkillTimelines/catalog.json').read_text())
roots=sorted({entry['path'] for skill in catalog['skills'] for kind in ['effects','sounds'] for entry in skill[kind]})
queue=[source/path.removeprefix('Assets/Data/') for path in roots]
seen=set();copied=[];retained=[];scripts=[];missing=[]
while queue:
    asset=queue.pop()
    if asset in seen:continue
    seen.add(asset)
    if not asset.is_file():missing.append(str(asset));continue
    meta=Path(str(asset)+'.meta')
    identity=guid(meta) if meta.exists() else None
    if asset.suffix=='.cs':
        scripts.append({'source':str(asset),'guid':identity,'resolved':existing.get(identity)})
        if identity not in existing:missing.append('unmapped script '+str(asset))
        continue
    target=client/'Assets/Data'/asset.relative_to(source)
    if target.exists():
        target_meta=Path(str(target)+'.meta')
        if identity and target_meta.exists() and guid(target_meta)!=identity:
            raise RuntimeError('GUID mismatch '+str(target))
        retained.append(str(target))
    elif identity in existing:
        retained.append(existing[identity])
    else:
        target.parent.mkdir(parents=True,exist_ok=True)
        shutil.copy2(asset,target)
        if meta.exists():shutil.copy2(meta,Path(str(target)+'.meta'))
        copied.append(str(target));existing[identity]=str(target)
    for data in [asset,meta]:
        if not data.exists():continue
        raw=data.read_bytes()
        if b'\x00' in raw[:1024]:continue
        for ref in re.findall(rb'guid: ([a-f0-9]{32})',raw):
            key=ref.decode()
            if key.startswith('0000000000000000'):continue
            if key in index:queue.append(index[key])
            elif key not in existing:missing.append('unresolved GUID '+key+' in '+str(data))
report={'roots':roots,'assetCount':len(seen),'copied':copied,'retained':retained,'scripts':scripts,'missing':sorted(set(missing))}
(root/'runs/20261209-weapon-switch/resource-migration.json').write_text(json.dumps(report,indent=2))
print(json.dumps({'roots':len(roots),'assets':len(seen),'copied':len(copied),'retained':len(retained),'scripts':scripts,'missing':report['missing']},indent=2))
