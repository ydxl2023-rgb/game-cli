"""Blender 5.2. Build the bound roundwood source and its compact game mesh."""
import bpy, bmesh, math, json, sys, re
from math import sin,cos,pi,radians
from mathutils import Vector
from pathlib import Path
root=Path(__file__).resolve().parents[2]
out=root/'art/repaired-buildings/Roundwood'
out.mkdir(parents=True,exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
sc=bpy.context.scene
palette=(root/'client/Assets/Models/Miniwow/Repaired/RepairedPalette.asset').read_text()
colors=re.search(r'_typelessdata: (\w+)',palette)[1]
mats={}
for i,name in [(0,'Walnut'),(1,'Chestnut'),(2,'Honey'),(7,'Sapwood'),(8,'Crevice'),(10,'Amber'),(17,'Twine')]:
    mat=bpy.data.materials.new(name)
    c=[v/255 for v in bytes.fromhex(colors[i*8:i*8+6])]
    mat.diffuse_color=tuple(pow((x+.055)/1.055,2.4) for x in c)+(1,)
    mat.roughness=.87
    mat.use_nodes=True
    bsdf=mat.node_tree.nodes.get('Principled BSDF')
    bsdf.inputs['Base Color'].default_value=mat.diffuse_color
    bsdf.inputs['Roughness'].default_value=.87
    mats[i]=mat

def generate(lod,carry):
    verts,faces,ids=[],[],[]
    def put(points):
        start=len(verts)
        verts.extend(points)
        return list(range(start,len(verts)))
    def face(vi,k):
        faces.append(vi)
        ids.append(list(mats).index(k))
    def join(a,b,shade):
        for i in range(len(a)):
            j=(i+1)%len(a)
            face((a[i],a[j],b[j],b[i]),shade(i) if callable(shade) else shade)
    # Each trunk has a slightly different cross-section, colour and saw cut.
    xy=[(0,-1),(0,1)] if carry else [(-1,0),(1,0),(0,1.73)]
    for k,(y,z) in enumerate(xy):
        n=10 if lod else (18 if carry else 12)
        a=[(i+.5)*2*pi/n+.052*k for i in range(n)]
        sides=[.991+.025*sin(t*3+k*2)+.014*sin(t*5-k) for t in a]
        def ring(x,scale,core=0):
            return put([(x+(cos(t+.9*k)*.064+sin(t)*.04)*scale,
                y+cos(t)*s*scale+.07*core,
                z+sin(t)*s*scale-.09*core) for t,s in zip(a,sides)])
        lo,hi=[(-6.55,6.84),(-6.99,6.07),(-6.25,6.62)][k]
        mid=[((lo+hi)/2,1.005)] if lod else [(-4.66,.986),(-1.9,1.008),(1,.985),(4.46,.997)]
        # Seven source rings over the bark, two shallow bevels toward the ends.
        if not lod: mid.insert(2,(-.22,1.001))
        bark=[ring(x,r) for x,r in [(lo+.14,.984)]+mid+[(hi-.14,.993)]]
        for j,(l,r) in enumerate(zip(bark,bark[1:])):
            join(l,r,lambda i:[0,1,1,0,1,2,1,0,1,0,1,1][(i+4*k)%12])
        for side,x,row in [(-1,lo,bark[0]),(1,hi,bark[-1])]:
            cuts=[(.907,.02,0),(.80,0,1),(.52,.01,10),(.415,.028,2),(.2,.03,10),(.13,.038,2)]
            if lod: cuts=[(.83,0,0),(.51,.014,10),(.39,.031,2)]
            for radius,offset,col in cuts:
                nxt=ring(x-side*offset,radius,1-radius)
                join(row,nxt,col)
                row=nxt
            center=put([(x-side*.04,y+.07,z-.09)])[0]
            for i in range(n):
                face((row[i-1],row[i],center),7 if lod else 10)
    # Two pruned branch collars.
    collars=[(-1.38,0,1,135,-.3),(2.02,0,-1,215,.24)] if carry else [
        (-1.38,0,1.73,120,-.3),(2.02,-1,0,162,.24)]
    for x,y,z,theta,lean in collars:
        u=Vector((lean,cos(radians(theta)),sin(radians(theta)))).normalized()
        v=Vector((1,0,0)).cross(u).normalized()
        w=u.cross(v)
        start=Vector((x,y,z))
        count=6 if lod else 10
        loops=[]
        for h,r in ([(.79,.48),(1.31,.295),(1.36,.23)] if lod else [(.79,.49),(1.05,.37),(1.31,.295),(1.36,.23)]):
            loops.append(put([start+u*h+r*(v*cos(i*2*pi/count)+w*sin(i*2*pi/count)) for i in range(count)]))
        face(loops[0],0)
        for j,(a,b) in enumerate(zip(loops,loops[1:])):
            join(a,b,0 if j==0 else 1)
        face(loops[-1],10)
    # Two round lashings wrap the outline of the pile or the vertical carrying pair.
    count=4 if lod else 5
    arcs=[(1,-90,120,count),(2,30,120,count),(0,150,120,count)]
    if carry:
        arcs=[(0,-180,180,6 if lod else 7),(1,0,180,6 if lod else 8)]
    for sign in [-1,1]:
        loops=[]
        for k,ang,sweep,count in arcs:
            y,z=xy[k]
            for j in range(count):
                t=radians(ang+sweep*j/(count-1))
                section=[(-.24,-.065),(-.205,.086),(.205,.086),(.24,-.065)] if lod else [
                    (-.27,-.048),(-.26,.048),(-.19,.115),(-.035,.115),(.02,.067),(.07,.12),(.218,.10),(.265,-.054)]
                loops.append(put([(sign*4.11+dx+.062*sign*(y+cos(t)),y+(1+h)*cos(t),z+(1+h)*sin(t)) for dx,h in section]))
        for a,b in zip(loops,loops[1:]+loops[:1]):
            join(a,b,lambda i: ([2,17,2,0] if lod else [2,7,17,2,7,17,7,0])[i])
    name='RoundwoodCarry' if carry else 'Roundwood'
    mesh=bpy.data.meshes.new(name+'_Game' if lod else name)
    mesh.from_pydata(verts,[],faces)
    for m in mats.values(): mesh.materials.append(m)
    for f,idx in zip(mesh.polygons,ids): f.material_index=idx
    bm=bmesh.new()
    bm.from_mesh(mesh)
    bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
    assert all(e.is_manifold for e in bm.edges)
    bm.to_mesh(mesh)
    bm.free()
    mesh.update()
    bottom=min(v.co.z for v in mesh.vertices)
    dy=max(v.co.z for v in mesh.vertices)-bottom
    # Keep both pivots on the support plane. The worker uses the original pack scale.
    length=(1.82 if carry else 1.40641)*1.25
    width=max(v.co.x for v in mesh.vertices)-min(v.co.x for v in mesh.vertices)
    radius=(.159 if carry else .368/dy)*1.4
    for v in mesh.vertices:
        v.co=Vector((v.co.x*length/width,v.co.y*radius,(v.co.z-bottom)*radius))
    uv=mesh.uv_layers.new(name='RepairedPalette')
    for f in mesh.polygons:
        for i in f.loop_indices: uv.data[i].uv=((list(mats)[f.material_index]+.5)/32,.5)
    mesh.update()
    mesh.calc_loop_triangles()
    print(mesh.name,len(mesh.loop_triangles))
    assert not mesh.validate() and all(t.area>1e-9 for t in mesh.loop_triangles)
    assert lod or len(mesh.loop_triangles)==2000
    obj=bpy.data.objects.new(mesh.name,mesh)
    sc.collection.objects.link(obj)
    obj.select_set(True)
    bpy.context.view_layer.objects.active=obj
    data=dict(space='Blender Z-up, metres, origin on ground',positions=[list(v.co) for v in mesh.vertices],
        faces=[list(t.vertices) for t in mesh.loop_triangles],palette=[list(mats)[t.material_index] for t in mesh.loop_triangles],
        uv='u=(palette+0.5)/32, v=0.5',rgba32=colors,bones=[],weights=[],actions=[])
    (out/(obj.name+'.json')).write_text(json.dumps(data,separators=(',',':')))
    return obj
bpy.context.preferences.filepaths.save_version=0
for carry in (True,False):
    game=generate(True,carry)
    bpy.ops.export_scene.fbx(filepath=str(out/(game.name+'.fbx')),use_selection=True,axis_forward='-Z',
        axis_up='Y',bake_anim=False,apply_scale_options='FBX_SCALE_ALL',use_triangles=True)
    bpy.data.objects.remove(game,do_unlink=True)
    full=generate(False,carry)
    path=str(out/(full.name+'.blend'))
    bpy.ops.wm.save_as_mainfile(filepath=path)
    bpy.ops.export_scene.gltf(filepath=str(out/(full.name+'.glb')),export_format='GLB',use_selection=True,export_animations=False)
    if carry:
        bpy.data.objects.remove(full,do_unlink=True)
bpy.ops.wm.open_mainfile(filepath=str(out/'Roundwood.blend'))
sc=bpy.context.scene
mesh=bpy.data.objects['Roundwood'].data
mesh.calc_loop_triangles()
assert len(mesh.loop_triangles)==2000 and len(mesh.materials)==7 and all(math.isfinite(c) for v in mesh.vertices for c in v.co)
bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.002))
ground=bpy.context.object
floor=bpy.data.materials.new('Sage')
floor.diffuse_color=(.088,.149,.115,1)
floor.use_nodes=True
floor.node_tree.nodes.get('Principled BSDF').inputs['Base Color'].default_value=floor.diffuse_color
ground.data.materials.append(floor)
sc.world=bpy.data.worlds.new('Studio')
sc.world.color=(.46,.44,.51)
for i,p in enumerate([(-2,-4,5),(3,-1,2),(1,3,4)]):
    bpy.ops.object.light_add(type='AREA',location=p)
    light=bpy.context.object
    light.data.energy=[380,180,270][i]
    light.data.shape='DISK'
    light.data.size=3.1
    light.rotation_euler=(-light.location).to_track_quat('-Z','Y').to_euler()
bpy.ops.object.camera_add(location=(2.8,-3.6,2.5))
sc.camera=bpy.context.object
sc.camera.data.type='ORTHO'
sc.camera.data.ortho_scale=2.28
sc.camera.rotation_euler=(Vector((0,0,.24))-sc.camera.location).to_track_quat('-Z','Y').to_euler()
sc.render.engine='CYCLES'
sc.cycles.samples=8
sc.cycles.use_denoising=True
sc.render.resolution_x=920
sc.render.resolution_y=600
sc.render.resolution_percentage=100
sc.view_settings.view_transform='AgX'
sc.view_settings.look='AgX - Medium High Contrast'
sc.render.filepath=str(out/'Roundwood.png')
bpy.ops.render.render(write_still=True)

