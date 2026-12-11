"""Create v4 native inputs using only proven existing source-identical sprites; preserve v3 inputs."""
from pathlib import Path
import json,hashlib,re
HERE=Path(__file__).resolve().parent;ROOT=HERE.parents[3];OUT=HERE/'ui-input-v4';OUT.mkdir(exist_ok=True)
source=HERE/'ui-input';proposal=ROOT/'client/Library/GameCLI/MultiPartyBattle/deployment-existing-sprite-candidates.json'
rows=json.loads((source/'imports.json').read_text(encoding='utf8'));candidates=json.loads(proposal.read_text(encoding='utf8'));replace={};proof=[]
def sha(p):return hashlib.sha256(p.read_bytes()).hexdigest()
for candidate in candidates:
 row=next(r for r in rows if r['destination']==candidate['new'])
 assert row['sourceAssetID']==candidate['sourceAssetID'] and row['itemId']==candidate['itemId']
 existing=ROOT/'client'/candidate['existing'];meta=existing.with_suffix(existing.suffix+'.meta').read_text(encoding='utf8')
 assert sha(existing)==candidate['sha256']==row['sha256']
 border=list(map(float,re.search(r'spriteBorder: \{x: ([^,]+), y: ([^,]+), z: ([^,]+), w: ([^}]+)\}',meta).groups()))
 assert border==row['border'],(candidate,border,row['border'])
 guid=re.search(r'^guid: (\w+)',meta,re.M).group(1)
 replace[candidate['new']]=candidate['existing'];row.update(reuseExisting=True,existingGuid=guid,previousProposedDestination=candidate['new'],destination=candidate['existing'])
 proof.append(dict(candidate,existingGuid=guid,border=border,existingMetaSha256=hashlib.sha256(meta.encode()).hexdigest()))
for row in rows:
 row.setdefault('reuseExisting',False)
(OUT/'imports.json').write_text(json.dumps(rows,indent=2),encoding='utf8')
bindings=json.loads((source/'bindings.json').read_text(encoding='utf8'))
for row in bindings['appearances']:
 for key in ['BodyIcon','HalfIcon','cardFrame','nameBacking']:row[key]=replace.get(row[key],row[key])
bindings['bodyLoaderMechanism']=dict(authoredSize=[248,284],authoredPosition=[-57,-187],pivot=[.5,1,False],scale=.4,
 setSize='GLoader.UpdateLayout -> GObject.SetSize(w,h,false): x-=pivotX*(w-oldW), y-=pivotY*(h-oldH)',
 finalTopLeftSource=['67 - nativeWidth*0.2','97 - nativeHeight*0.4'],canvasScale=1.5)
(OUT/'bindings.json').write_text(json.dumps(bindings,indent=2),encoding='utf8')
for name in ['UIBattleDeployment','UIBattleDeploymentSlot','UIBattleDeploymentHero']:
 page=json.loads((source/(name+'.json')).read_text(encoding='utf8'));materials=json.loads((source/(name+'.materials.json')).read_text(encoding='utf8'))
 byName={}
 def walk(n):
  byName[n['name']]=n
  for child in n['children']:walk(child)
 walk(page['nodes'][0]);keep=[]
 for asset in materials['assets']:
  if asset['path'] not in replace:keep.append(asset);continue
  for target in asset['usedBy']:byName[target].setdefault('style',{})['sprite']=replace[asset['path']]
 materials['assets']=keep
 # Reused sprites are direct node.style.sprite paths, deliberately excluded from material imports:
 # target UnityCliWebVisualUguiPrefabService.ConfigureSpriteImporters always rewrites listed importer settings.
 (OUT/(name+'.json')).write_text(json.dumps(page,ensure_ascii=False,indent=2),encoding='utf8')
 (OUT/(name+'.materials.json')).write_text(json.dumps(materials,indent=2),encoding='utf8')
(OUT/'reuse-existing.json').write_text(json.dumps(dict(proposal=str(proposal.relative_to(ROOT)),proposalSha256=sha(proposal),count=len(proof),proof=proof),indent=2),encoding='utf8')
print(json.dumps(dict(imports=len(rows),reuseExisting=len(proof),newImages=len(rows)-len(proof),output=str(OUT))))
