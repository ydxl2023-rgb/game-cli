import bpy,json,ast,math,random,hashlib
import numpy as np
from pathlib import Path
from mathutils import Vector,Matrix
from mathutils.bvhtree import BVHTree
OUT=Path(__file__).resolve().parent
# Read-only helpers: no fitting loop is executed during acceptance checks.
helper=(OUT/'fit_navigation_volumes.py').read_text(encoding='utf8').split('records=[]')[0]
exec(compile(helper,'audit-helpers','exec'))
s=bpy.data.scenes['Miniwow_LockedVolumes'];source=bpy.data.scenes['Miniwow_ExactSource']
items=[];foundations=[]
for o in s.objects:
 if o.type!='MESH' or o.get('type')!='semantic volumetric reconstruction' or o.hide_render:continue
 verts=np.array([tuple(o.matrix_world@v.co) for v in o.data.vertices]);edgecounts={}
 for face in o.data.polygons:
  ids=list(face.vertices)
  for a,b in zip(ids,ids[1:]+ids[:1]):key=tuple(sorted((a,b)));edgecounts[key]=edgecounts.get(key,0)+1
 items.append({'node':o['sourceNodeId'],'name':o.name,'vertices':len(verts),'triangles':sum(len(f.vertices)-2 for f in o.data.polygons),'openEdges':sum(c==1 for c in edgecounts.values()),'originalSpriteTextureNodes':sum(n.type=='TEX_IMAGE' for m in o.data.materials if m and m.use_nodes for n in m.node_tree.nodes)})
 cat=o.get('originalImageCatalogId');groups=[]
 if cat in [1,161,190]:groups=[verts[:8]]
 if cat==199:groups=[verts[i*32:i*32+8] for i in range(4)]
 if cat==193:groups=[verts[:16],verts[16:32]]
 for i,g in enumerate(groups):
  lo=g.min(0);hi=g.max(0);xx=np.linspace(lo[0],hi[0],max(3,int((hi[0]-lo[0])/.1)+1));yy=np.linspace(lo[1],hi[1],max(3,int((hi[1]-lo[1])/.1)+1));pts=np.array([(x,y) for x in xx for y in yy])
  hits=int(in_navigation(pts).sum());foundations.append({'node':o['sourceNodeId'],'part':i,'samples':len(pts),'reachableTriangleHits':hits,'method':'0.1m grid across structural foundation/primary tent post AABB'})
ground=next(o for o in s.objects if o.type=='MESH' and o.name.startswith('ORIGINAL_TERRAIN_GEOMETRY_854'))
original=next(o for o in source.objects if o.type=='MESH' and o.get('sourceNodeId')=='854')
def bvh(o):return BVHTree.FromPolygons([o.matrix_world@v.co for v in o.data.vertices],[list(p.vertices) for p in o.data.polygons])
a=bvh(original);b=bvh(ground);terrain_errors=[];missing=[]
for i,t in enumerate(nt):
 p=t.mean(0);ray=Vector((p[0],p[1],50));direction=Vector((0,0,-1));ha=a.ray_cast(ray,direction)[0];hb=b.ray_cast(ray,direction)[0]
 if ha is not None and hb is not None:terrain_errors.append(abs(ha.z-hb.z))
 else:missing.append(i)
report=json.loads((OUT/'volumetric-constraints-report.json').read_text(encoding='utf8'))
report['finalMeshAudit']={'objects':items,'visibleSolidCount':len(items),'triangles':sum(i['triangles'] for i in items),'openEdges':sum(i['openEdges'] for i in items),'spriteImageNodesOnSolidProps':sum(i['originalSpriteTextureNodes'] for i in items)}
report['structuralFoundationAudit']=foundations
report['navigationTerrainAudit']={'testedReachableTriangleCenters':len(terrain_errors),'missingGroundRayHits':missing,'maxSourceGroundHeightError':max(terrain_errors,default=0),'noRebake':True}
(OUT/'volumetric-constraints-report.json').write_text(json.dumps(report,ensure_ascii=False,indent=2),encoding='utf8')
print('mesh', {k:v for k,v in report['finalMeshAudit'].items() if k!='objects'})
print('foundations',foundations)
print('terrain',report['navigationTerrainAudit'])
