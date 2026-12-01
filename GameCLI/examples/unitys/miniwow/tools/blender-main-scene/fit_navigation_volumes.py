"""Fit solids to the user-approved camera measurements and original navigation.
Source transforms remain untouched. Depth/back faces are inferred, not recovered.
"""
import bpy,json,ast,math,random,hashlib
import numpy as np
from pathlib import Path
from mathutils import Vector,Matrix
OUT=Path(__file__).resolve().parent
code=(OUT/'build_locked_volumes.py').read_text(encoding='utf8')
defs=[n for n in ast.parse(code).body if isinstance(n,(ast.ClassDef,ast.FunctionDef)) and getattr(n,'name','')!='material']
W,T,C,B,BL,S,SL,CAN,DARK,IRON,GOLD,PINE,LEAF,OCHRE,PURPLE,WATER,FIRE,FEATHER=range(18)
exec(compile(ast.Module(body=defs,type_ignores=[]),'geometry-definitions','exec'))
exec(code[code.index('FAMILY={}'):code.index('def create_geometry')])
scene=bpy.data.scenes['Miniwow_LockedVolumes'];source=bpy.data.scenes['Miniwow_ExactSource'];cam=source.camera
bpy.context.window.scene=scene
basis=cam.matrix_world.to_quaternion()
right=np.array(basis@Vector((1,0,0)));up=np.array(basis@Vector((0,1,0)));toward=np.array(basis@Vector((0,0,1)))
q=toward.copy();q[2]=0;q/=np.linalg.norm(q)
oldmap={o.get('sourceNodeId'):o for o in source.objects if o.type=='MESH' and o.get('sourceNodeId')}
nav=json.loads((OUT/'original-nav-triangulation.json').read_text(encoding='utf8'))
nv=np.array([[p['x'],p['z'],p['y']-35] for p in nav['vertices']]);nt=nv[np.array(nav['indices']).reshape(-1,3)]
nt=nt[np.array(nav['reachableFromOriginalSpawn'],dtype=bool)]
floor=float(nav['originalSpawnOnNavigation']['y'])-35
def in_navigation(points):
 if len(points)==0:return np.zeros(0,dtype=bool)
 p=np.asarray(points)[:,:2];a=nt[:,0,:2];u=nt[:,1,:2]-a;v=nt[:,2,:2]-a
 den=u[:,0]*v[:,1]-u[:,1]*v[:,0];valid=np.abs(den)>1e-8
 a=a[valid];u=u[valid];v=v[valid];den=den[valid]
 d=p[:,None,:]-a[None,:,:]
 s=(d[:,:,0]*v[None,:,1]-d[:,:,1]*v[None,:,0])/den
 t=(u[None,:,0]*d[:,:,1]-u[None,:,1]*d[:,:,0])/den
 return ((s>=0)&(t>=0)&(s+t<=1)).any(1)
def slice_points(v,edges):
 # Sample the actual mesh surface at agent-body heights, not its bounding box.
 points=[]
 for z in [floor+.25,floor+.65,floor+1.05]:
  a=v[edges[:,0]];b=v[edges[:,1]];mask=(a[:,2]<z)&(b[:,2]>=z)|(b[:,2]<z)&(a[:,2]>=z)
  a=a[mask];b=b[mask]
  if len(a):points.extend(a+(b-a)*((z-a[:,2])/(b[:,2]-a[:,2]))[:,None])
 return np.asarray(points)
def fitted(raw,ratio,depth,tu,tv,bottom):
 v=raw.copy();v[:,1]*=ratio
 width=np.ptp(v@right);v[:,:2]*=np.ptp(tu)/max(width,1e-6)
 # Horizontal depth can vary without changing the camera's horizontal span.
 v+=(depth-1)*(v@q)[:,None]*q
 v[:,2]-=v[:,2].min()
 # Ensure a substantial vertical volume is available even for oblique sprite planes.
 baseheight=np.ptp(v[:,:2]@up[:2]);target=np.ptp(tv)
 if baseheight>target*.78:
  k=target*.78/baseheight;v+=(k-1)*(v@q)[:,None]*q
 lo=0.;hi=max(1.,target*8)
 for _ in range(35):
  mid=(lo+hi)/2;vv=v.copy();vv[:,2]*=mid
  if np.ptp(vv@up)>target:hi=mid
  else:lo=mid
 v[:,2]*=(lo+hi)/2
 delta=right*((tu.min()+tu.max()-((v@right).min()+(v@right).max()))/2)+up*((tv.min()+tv.max()-((v@up).min()+(v@up).max()))/2)
 delta+=toward*((bottom-(v[:,2]+delta[2]).min())/toward[2]);v+=delta
 return v
