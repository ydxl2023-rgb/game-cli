"""Run after build_original_style.py: correct gables, add source ground paint and render."""
import bpy,math,json
import numpy as np
from pathlib import Path
from mathutils import Vector,Matrix,Quaternion
from mathutils.geometry import tessellate_polygon
OUT=Path(__file__).resolve().parent
s=bpy.context.scene;prefix='Miniwow_OriginalStyle'

# Close the gables along the curved roof profile, avoiding wall/roof intersections.
for name,x,y,w,d,h in [('Inn_60017',-20.1,-3.6,5.2,4,4.2),('Tailor_60016',-10,30.7,4.1,3.7,3.1),('Alchemy_60003',-3.8,36,4,3.5,3.2),('Forge_60002',-.7,26.8,4.6,4,3.1)]:
    h=h*1.15+(.8 if 'Inn' in name else 0)
    o=next(o for o in s.objects if o.name==prefix+'_'+name+'_Gable');mats=list(o.data.materials)
    points=[(x-w/2,y-d/2,h+.35),(x+w/2,y-d/2,h+.35)]
    for i in range(13):
        xx=w/2-i*w/12;t=abs(xx)/((w+1.25)/2)
        points.append((x+xx,y-d/2,h+.4+2.6*(1-t)**1.6+.18*t**5))
    me=bpy.data.meshes.new(name+'_CurvedGable');me.from_pydata(points,[],[tuple(range(len(points)))]);me.update();o.data=me
    for m in mats:me.materials.append(m)
for o in s.objects:
    if 'Forest_Canopy' in o.name:
        for f in o.data.polygons:f.use_smooth=True
    if 'RockEscarpment' in o.name:
        for mod in list(o.modifiers):
            if mod.name.startswith('WeatheredEdges'):o.modifiers.remove(mod)
        m=o.modifiers.new('WeatheredEdges','BEVEL');m.width=.22;m.segments=2

# Preserve original hand-painted ground and its world-coordinate UV transform.
P=OUT.parent/'main-scene';d=json.loads((P/'scene.json').read_text(encoding='utf8'));nodes={n['id']:n for n in d['nodes']}
def world(i):
    n=nodes[i];q=n['rotation'];m=Matrix.LocRotScale(Vector(tuple(n['position'][k] for k in 'xyz')),Quaternion((q['w'],q['x'],q['y'],q['z'])),Vector(tuple(n['scale'][k] for k in 'xyz')))
    return world(n['parent'])@m if n['parent'] in nodes else m
n=nodes['854'];source=next(m for m in d['meshes'] if m['id']==n['mesh']);meshdata=json.loads((P/source['file']).read_text());v=meshdata['vertices'];wm=world('854')
points=[wm@Vector(v[i:i+3]) for i in range(0,len(v),3)]
A=np.array([[v.x,v.z,1] for v in points]);uv=np.array(meshdata['uv']).reshape(-1,2);coeff=np.linalg.lstsq(A,uv,rcond=None)[0];err=float(np.max(np.abs(A@coeff-uv)))
source_mat=next(m for m in d['materials'] if m['id']==n['materials'][0]);tex=next(t for t in d['textures'] if t['id']==source_mat['texture'])
m=bpy.data.materials.new('Miniwow_SourcePaintedGround');m.use_nodes=True;nt=m.node_tree;bs=next(n for n in nt.nodes if n.type=='BSDF_PRINCIPLED')
geo=nt.nodes.new('ShaderNodeNewGeometry');sep=nt.nodes.new('ShaderNodeSeparateXYZ');nt.links.new(geo.outputs['Position'],sep.inputs[0]);combine=nt.nodes.new('ShaderNodeCombineXYZ')
for col in range(2):
    mx=nt.nodes.new('ShaderNodeMath');mx.operation='MULTIPLY_ADD';mx.inputs[1].default_value=float(coeff[0,col]);mx.inputs[2].default_value=float(coeff[2,col]);nt.links.new(sep.outputs['X'],mx.inputs[0])
    my=nt.nodes.new('ShaderNodeMath');my.operation='MULTIPLY_ADD';my.inputs[1].default_value=float(coeff[1,col]);nt.links.new(sep.outputs['Y'],my.inputs[0]);nt.links.new(mx.outputs[0],my.inputs[2]);nt.links.new(my.outputs[0],combine.inputs[col])
