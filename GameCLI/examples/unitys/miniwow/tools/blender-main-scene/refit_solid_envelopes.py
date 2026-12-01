"""Restore undeformed semantic meshes; lock measured world-space dimensions exactly.
Do not squash geometry to chase sprite-camera artifacts: real depth introduces parallax.
"""
import bpy,json,ast,math,random,hashlib
import numpy as np
from pathlib import Path
from mathutils import Vector,Matrix
OUT=Path(__file__).resolve().parent
code=(OUT/'build_locked_volumes.py').read_text(encoding='utf8');tree_ast=ast.parse(code)
# Load geometry definitions only, without rebuilding a scene.
defs=[n for n in tree_ast.body if isinstance(n,(ast.ClassDef,ast.FunctionDef)) and getattr(n,'name','') not in ['material']]
W,T,C,B,BL,S,SL,CAN,DARK,IRON,GOLD,PINE,LEAF,OCHRE,PURPLE,WATER,FIRE,FEATHER=range(18)
exec(compile(ast.Module(body=defs,type_ignores=[]),'geometry-definitions','exec'))
exec(code[code.index('FAMILY={}'):code.index('def create_geometry')])
scene=bpy.data.scenes['Miniwow_LockedVolumes'];source=bpy.data.scenes['Miniwow_ExactSource'];cam=source.camera
right=cam.matrix_world.to_quaternion()@Vector((1,0,0));up=cam.matrix_world.to_quaternion()@Vector((0,1,0))
oldmap={o.get('sourceNodeId'):o for o in source.objects if o.type=='MESH' and o.get('sourceNodeId')}
records=[]
for o in scene.objects:
 if o.type!='MESH' or o.get('type')!='semantic volumetric reconstruction':continue
 node=o['sourceNodeId'];old=oldmap[node];cat=o['originalImageCatalogId'];kind=FAMILY.get(cat,'planks');g=create_geometry(kind,cat)
 ov=np.array([tuple(old.matrix_world@v.co) for v in old.data.vertices]);lo=ov.min(0);hi=ov.max(0);zero=[]
 for k in range(3):
  if hi[k]-lo[k]<.025:
   zero.append(k)
   if k==2:lo[k]=hi[k]-.04
   else:lo[k]-=.02;hi[k]+=.02
 v=np.asarray(g.v,dtype=float);v=(v-v.min(0))/np.maximum(v.max(0)-v.min(0),1e-9)*(hi-lo)+lo
 inv=o.matrix_world.inverted();me=bpy.data.meshes.new('Solid_EnvelopeLocked_'+node);me.from_pydata([inv@Vector(p) for p in v],[],g.f);me.update()
 for m in o.data.materials:me.materials.append(m)
 for face,mi in zip(me.polygons,g.m):face.material_index=mi
 o.data=me
 actual=np.array([tuple(o.matrix_world@p.co) for p in me.vertices]);err=float(max(np.abs(actual.min(0)-lo).max(),np.abs(actual.max(0)-hi).max()))
 matrix_error=max(abs(o.parent.matrix_world[i][j]-old.matrix_world[i][j]) for i in range(4) for j in range(4))
 edgecounts={}
 for face in me.polygons:
  ids=list(face.vertices)
  for a,b in zip(ids,ids[1:]+ids[:1]):key=tuple(sorted((a,b)));edgecounts[key]=edgecounts.get(key,0)+1
 records.append({'node':node,'catalog':cat,'family':kind,'sourceTransformError':matrix_error,'worldBoundsError':err,'newThicknessAxes':zero,'vertices':len(me.vertices),'triangles':sum(len(f.vertices)-2 for f in me.polygons),'openEdges':sum(n==1 for n in edgecounts.values()),'note':'Source nonzero world dimensions locked; new geometry is an inferred 3D reconstruction.'})
report={'records':records,'sourceNavSha256':hashlib.sha256((OUT/'original-nav-triangulation.json').read_bytes()).hexdigest(),'reconstructedInstances':len(records),'maxWorldBoundsError':max(r['worldBoundsError'] for r in records),'maxSourceTransformError':max(r['sourceTransformError'] for r in records),'triangles':sum(r['triangles'] for r in records),'openEdges':sum(r['openEdges'] for r in records),'zeroThicknessExceptions':sum(bool(r['newThicknessAxes']) for r in records),'projectionNote':'3D parallax is no longer the original 2.5D projection. World placement and dimensions, not every source-view pixel, are locked.'}
(OUT/'volumetric-constraints-report.json').write_text(json.dumps(report,indent=2),encoding='utf8')
bpy.ops.wm.save_as_mainfile(filepath=str(OUT/'miniwow-locked-volumes.blend'))
print({k:v for k,v in report.items() if k!='records'})
