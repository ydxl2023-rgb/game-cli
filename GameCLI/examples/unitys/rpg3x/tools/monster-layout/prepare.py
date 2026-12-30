"""Prepare a GUID-preserving per-monster migration and archive configuration sources."""
import json, hashlib, re, shutil, zipfile
from pathlib import Path

root=Path(__file__).resolve().parents[2]
client=root/'client';old=client/'Assets/Data/Monster';new='Assets/Data/Monsters'
assert old.is_dir(),'The old directory no longer exists; use the saved plan to validate the completed migration.'
out=root/'runs/20261229-monsters-layout';out.mkdir(parents=True,exist_ok=True)
names={'Bandwagon':('Band Wagon','BandWagon'),'Berserker':('Berserker','Berserker'),'Drake':('Drake','Drake'),'Grunt':('Grunt','Grunt'),'HeadHunter':('Head Hunter','HeadHunter'),'HogRider':('Hog Rider','HogRider'),'Minion':('Minion','Minion'),'Warlock':('Warlock','Warlock')}
moves=[]
for name,(folder,model) in names.items():
    for before,after in [
        (f'Animations/{folder}',f'{name}/Animations/Default'),
        (f'Meshes/{model}.fbx',f'{name}/{model}.fbx'),
        (f'Prefabs/{name} Standard.prefab',f'{name}/Prefabs/{name} Standard.prefab'),
        (f'Battle/{name}.prefab',f'{name}/{name}.prefab'),
        (f'Battle/{name}.OverrideController',f'{name}/{name}.OverrideController')]:
        moves.append(dict(source='Assets/Data/Monster/'+before,destination=new+'/'+after))
for folder,destination in [('Materials','Materials'),('Textures','Texture')]:moves.append(dict(source='Assets/Data/Monster/'+folder,destination=new+'/Shared/'+destination))
files=[];mapping={}
for p in sorted(old.rglob('*')):
    if not p.is_file() or p.suffix=='.meta':continue
    source=p.relative_to(client).as_posix()
    move=next(m for m in moves if source==m['source'] or source.startswith(m['source']+'/'))
    destination=move['destination']+source[len(move['source']):]
    assert not (client/destination).exists(),destination
    guid=re.search(r'^guid: (.+)$',Path(str(p)+'.meta').read_text(encoding='utf-8'),re.M).group(1)
    files.append(dict(source=source,destination=destination,guid=guid,sha256=hashlib.sha256(p.read_bytes()).hexdigest()))
    mapping[source]=destination
plan=dict(sourceRoot='Assets/Data/Monster',destinationRoot=new,moves=moves,files=files,names=list(names))
(root/'tools/monster-layout/plan.json').write_text(json.dumps(plan,ensure_ascii=False,indent=2),encoding='utf-8')
(out/'plan.json').write_text(json.dumps(plan,ensure_ascii=False,indent=2),encoding='utf-8')
back=out/'configuration-before';back.mkdir(exist_ok=True)
excel=[]
for p in (root/'config').glob('*.xlsx'):
    with zipfile.ZipFile(p) as z:
        hits=[(n,z.read(n).decode('utf-8')) for n in z.namelist() if n.endswith('.xml') and b'Assets/Data/Monster/' in z.read(n)]
    if hits:
        shutil.copy2(p,back/p.name)
        paths=sorted({before for before in mapping for _,text in hits if before in text})
        unknown=[x for _,text in hits for x in re.findall(r'Assets/Data/Monster/[^<]+',text) if x not in mapping]
        assert not unknown,unknown
        excel.append(dict(file=p.name,paths=paths))
catalog=client/'Assets/Data/SkillTimelines/catalog.json'
shutil.copy2(catalog,back/'catalog.json')
for p in [client/'Assets/Data/Jsons/Excels/CharacterConfig.bytes',root/'config/data/json/CharacterConfig.bytes']:
    shutil.copy2(p,back/(('client-' if 'Assets' in p.parts else 'config-')+p.name))
(out/'excel-sources.json').write_text(json.dumps(excel,ensure_ascii=False,indent=2),encoding='utf-8')
print(json.dumps(dict(monsters=len(names),assetFiles=len(files),moveOperations=len(moves),excelSources=excel),ensure_ascii=False))