records=[]
blocking={'tower','inn','tent','pavilion','wellrim','tree','pine','dead','rock','bush','pillar','stonewall','stoneblock','crate','barrel','forgebase','rubble','planks','grave','sign','post','gryphon'}
for o in list(scene.objects):
 if o.type!='MESH' or o.get('type')!='semantic volumetric reconstruction':continue
 node=o['sourceNodeId'];cat=o['originalImageCatalogId'];kind=FAMILY.get(cat,'planks');old=oldmap[node]
 random.seed(41+int(cat));g=create_geometry(kind,cat);raw=np.array(g.v,dtype=float)
 ov=np.array([tuple(old.matrix_world@v.co) for v in old.data.vertices]);tu=ov@right;tv=ov@up
 bottom=floor
 if kind in ['bridge','pit','coin','wellrim','wellroof','rope','arch','roof','rail','chimney','cliff'] or cat==213:bottom=float(ov[:,2].min())
 edges=np.array(list(set(tuple(sorted((a,b))) for f in g.f for a,b in zip(f,f[1:]+f[:1]))))
 choices=[]
 ratios=[1,.85,1.15] if kind in blocking else [1]
 for ratio in ratios:
  for depth in ([.7,.85,1] if kind in ['tree','bush','inn','tent'] else [1,.8,.6] if kind in blocking else [1]):
   v=fitted(raw,ratio,depth,tu,tv,bottom)
   pts=slice_points(v,edges) if kind in blocking else np.zeros((0,3))
   hits=int(in_navigation(pts).sum());rate=hits/max(1,len(pts))
   preferred=.7 if kind in ['tree','bush'] else 1
   distortion=abs(math.log(ratio))+1.2*abs(math.log(depth/preferred))
   choices.append((hits>0,rate,distortion,v,ratio,depth,hits,len(pts)))
 chosen=min(choices,key=lambda x:(x[0],round(x[1],3),x[2]));_,rate,_,v,ratio,depth,hits,samples=chosen
 inv=o.matrix_world.inverted();me=bpy.data.meshes.new('NavCameraSolid_'+node);me.from_pydata([inv@Vector(p) for p in v],[],g.f);me.update()
 for m in o.data.materials:me.materials.append(m)
 for face,mi in zip(me.polygons,g.m):
  face.material_index=mi
  if kind in ['tree','bush'] and mi in [PINE,LEAF,OCHRE,PURPLE]:face.use_smooth=True
 o.data=me;o['dimensionBasis']='Original navigation + original anchor + original camera bounds; inferred depth'
 actual=np.array([tuple(o.matrix_world@p.co) for p in me.vertices]);au=actual@right;av=actual@up
 error=float(max(abs(au.min()-tu.min()),abs(au.max()-tu.max()),abs(av.min()-tv.min()),abs(av.max()-tv.max())))
 records.append({'node':node,'catalog':cat,'family':kind,'cameraBoundsError':error,'sourceAnchorError':max(abs(o.parent.matrix_world[i][j]-old.matrix_world[i][j]) for i in range(4) for j in range(4)),'navigationSurfaceHits':hits,'navigationSurfaceSamples':samples,'ratio':ratio,'depth':depth,'min':actual.min(0).tolist(),'max':actual.max(0).tolist(),'triangles':sum(len(f)-2 for f in g.f)})
palette=[(.09,.035,.016),(.23,.10,.036),(.39,.21,.08),(.045,.12,.27),(.09,.23,.45),(.19,.16,.19),(.33,.27,.24),(.46,.31,.16),(.022,.016,.014),(.065,.06,.075),(.8,.43,.055),(.045,.09,.085),(.07,.12,.06),(.18,.17,.06),(.11,.075,.15),(.055,.13,.14),(.95,.25,.035),(.63,.57,.4)]
used=set()
for o in scene.objects:
 if o.type=='MESH' and o.get('type')=='semantic volumetric reconstruction':
  for i,m in enumerate(o.data.materials):
   if m in used:continue
   used.add(m);c=(*palette[i],1);m.diffuse_color=c
   next(n for n in m.node_tree.nodes if n.type=='BSDF_PRINCIPLED').inputs['Base Color'].default_value=c
scene['dimensionBasis']='User confirmed navigation footprint and camera-visible size; additional depth allowed.'
report={'dimensionBasis':scene['dimensionBasis'],'records':records,'sourceNavSha256':hashlib.sha256((OUT/'original-nav-triangulation.json').read_bytes()).hexdigest(),'instances':len(records),'maxCameraBoundsError':max(r['cameraBoundsError'] for r in records),'maxSourceAnchorError':max(r['sourceAnchorError'] for r in records),'navigationSurfaceHitObjects':sum(r['navigationSurfaceHits']>0 for r in records),'navigationCheck':'Surface-edge intersections at 0.25, 0.65, 1.05m above original spawn plane; original reachable triangles only. Screening, not final collision certification.','triangles':sum(r['triangles'] for r in records),'limitations':['Back surfaces and depth inferred from original artwork.','Camera bounds match does not prove exact silhouette.']}
(OUT/'volumetric-constraints-report.json').write_text(json.dumps(report,ensure_ascii=False,indent=2),encoding='utf8')
bpy.context.view_layer.update();bpy.ops.wm.save_as_mainfile(filepath=str(OUT/'miniwow-locked-volumes.blend'))
print({k:v for k,v in report.items() if k!='records'})
print('NAV_HITS',[(r['node'],r['family'],r['navigationSurfaceHits'],r['navigationSurfaceSamples']) for r in records if r['navigationSurfaceHits']])
