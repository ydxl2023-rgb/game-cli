"""Exact source mesh/UV/TRS import + independently validated native navigation.
No procedural replacement buildings. Run in Blender after prepare_exact_source.py.
"""
import bpy,json,math,hashlib
from pathlib import Path
from mathutils import Matrix,Vector,Quaternion
OUT=Path(__file__).resolve().parent;ROOT=OUT.parents[1];P=ROOT/'tools/main-scene'
D=json.loads((P/'scene.json').read_text(encoding='utf8'));N={n['id']:n for n in D['nodes']}
V=json.loads((OUT/'exact-source-validation.json').read_text());assert V['exactTilePayloadAndHashes']
C=Matrix(((1,0,0,0),(0,0,1,0),(0,1,0,0),(0,0,0,1)))
scene=bpy.data.scenes.new('Miniwow_ExactSource');bpy.context.window.scene=scene
assets=bpy.data.collections.new('ORIGINAL_Meshes_and_Hierarchy');scene.collection.children.link(assets)
root=bpy.data.objects.new('Miniwow_ExactSource_ROOT',None);assets.objects.link(root);root.location=(0,0,-35)
root['coordinate_conversion']='Unity (x,y,z) -> Blender (x,z,y-35); unit scale 1'
root['policy']='Original geometry, UV, transforms and active states. No invented shapes or repaired-state substitutions.'
materials={};images={}
for t in D['textures']:
    im=bpy.data.images.load(str(P/t['file']),check_existing=True);im.pack();images[t['id']]=im
for src in D['materials']:
    m=bpy.data.materials.new('Original_'+src['name']+'_'+src['id'][:6]);m.use_nodes=True
    nt=m.node_tree;nt.nodes.clear();out=nt.nodes.new('ShaderNodeOutputMaterial');em=nt.nodes.new('ShaderNodeEmission');trans=nt.nodes.new('ShaderNodeBsdfTransparent');mix=nt.nodes.new('ShaderNodeMixShader')
    nt.links.new(trans.outputs[0],mix.inputs[1]);nt.links.new(em.outputs[0],mix.inputs[2]);nt.links.new(mix.outputs[0],out.inputs[0])
    color=src.get('colors',{}).get('_Color',dict(r=1,g=1,b=1,a=1));m.diffuse_color=tuple(color[k] for k in 'rgba')
    if src.get('texture') in images:
        uv=nt.nodes.new('ShaderNodeTexCoord');mapping=nt.nodes.new('ShaderNodeVectorMath');mapping.operation='MULTIPLY_ADD'
        scale=src.get('scale',{'x':1,'y':1});offset=src.get('offset',{'x':0,'y':0})
        mapping.inputs[1].default_value=(scale['x'],scale['y'],1);mapping.inputs[2].default_value=(offset['x'],offset['y'],0)
        nt.links.new(uv.outputs['UV'],mapping.inputs[0]);tex=nt.nodes.new('ShaderNodeTexImage');tex.image=images[src['texture']];nt.links.new(mapping.outputs[0],tex.inputs[0])
        multiply=nt.nodes.new('ShaderNodeMixRGB');multiply.blend_type='MULTIPLY';multiply.inputs[0].default_value=1;multiply.inputs[2].default_value=m.diffuse_color
        nt.links.new(tex.outputs['Color'],multiply.inputs[1]);nt.links.new(multiply.outputs[0],em.inputs['Color'])
        cutoff=nt.nodes.new('ShaderNodeMath');cutoff.operation='GREATER_THAN';cutoff.inputs[1].default_value=src.get('floats',{}).get('_Cutoff',.5)
        nt.links.new(tex.outputs['Alpha'],cutoff.inputs[0]);nt.links.new(cutoff.outputs[0],mix.inputs[0])
    else:em.inputs['Color'].default_value=m.diffuse_color;mix.inputs[0].default_value=color['a']
    m['sourceMaterialId']=src['id'];materials[src['id']]=m

meshdata={m['id']:json.loads((P/m['file']).read_text(encoding='utf8')) for m in D['meshes']}
meshcache={};objects={};worldcache={}
def trs(n):
    q=n['rotation'];return Matrix.LocRotScale(Vector(tuple(n['position'][k] for k in 'xyz')),Quaternion((q['w'],q['x'],q['y'],q['z'])),Vector(tuple(n['scale'][k] for k in 'xyz')))
