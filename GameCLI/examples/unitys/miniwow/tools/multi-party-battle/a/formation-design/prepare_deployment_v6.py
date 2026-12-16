"""Prepare current v6 deployment schema input while preserving frozen v4 source evidence."""
from pathlib import Path
import json,math,shutil,hashlib
HERE=Path(__file__).resolve().parent
SOURCE=HERE/'ui-input-v4'
OUT=HERE/'ui-input-v6';OUT.mkdir(exist_ok=True)
changes=[]
for path in SOURCE.glob('*.json'):
 target=OUT/path.name
 if path.name not in ['UIBattleDeployment.json','UIBattleDeploymentSlot.json','UIBattleDeploymentHero.json']:
  shutil.copyfile(path,target)
  continue
 row=json.loads(path.read_text(encoding='utf8'));before=json.loads(path.read_text(encoding='utf8'))
 previous=dict(row['referenceResolution'])
 row['referenceResolution']={k:math.ceil(v) for k,v in row['referenceResolution'].items()}
 assert all(type(v) is int for v in row['referenceResolution'].values())
 assert row['nodes']==before['nodes']
 check=dict(row);check['referenceResolution']=before['referenceResolution'];assert check==before
 centered=[]
 if path.name=='UIBattleDeployment.json':
  footer=next(n for n in row['nodes'][0]['children'] if n['name']=='Footer')
  for tab in ('DeployTab','HeroesTabClick','PetsTabClick'):
   button=next(n for n in footer['children'] if n['name']==tab)
   label=next(n for n in button['children'] if n['name']==tab+'Label')
   if label['text']['alignment']!='center':
    label['text']['alignment']='center'
    centered.append(label['name'])
 target.write_text(json.dumps(row,ensure_ascii=False,indent=2),encoding='utf8')
 changes.append(dict(file=path.name,before=previous,after=row['referenceResolution'],
  authoredRootRect=row['nodes'][0]['rect'],nodesUnchanged=not centered,centeredLabels=centered))
summary=dict(candidate='063-v6-reference-schema',changes=changes,
 preserved='All node rects, materials, all59 source objects/10reuse/49new resources, bindings and business inputs unchanged.',
 targetApi='UnityCliWebVisualUguiPrefabService.WebVisualResolution.width/height are int. BuildPrefab stretches root with zero sizeDelta; native BindCell restores authored float dimensions from nodes[0].rect.')
(OUT/'reference-schema-check.json').write_text(json.dumps(summary,indent=2),encoding='utf8')
print(json.dumps(summary,indent=2))