im=nt.nodes.new('ShaderNodeTexImage');im.image=bpy.data.images.load(str(P/tex['file']),check_existing=True);im.image.pack();nt.links.new(combine.outputs[0],im.inputs['Vector']);nt.links.new(im.outputs['Color'],bs.inputs['Base Color']);bs.inputs['Roughness'].default_value=.95
ground=bpy.data.objects[prefix+'_VillageTerrain'];ground.data.materials[0]=m
# Use original per-triangle UVs (the atlas is not one global affine mapping).
# Clip source triangles to the display island, interpolating UVs at every cut.
outline=[(-60,-10),(-49,-17),(-28,-17),(-8,-14),(9,-6),(13,16),(10,39),(0,48),(-24,50),(-43,44),(-50,26),(-48,11),(-60,10)]
outline_vectors=[Vector((x,y,0)) for x,y in outline]
island_tris=tessellate_polygon([outline_vectors])
island_tris=[tuple(outline_vectors[v] if isinstance(v,int) else v for v in t) for t in island_tris]
indices=meshdata['submeshes'][0];outv=[];outuv=[];faces=[]
def clip(poly,a,b):
    result=[]
    def dist(p):return (b.x-a.x)*(p[1]-a.y)-(b.y-a.y)*(p[0]-a.x)
    for p,q in zip(poly,poly[1:]+poly[:1]):
        dp=dist(p);dq=dist(q)
        if dp>=-1e-7:result.append(p)
        if (dp<0)!=(dq<0):
            t=dp/(dp-dq);result.append(tuple(p[k]+t*(q[k]-p[k]) for k in range(4)))
    return result
for j in range(0,len(indices),3):
    ix=indices[j:j+3];poly=[(points[k].x,points[k].z,float(uv[k,0]),float(uv[k,1])) for k in ix]
    for tri in island_tris:
        a,b,c=tri
        if (b.x-a.x)*(c.y-a.y)-(b.y-a.y)*(c.x-a.x)<0:tri=(a,c,b)
        clipped=poly
        for a,b in zip(tri,tri[1:]+tri[:1]):
            if not clipped:break
            clipped=clip(clipped,a,b)
        if len(clipped)>=3:
            start=len(outv);outv.extend((p[0],p[1],.018) for p in clipped);outuv.extend((p[2],p[3]) for p in clipped)
            faces.extend((start,start+k,start+k+1) for k in range(1,len(clipped)-1))
me=bpy.data.meshes.new('SourceGround_Clipped');me.from_pydata(outv,[],faces);me.update();layer=me.uv_layers.new(name='SourceUV')
for loop in me.loops:layer.data[loop.index].uv=outuv[loop.vertex_index]
o=bpy.data.objects.new(prefix+'_SourcePaintedGround',me);bpy.data.collections[prefix+'_Terrain'].objects.link(o);o.parent=bpy.data.objects[prefix+'_ROOT'];me.materials.append(m)
for link in list(nt.links):
    if link.to_node==im and link.to_socket==im.inputs['Vector']:nt.links.remove(link)
uvnode=nt.nodes.new('ShaderNodeUVMap');uvnode.uv_map='SourceUV';nt.links.new(uvnode.outputs['UV'],im.inputs['Vector'])
under=bpy.data.materials.new('Miniwow_GroundUnderlay');under.diffuse_color=(.20,.18,.085,1);under.use_nodes=True
next(n for n in under.node_tree.nodes if n.type=='BSDF_PRINCIPLED').inputs['Base Color'].default_value=under.diffuse_color;ground.data.materials[0]=under
nt.links.new(im.outputs['Alpha'],bs.inputs['Alpha'])
# Source paint already contains the path network; hide design-only strips, keep stones.
for o in bpy.data.collections[prefix+'_Roads'].objects:
    if 'Plaza_Paving' not in o.name:o.hide_render=True;o.hide_set(True)
s['ground_source']=tex['file'];s['ground_mapping']='Clipped source triangles with interpolated original UVs'
print('Source ground triangles',len(faces))
bpy.ops.wm.save_as_mainfile(filepath=str(OUT/'miniwow-original-style.blend'))