def world(i):
    if i not in worldcache:
        n=N[i];worldcache[i]=world(n['parent'])@trs(n) if n.get('parent') in N else trs(n)
    return worldcache[i]
def active(i):
    n=N[i];return n['active'] and (active(n['parent']) if n.get('parent') in N else True)
for n in D['nodes']:
    me=None
    if n.get('mesh') in meshdata:
        key=(n['mesh'],tuple(n.get('materials',[])))
        if key not in meshcache:
            src=meshdata[n['mesh']];v=src['vertices'];verts=[(v[j],v[j+2],v[j+1]) for j in range(0,len(v),3)];faces=[];slots=[]
            for slot,indices in enumerate(src['submeshes']):
                faces.extend(tuple(reversed(indices[j:j+3])) for j in range(0,len(indices),3));slots.extend([slot]*(len(indices)//3))
            me=bpy.data.meshes.new('OriginalMesh_'+n['mesh']);me.from_pydata(verts,[],faces);me.update()
            for mid in n.get('materials',[]):
                if mid in materials:me.materials.append(materials[mid])
            for poly,slot in zip(me.polygons,slots):poly.material_index=min(slot,max(0,len(me.materials)-1))
            if src.get('uv'):
                layer=me.uv_layers.new(name='OriginalUV')
                for loop in me.loops:layer.data[loop.index].uv=src['uv'][loop.vertex_index*2:loop.vertex_index*2+2]
            me['sourceMeshId']=n['mesh'];meshcache[key]=me
        me=meshcache[key]
    o=bpy.data.objects.new(n['name']+'__'+n['id'],me);assets.objects.link(o);objects[n['id']]=o
    o['sourceNodeId']=n['id'];o['sourceGameObjectId']=n['sourceGameObjectId'];o['sourceActiveSelf']=n['active'];o['sourceMeshId']=n.get('mesh') or ''
for n in D['nodes']:
    o=objects[n['id']];o.parent=objects.get(n.get('parent'),root);o.matrix_basis=C@trs(n)@C
    visible=active(n['id']) and n.get('rendererEnabled',True);o.hide_render=not visible;o.hide_set(not visible)
bpy.context.view_layer.update()

# Exact source world-coordinate checks, before any presentation work.
max_error=0;checked=0
for n in D['nodes']:
    if n.get('mesh') not in meshdata:continue
    o=objects[n['id']];src=meshdata[n['mesh']]['vertices'];w=world(n['id'])
    for j,v in enumerate(o.data.vertices):
        p=w@Vector(src[j*3:j*3+3]);expected=Vector((p.x,p.z,p.y-35));max_error=max(max_error,(o.matrix_world@v.co-expected).length);checked+=1
assert max_error<.001, max_error

navdata=json.loads((OUT/'original-nav-triangulation.json').read_text(encoding='utf8'))
audit=bpy.data.scenes.new('Miniwow_NavigationAudit')
navcollection=bpy.data.collections.new('ORIGINAL_Navigation_1973_vertices_919_triangles');audit.collection.children.link(navcollection)
def flatmat(name,color):
    m=bpy.data.materials.new(name);m.diffuse_color=(*color,1);m.use_nodes=True;nt=m.node_tree;nt.nodes.clear();e=nt.nodes.new('ShaderNodeEmission');e.inputs[0].default_value=(*color,1);out=nt.nodes.new('ShaderNodeOutputMaterial');nt.links.new(e.outputs[0],out.inputs[0]);return m
navmat=flatmat('Original_Walkable',( .06,.56,.44));redmat=flatmat('Original_PhysicalCollider',(.95,.22,.16));orangemat=flatmat('Original_TriggerCollider',(.98,.63,.12));boundsmat=flatmat('Original_RenderBounds',(.25,.50,1))
nv=[(v['x'],v['z'],v['y']-35) for v in navdata['vertices']];ni=navdata['indices'];nf=[tuple(reversed(ni[j:j+3])) for j in range(0,len(ni),3)]
me=bpy.data.meshes.new('OriginalNavMesh_NativeTriangulation');me.from_pydata(nv,[],nf);me.update();me.materials.append(navmat)
me.materials.append(flatmat('Original_UnreachableFromSpawn',(.085,.105,.13)))
for face,reachable in zip(me.polygons,navdata.get('reachableFromOriginalSpawn',[True]*len(nf))):face.material_index=0 if reachable else 1
nav=bpy.data.objects.new('Original_Navigation_UNMODIFIED',me);navcollection.objects.link(nav);nav['nativeVertexCount']=len(nv);nav['nativeTriangleCount']=len(nf);nav['rebaked']=False
# Wire edges share the same source vertices; very small display offset is explicit.
wire=bpy.data.objects.new('Navigation_TriangleLines_DISPLAY_ONLY',me.copy());navcollection.objects.link(wire);wire.data.materials.clear();wire.data.materials.append(flatmat('NavEdges',(.035,.15,.15)));wire.location.z=.015
mod=wire.modifiers.new('DisplayWire','WIREFRAME');mod.thickness=.025;wire['displayOnlyOffsetZ']=.015

collcollection=bpy.data.collections.new('ORIGINAL_CollisionVolumes_optional');scene.collection.children.link(collcollection);collcollection.hide_render=True;collcollection.hide_viewport=True
auditboxes=bpy.data.collections.new('Original_Collider_XZ_Projections');audit.collection.children.link(auditboxes)
def line(name,points,material,collection,closed=True):
    data=bpy.data.curves.new(name,'CURVE');data.dimensions='3D';data.bevel_depth=.065;data.bevel_resolution=0
    sp=data.splines.new('POLY');sp.points.add(len(points)-1)
    for p,v in zip(sp.points,points):p.co=(*v,1)
    sp.use_cyclic_u=closed;o=bpy.data.objects.new(name,data);collection.objects.link(o);data.materials.append(material);return o
def hull(points):
    p=sorted(set((round(v[0],5),round(v[1],5)) for v in points))
    def cross(a,b,c):return (b[0]-a[0])*(c[1]-a[1])-(b[1]-a[1])*(c[0]-a[0])
    lo=[];hi=[]
    for v in p:
        while len(lo)>=2 and cross(lo[-2],lo[-1],v)<=0:lo.pop()
        lo.append(v)
    for v in reversed(p):
        while len(hi)>=2 and cross(hi[-2],hi[-1],v)<=0:hi.pop()
        hi.append(v)
    return lo[:-1]+hi[:-1]
colliders=json.loads((OUT/'original-colliders.json').read_text(encoding='utf8'));collider_rows=[]
for row in colliders:
    d=row['data'];node=row['nodeId']
    if row['type']!='BoxCollider' or not d.get('m_Enabled',True):continue
    center=Vector(tuple(d['m_Center'][k] for k in 'xyz'));size=Vector(tuple(d['m_Size'][k] for k in 'xyz'));w=world(node)
    vv=[]
    for x,y,z in [(-1,-1,-1),(1,-1,-1),(1,1,-1),(-1,1,-1),(-1,-1,1),(1,-1,1),(1,1,1),(-1,1,1)]:
        p=w@(center+Vector((x*size.x/2,y*size.y/2,z*size.z/2)));vv.append((p.x,p.z,p.y-35))
    data=bpy.data.meshes.new('SourceCollider_'+node);data.from_pydata(vv,[],[(0,1,2,3),(4,7,6,5),(0,4,5,1),(1,5,6,2),(2,6,7,3),(3,7,4,0)])
    o=bpy.data.objects.new('Collider_'+row['nodeName']+'__'+node,data);collcollection.objects.link(o);o.display_type='WIRE';o['isTrigger']=bool(d['m_IsTrigger']);o['source']=row['source']
    projected=hull(vv);enabled=active(node)
    record={'nodeId':node,'nodeName':row['nodeName'],'trigger':bool(d['m_IsTrigger']),'activeInSource':enabled,'localSize':list(size),'projectedHullXZ':projected,'source':row['source']};collider_rows.append(record)
    if enabled and projected and min(v[2] for v in vv)>-5 and max(v[2] for v in vv)<15:
        line(('TRIGGER_' if d['m_IsTrigger'] else 'NONTRIGGER_')+row['nodeName']+'_'+node,[(x,y,12) for x,y in projected],orangemat if d['m_IsTrigger'] else redmat,auditboxes)

# Bounds are evidence of the rendered shape, explicitly NOT an inferred physical wall.
buildingrows=[];renderbounds=bpy.data.collections.new('Original_Building_RenderBounds_NOT_WALLS');audit.collection.children.link(renderbounds)
def underneath(i,parent):
    while i in N:
        if i==parent:return True
        i=N[i].get('parent')
    return False
names={60002:'Forge',60003:'Accessories',60016:'Tailor',60017:'Inn',60018:'Hospital',60019:'Auction'}
for b in D['dynamicBuildings']:
    verts=[];ids=[]
    for n in D['nodes']:
        if n.get('mesh') in meshdata and underneath(n['id'],b['parent']) and active(n['id']) and n.get('rendererEnabled',True):
            o=objects[n['id']];verts.extend(o.matrix_world@v.co for v in o.data.vertices);ids.append(n['id'])
    if not verts:continue
    lo=[min(v[k] for v in verts) for k in range(3)];hi=[max(v[k] for v in verts) for k in range(3)];projected=hull(verts)
    line(names[b['buildingId']]+'_SOURCE_RENDER_HULL',[(x,y,13) for x,y in projected],boundsmat,renderbounds)
    buildingrows.append({'buildingId':b['buildingId'],'name':names[b['buildingId']],'sourcePrefab':b['sourcePrefab'],'state':b['state'],'renderMinBlender':lo,'renderMaxBlender':hi,'renderSize':[hi[k]-lo[k] for k in range(3)],'projectedRenderHull':projected,'sourceNodes':ids,'warning':'Projected render mesh, not a physical building footprint; source uses painted planes.'})

def camera(s,name,position,rotation,ortho=None):
    data=bpy.data.cameras.new(name);o=bpy.data.objects.new(name,data);s.collection.objects.link(o);o.location=position;o.rotation_euler=rotation
    if ortho:data.type='ORTHO';data.ortho_scale=ortho
    else:data.type='PERSP';data.lens_unit='FOV';data.angle=math.radians(25)
    data.clip_end=1000;s.camera=o;return o
w=world('668');r=C.to_3x3()@w.to_3x3();right=r@Vector((1,0,0));up=r@Vector((0,1,0));forward=r@Vector((0,0,1));rot=Matrix((right,up,-forward)).transposed().to_euler()
target=Vector((-18,16,1));cam=camera(scene,'Original_ViewDirection_Overview',target-forward*160,rot,85)
gameplay=camera(scene,'Original_GameplayCamera',Vector((-23.90721,14.11279,3.17353))-forward*145.9,rot)
scene.camera=cam;camera(audit,'Navigation_Top',(-20,15,150),(0,0,0),86)
for s in [scene,audit]:
    worlddata=bpy.data.worlds.new(s.name+'_World');s.world=worlddata;worlddata.use_nodes=True;bg=next(n for n in worlddata.node_tree.nodes if n.type=='BACKGROUND');bg.inputs[0].default_value=(.045,.06,.08,1)
    s.render.resolution_x=1600;s.render.resolution_y=1400;s.render.resolution_percentage=100;s.render.image_settings.file_format='PNG';s.view_settings.view_transform='Standard'
scene.render.filepath=str(OUT/'miniwow-exact-source-preview.png');audit.render.filepath=str(OUT/'miniwow-original-navigation-audit.png')
for screen in bpy.data.screens:
    for area in screen.areas:
        if area.type=='VIEW_3D':area.spaces.active.region_3d.view_perspective='CAMERA';area.spaces.active.shading.type='MATERIAL'
report={'sourceNodes':len(N),'meshInstances':sum(o.type=='MESH' for o in objects.values()),'meshVerticesChecked':checked,'maxWorldVertexError':max_error,'nativeNavVertices':len(nv),'nativeNavTriangles':len(nf),'all30TileBytesAndHashesExact':True,'buildingRenderBounds':buildingrows,'colliderProjections':collider_rows,'note':'Original 2.5D geometry preserved. No inferred backs, no repaired buildings. Audit blue=render hull, amber=trigger, red=physical collider, green=walkable.'}
(OUT/'exact-model-report.json').write_text(json.dumps(report,ensure_ascii=False,indent=2),encoding='utf8')
bpy.context.window.scene=scene
bpy.ops.wm.save_as_mainfile(filepath=str(OUT/'miniwow-exact-source-navigation.blend'))
print(json.dumps({k:v for k,v in report.items() if k not in ['buildingRenderBounds','colliderProjections']}))
