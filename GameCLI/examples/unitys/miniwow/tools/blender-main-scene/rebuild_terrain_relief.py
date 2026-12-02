"""Give the painted foreground escarpment actual relief, preserving source-view projection.
Ridge trace is measured in the approved 1600x1400 reference image. Navigable terrain
and a safety margin around its original triangles remain at original source elevation.
"""
import bpy,bmesh,json
import numpy as np
from pathlib import Path
from mathutils import Vector
OUT=Path(__file__).resolve().parent
s=bpy.data.scenes['Miniwow_LockedVolumes'];source=bpy.data.scenes['Miniwow_ExactSource']
old=next(o for o in source.objects if o.type=='MESH' and o.get('sourceNodeId')=='854')
o=next(o for o in s.objects if o.type=='MESH' and o.name.startswith('ORIGINAL_TERRAIN_GEOMETRY_854'))
o.data=old.data.copy()
bm=bmesh.new();bm.from_mesh(o.data);bmesh.ops.remove_doubles(bm,verts=list(bm.verts),dist=.00001);bmesh.ops.subdivide_edges(bm,edges=list(bm.edges),cuts=18,use_grid_fill=True);bmesh.ops.remove_doubles(bm,verts=list(bm.verts),dist=.00001);bm.to_mesh(o.data);bm.free()
cam=source.camera;r=cam.matrix_world.to_quaternion()@Vector((1,0,0));u=cam.matrix_world.to_quaternion()@Vector((0,1,0));t=cam.matrix_world.to_quaternion()@Vector((0,0,1));c=cam.matrix_world.translation
ridge=np.array([(0,990),(150,1010),(250,1030),(350,1040),(450,1025),(540,1030),(590,1060),(640,1120),(710,1145),(800,1170),(910,1160),(1010,1130),(1080,1080),(1110,1000),(1135,900),(1190,820),(1260,700),(1410,600),(1600,570)],dtype=float)
nav=json.loads((OUT/'original-nav-triangulation.json').read_text(encoding='utf8'))
nv=np.array([[v['x'],v['z']] for v in nav['vertices']]);tri=nv[np.array(nav['indices']).reshape(-1,3)][np.array(nav['reachableFromOriginalSpawn'],dtype=bool)]
def protected(p):
 a=tri[:,0];b=tri[:,1];cc=tri[:,2];x=b-a;y=cc-a;d=np.array(p)-a;den=x[:,0]*y[:,1]-x[:,1]*y[:,0];valid=np.abs(den)>1e-7
 ss=np.zeros(len(den));tt=ss.copy();ss[valid]=(d[valid,0]*y[valid,1]-d[valid,1]*y[valid,0])/den[valid];tt[valid]=(x[valid,0]*d[valid,1]-x[valid,1]*d[valid,0])/den[valid]
 if ((ss>=0)&(tt>=0)&(ss+tt<=1)&valid).any():return True
 for aa,bb in [(a,b),(b,cc),(cc,a)]:
  e=bb-aa;f=np.clip(((np.array(p)-aa)*e).sum(1)/np.maximum((e*e).sum(1),1e-9),0,1)
  if np.min(np.linalg.norm(np.array(p)-aa-f[:,None]*e,axis=1))<2:return True
 return False
changed=0;inv=o.matrix_world.inverted()
# Protect entire faces, not only their corner vertices: large source triangles can
# cross a walkable region even when their corners lie outside that region.
original_world=np.array([tuple(o.matrix_world@v.co) for v in o.data.vertices]);protected_indices=set()
navlo=tri.min(1)-5;navhi=tri.max(1)+5
for face in o.data.polygons:
 facepoints=original_world[list(face.vertices),:2];lo=facepoints.min(0);hi=facepoints.max(0)
 if ((navhi>=lo).all(1)&(navlo<=hi).all(1)).any():protected_indices.update(face.vertices)
for v in o.data.vertices:
 p=o.matrix_world@v.co;px=(p-c).dot(r)/85*1600+800;py=700-(p-c).dot(u)/85*1600
 edge=np.interp(px,ridge[:,0],ridge[:,1]);drop=2.2*float(np.clip((py-edge)/24,0,1))
 if drop and v.index not in protected_indices:
  v.co=inv@(p-t*(drop/t.z));changed+=1
o.data.update();o['role']='Original terrain surface with inferred escarpment relief';o['reliefMaxDepth']=2.2;o['originalNavigationHeightsProtected']=True
print({'terrainVertices':len(o.data.vertices),'displacedVertices':changed,'viewProjectionUnchanged':True,'navProtectionMargin':2})
