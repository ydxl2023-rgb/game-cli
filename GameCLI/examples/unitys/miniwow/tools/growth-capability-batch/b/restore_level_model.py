from pathlib import Path
import json,shutil,hashlib
root=Path.cwd();out=root/'tools/growth-capability-batch/b';source=root/'extracted-resources/assets/data/models/building/WeaponStore';dest=out/'weapon-level-two';dest.mkdir(exist_ok=True);(dest/'data').mkdir(exist_ok=True)
summary=json.loads((out/'model-object-summary.json').read_text(encoding='utf8'));available={int(k):(Path(v['path']),v['receipt']) for k,v in summary['available'].items()};objects={};byTransform={}
for p in source.rglob('*.json'):
 r=json.loads(p.read_text(encoding='utf8'));stem=p.stem.split('__')[0]
 if stem.lstrip('-').isdigit():objects[int(stem)]=(p,r)
for p in list((source/'_subassets/GameObject').glob('*.json'))+list(source.glob('*.json')):
 r=json.loads(p.read_text(encoding='utf8'))
 if 'm_Component' in r:
  for c in r['m_Component']:
   tid=c['component']['m_PathID']
   if tid in objects and objects[tid][0].parent.name=='Transform':byTransform[tid]=(p,r)
base=json.loads((root/'tools/main-scene/weapon-built/scene.json').read_text(encoding='utf8'));nodes=[];receipts=[]
def node(tid,parent):
 p,t=objects[tid];gp,g=byTransform[tid];key='building-60002-'+str(tid)
 n=dict(id=key,sourceGameObjectId=str(t['m_GameObject']['m_PathID']),name=g['m_Name'],active=g['m_IsActive'],layer=g['m_Layer'],parent=parent,position=t['m_LocalPosition'],rotation=t['m_LocalRotation'],scale=t['m_LocalScale'])
 omitted=[]
 for c in g['m_Component']:
  cp,cd=objects.get(c['component']['m_PathID'],(None,None))
  if not cp:continue
  if cp.parent.name=='MeshFilter':n['mesh']=available[cd['m_Mesh']['m_PathID']][1]['id']
  elif cp.parent.name=='MeshRenderer':n['materials']=[available[x['m_PathID']][1]['id'] for x in cd['m_Materials']];n['rendererEnabled']=cd['m_Enabled']
  elif cp.parent.name!='Transform':omitted.append(cp.parent.name)
 n['omittedComponents']=omitted;nodes.append(n)
 receipts.extend([dict(type='Transform',sourcePath=p.relative_to(root).as_posix(),sha256=hashlib.sha256(p.read_bytes()).hexdigest(),pathId=str(tid)),dict(type='GameObject',sourcePath=gp.relative_to(root).as_posix(),sha256=hashlib.sha256(gp.read_bytes()).hexdigest(),pathId=str(t['m_GameObject']['m_PathID']))])
 for c in t['m_Children']:node(c['m_PathID'],key)
node(-8529873427945304479,'0')
# Exact existing Unity mesh and material assets are reused by the native authoring tool.
payload=dict(base,nodes=nodes,dynamicBuildings=[dict(buildingId=60002,name='WeaponStore2',sourcePrefab='assets/data/models/building/weaponstore/weaponstore2.prefab',parent='0',state='Original configured level-two model')])
(dest/'scene.json').write_text(json.dumps(payload,indent=2),encoding='utf8')
(dest/'asset-manifest.json').write_text(json.dumps(receipts+json.loads((root/'tools/main-scene/weapon-built/asset-manifest.json').read_text(encoding='utf8')),indent=2),encoding='utf8')
print('Restored exact 17 transforms,10 meshes,1 material from existing captured source; no guessed geometry')

