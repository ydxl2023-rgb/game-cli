from pathlib import Path
import json
root=Path.cwd();source=root/'extracted-resources/assets/data/models/building/WeaponStore';out=root/'tools/growth-capability-batch/b'
objects={}
for p in source.rglob('*.json'):
 try:r=json.loads(p.read_text(encoding='utf8'))
 except:continue
 if '__' in p.stem:
  stem=p.stem.split('__')[0]
  if stem.lstrip('-').isdigit():objects[int(stem)]=(p,r)
byTransform={}
for p in list((source/'_subassets/GameObject').glob('*.json'))+list(source.glob('*.json')):
 r=json.loads(p.read_text(encoding='utf8'))
 if 'm_Component' in r:
  for c in r['m_Component']:
   tid=c['component']['m_PathID']
   if tid in objects and objects[tid][0].parent.name=='Transform':byTransform[tid]=(p,r)
meshIds=set();materialIds=set();rows=[]
def node(tid,parent):
 p,t=objects[tid];gpath,g=byTransform[tid]
 comps=[]
 for c in g['m_Component']:
  if c['component']['m_PathID'] in objects:
   cp,cd=objects[c['component']['m_PathID']]
   if cp.parent.name=='MeshFilter':meshIds.add(cd['m_Mesh']['m_PathID'])
   if cp.parent.name=='MeshRenderer':materialIds.update(x['m_PathID'] for x in cd['m_Materials'])
   comps.append(cp.parent.name)
 rows.append((tid,g['m_Name'],comps))
 for c in t['m_Children']:node(c['m_PathID'],tid)
node(-8529873427945304479,0)
print('nodes',len(rows),rows);print('mesh ids',sorted(meshIds));print('material ids',sorted(materialIds))
available={}
for p in (root/'tools/main-scene').rglob('asset-manifest.json'):
 for r in json.loads(p.read_text(encoding='utf8')):
  if int(r.get('pathId',0)) in meshIds|materialIds:available[int(r['pathId'])]=(p.parent,r)
print('missing',meshIds|materialIds-set(available));print('available',sorted(available))
(out/'model-object-summary.json').write_text(json.dumps({'nodes':rows,'meshes':sorted(meshIds),'materials':sorted(materialIds),'available':{k:{'path':str(p),'receipt':r} for k,(p,r) in available.items()}},indent=2),encoding='utf8')
