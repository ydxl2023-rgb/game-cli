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
 target.write_text(json.dumps(row,ensure_ascii=False,indent=2),encoding='utf8')
 changes.append(dict(file=path.name,before=previous,after=row['referenceResolution'],
  authoredRootRect=row['nodes'][0]['rect'],nodesUnchanged=True))
summary=dict(candidate='063-v6-reference-schema',changes=changes,
 preserved='All nodes/root rects, materials, all59 source objects/10reuse/49new resources, bindings and business inputs unchanged.',
 targetApi='UnityCliWebVisualUguiPrefabService.WebVisualResolution.width/height are int. BuildPrefab stretches root with zero sizeDelta; native BindCell restores authored float dimensions from nodes[0].rect.')
(OUT/'reference-schema-check.json').write_text(json.dumps(summary,indent=2),encoding='utf8')
print(json.dumps(summary,indent=2))
