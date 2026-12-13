"""Create intact craft-shop variants without modifying ruined scene assets."""
import ast
import json
import math
from pathlib import Path
import bpy
import bmesh
import numpy as np
from mathutils import Vector

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / 'runs/20261211-forge-model'
OUT.mkdir(parents=True, exist_ok=True)
ART = ROOT / 'art/repaired-buildings'
ASSETS = ROOT / 'client/Assets/Models/Miniwow/Repaired'
code = (ROOT.parent / 'miniwow/tools/blender-main-scene/build_locked_volumes.py').read_text(encoding='utf8')
defs = [n for n in ast.parse(code).body if isinstance(n, (ast.ClassDef, ast.FunctionDef)) and n.name != 'material']
W,T,C,B,BL,S,SL,CAN,DARK,IRON,GOLD,PINE,LEAF,OCHRE,PURPLE,WATER,FIRE,FEATHER = range(18)
exec(compile(ast.Module(body=defs, type_ignores=[]), 'original-geometry-helpers', 'exec'))
audit = json.loads((ROOT / 'runs/20261210-repaired-buildings/source-audit.json').read_text())
layout = json.loads((ROOT / 'client/Assets/Models/Miniwow/scene-layout.json').read_text())['models']
bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
materials = []
for entry in audit[0]['materials']:
    m = bpy.data.materials.new(entry['name'].split('.')[0])
    m.diffuse_color = entry['color']
    m.use_nodes = True
    m.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = entry['color']
    m.node_tree.nodes['Principled BSDF'].inputs['Roughness'].default_value = .8
    materials.append(m)


def frustum(g,cx,cy,z,w,d,topw,topd,h,mat):
    vs=[(cx+x*ww/2,cy+y*dd/2,zz) for zz,ww,dd in [(z,w,d),(z+h,topw,topd)] for x,y in [(-1,-1),(1,-1),(1,1),(-1,1)]]
    g.add(vs,[(0,3,2,1),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],mat)

def forge():
    g=Geometry();cx=-.65;cy=-.43
    # Masonry foundation and recessed open firebox.
    g.box((cx,cy,.13),(1.5,1.28,.26),S)
    g.box((cx,cy-.52,.8),(1.36,.23,1.35),S)
    for side in [-1,1]:
        for row in range(5):
            g.box((cx+side*.56,cy,.36+row*.255),(.3,1.05,.24),SL if row%2 else S)
    g.box((cx,cy-.12,.68),(.85,.12,1.05),DARK)
    g.box((cx,cy+.32,.25),(.91,.7,.13),DARK)
    # True arch opening: individually modeled wedge stones.
    for i in range(9):
        a=i*math.pi/9+.012;b=(i+1)*math.pi/9-.012
        vs=[(cx+rad*math.cos(t),y,.9+rad*math.sin(t)) for y in [cy+.43,cy+.67] for rad,t in [(.43,a),(.43,b),(.66,b),(.66,a)]]
        g.add(vs,[(0,3,2,1),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],SL if i%3 else S)
    for side in [-1,1]:
        for row in range(3):g.box((cx+side*.55,cy+.55,.38+row*.2),(.24,.26,.18),SL)
    frustum(g,cx,cy,1.44,1.39,1.18,.81,.73,.75,S)
    # Large, restrained masonry seams across chimney hood.
    g.box((cx,cy+.46,1.64),(1.12,.025,.025),W)
    g.box((cx-.26,cy+.44,1.77),(.025,.025,.23),W)
    g.box((cx,cy+.31,2.03),(.9,.025,.025),W)
    for row in range(4):
        z=2.29+row*.235
        for side in [-1,1]:
            g.box((cx+side*.34,cy,z),(.18,.77,.22),S if row%2 else SL)
            g.box((cx,cy+side*.3,z),(.51,.17,.22),SL if row%2 else S)
    # Open square chimney rim, dark interior and distant embers.
    for side in [-1,1]:
        g.box((cx+side*.44,cy,3.22),(.24,1.0,.2),S)
        g.box((cx,cy+side*.39,3.22),(.67,.22,.2),S)
    g.box((cx,cy,3.08),(.48,.43,.025),DARK)
    g.ball((cx,cy,3.12),(.2,.18,.045),FIRE,4,8)
    for x in [-.28,-.08,.13,.29]:
        g.ball((cx+x,cy+.33,.34),(.14,.13,.07),IRON,4,7)
        g.ball((cx+x,cy+.32,.4),(.09,.08,.06),FIRE,4,7)
    # Solid stylized flames, readable without a particle system.
    for i,(x,h) in enumerate([(-.24,.37),(-.05,.62),(.17,.45)]):
        vs=[(cx+x-.12,cy+.35,.4),(cx+x+.13,cy+.35,.4),(cx+x+.11,cy+.35,.62),
            (cx+x+.02,cy+.35,.4+h),(cx+x-.07,cy+.35,.63)]
        g.skin(vs,[(0,1,2,3,4)],FIRE,.09)
        g.skin([(cx+x-.065,cy+.39,.41),(cx+x+.065,cy+.39,.41),(cx+x,cy+.39,.4+h*.7)],[(0,1,2)],GOLD,.025)
    for i in range(3):g.beam((cx-.36+i*.34,cy+.56,.29),(cx-.36+i*.34,cy+.56,.6),.025,IRON,6)
    # Low timber workshop fence at the left, poles and tools.
    for y in [-.98,-.63,-.28,.07,.42,.77]:
        g.box((-1.56,y,.52),(.11,.29,.89),W)
    for z in [.27,.8]:g.box((-1.5,-.1,z),(.11,2.0,.1),T)
    for x in [-1.56,-1.2,-.84]:g.box((x,-1.12,.51),(.29,.11,.85),T)
    for x in [-1.52,-.83]:g.box((x,-1.12,.62),(.13,.14,1.2),W)
    # Ladder leans beside the forge, all rungs are solid.
    for y in [-.05,.39]:g.beam((-1.29,y,.18),(-1.11,y,1.73),.035,T,6)
    for j in range(6):
        z=.32+j*.24;x=-1.29+(z-.18)/1.55*.18
        g.beam((x,-.05,z),(x,.39,z),.028,T,6)
    # Anvil: foot, narrowing waist, broad face and tapered horn.
    ax=.72;ay=-.48
    g.box((ax,ay,.22),(.68,.59,.26),W)
    g.box((ax,ay,.41),(.58,.48,.13),IRON)
    frustum(g,ax,ay,.47,.46,.36,.25,.28,.27,IRON)
    g.box((ax,ay,.81),(.65,.4,.17),IRON)
    g.box((ax,ay,.91),(.68,.42,.045),SL)
    g.beam((ax+.32,ay,.83),(ax+.69,ay,.84),.14,IRON,6,.015)
    # Heavy workbench with modeled tools, forged blade and helmet.
    for x in [.25,1.35]:
        for y in [.64,1.25]:g.box((x,y,.4),(.13,.13,.65),W)
    for i in range(5):g.box((.8,.6+i*.16,.77),(1.38,.145,.13),T if i%2 else W)
    for x in [.24,1.36]:g.box((x,.92,.63),(.12,.93,.13),W)
    g.box((.8,.92,.24),(1.2,.64,.08),W)
    g.ball((.41,.88,.99),(.21,.19,.2),IRON,6,10)
    for i in [-1,0,1]:g.box((.41+i*.08,1.05,.95),(.025,.035,.13),SL)
    g.beam((.93,.72,.87),(1.11,1.21,.87),.035,T,6)
    g.box((.94,.73,.89),(.28,.14,.16),IRON,.2)
    g.skin([(.78,.78,.86),(.85,.82,.86),(1.25,1.16,.86),(1.31,1.24,.86),(1.19,1.22,.86),(.79,.87,.86)],[(0,1,2,3,4,5)],SL,.035)
    # Quench barrel and weapons rack echo the original reference.
    barrel(g,(-.89,.98,.04),.48)
    g.box((-1.3,1.31,.18),(.42,.45,.22),W)
    for j in range(3):
        x=-1.43+j*.13
        g.beam((x,1.3,.23),(x+.13,1.27,.95+j*.12),.025,SL,5)
        g.box((x+.1,1.29,.73+j*.12),(.2,.05,.045),GOLD)
    g.beam((-1.51,.38,.18),(-1.51,.38,1.69),.045,T,6)
    g.skin([(-1.48,.39,1.62),(-1.06,.39,1.62),(-1.06,.39,1.19),(-1.28,.39,1.07),(-1.48,.39,1.19)],[(0,1,2,3,4)],B,.04)
    g.box((-1.27,.43,1.4),(.24,.045,.1),GOLD)
    g.box((-1.27,.43,1.27),(.06,.045,.19),GOLD)
    g.v=[(-x,y,z) for x,y,z in g.v]
    return g

records=[];objects=[]
for index,(kind,node) in enumerate([('forge','building-60002-39e3cc643c9f9b0e5f63')]):
    record=next(r for r in layout if r['sourceNode']==node)
    g=forge()
    raw=np.array(g.v);lo=raw.min(0);hi=raw.max(0)
    # Match horizontal approved envelope exactly; restore height independently of the collapsed debris.
    minimum=np.array(record['min'])[[0,2,1]];maximum=np.array(record['max'])[[0,2,1]]
    pivot=np.array(record['position'])[[0,2,1]]
    scale=(maximum[:2]-minimum[:2])/(hi[:2]-lo[:2])
    world=raw.copy();world[:,:2]=(raw[:,:2]-lo[:2])*scale+minimum[:2]
    world[:,2]=(raw[:,2]-lo[2])*min(scale)+minimum[2]
    local=world-pivot
    name=kind+'_'+node+'_repaired'
    mesh=bpy.data.meshes.new(name);mesh.from_pydata(local.tolist(),[],g.f);mesh.update()
    used=sorted(set(g.m))
    for i in used:mesh.materials.append(materials[i])
    for f,m in zip(mesh.polygons,g.m):f.material_index=used.index(m)
    bm=bmesh.new();bm.from_mesh(mesh);bmesh.ops.recalc_face_normals(bm,faces=bm.faces);bm.to_mesh(mesh);bm.free()
    obj=bpy.data.objects.new('Ranch_'+kind.title()+'_Building',mesh);scene.collection.objects.link(obj)
    obj['sourceNodeId']=node
    bpy.ops.object.select_all(action='DESELECT');obj.select_set(True);bpy.context.view_layer.objects.active=obj
    bpy.ops.export_scene.fbx(filepath=str(ASSETS/(name+'.fbx')),use_selection=True,object_types={'MESH'},
        axis_forward='-Z',axis_up='Y',global_scale=1,apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',
        bake_space_transform=True,use_mesh_modifiers=True,mesh_smooth_type='FACE',add_leaf_bones=False,bake_anim=False,path_mode='STRIP')
    root=bpy.data.objects.new('Ranch_'+kind.title()+'_ROOT',None);scene.collection.objects.link(root);obj.parent=root
    root.location=Vector((-float((local[:,0].min()+local[:,0].max())/2)+0,
                          -float((local[:,1].min()+local[:,1].max())/2),-float(local[:,2].min())))
    objects.append(obj)
    records.append(dict(name=name,sourceNode=node,triangles=sum(len(f)-2 for f in g.f),
        originalPosition=record['position'],originalMin=record['min'],originalMax=record['max'],
        localMin=local.min(0).tolist(),localMax=local.max(0).tolist(),horizontalBoundsError=float(max(np.max(np.abs(world.min(0)[:2]-minimum[:2])),np.max(np.abs(world.max(0)[:2]-maximum[:2]))))))
(OUT/'models.json').write_text(json.dumps(records,indent=2),encoding='utf8')
bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.05))
ground=bpy.context.object;ground.name='REVIEW_ONLY_Ground'
m=bpy.data.materials.new('Review_Ground');m.diffuse_color=(.11,.14,.12,1);ground.data.materials.append(m)
for name,pos,power in [('Key',(1,8,16),2400),('Fill',(-10,4,10),1600),('Rim',(5,-9,12),2200)]:
    d=bpy.data.lights.new(name,'AREA');d.energy=power;d.shape='DISK';d.size=8
    ob=bpy.data.objects.new(name,d);scene.collection.objects.link(ob);ob.location=pos
    ob.rotation_euler=(Vector((0,0,2))-ob.location).to_track_quat('-Z','Y').to_euler()
d=bpy.data.cameras.new('Review_Camera');camera=bpy.data.objects.new('Review_Camera',d);scene.collection.objects.link(camera);scene.camera=camera
d.type='ORTHO';d.ortho_scale=9
scene.world=bpy.data.worlds.new('Studio');scene.world.use_nodes=True
scene.world.node_tree.nodes['Background'].inputs[0].default_value=(.35,.4,.45,1)
scene.world.node_tree.nodes['Background'].inputs[1].default_value=.5
scene.render.engine='CYCLES';scene.cycles.samples=24;scene.cycles.use_denoising=True
scene.render.resolution_x=1100;scene.render.resolution_y=1100;scene.render.resolution_percentage=100
scene.view_settings.view_transform='AgX'
camera.location=(10,18,13);camera.rotation_euler=(Vector((0,0,2.4))-camera.location).to_track_quat('-Z','Y').to_euler()
bpy.ops.wm.save_as_mainfile(filepath=str(ART/'Forge-Repaired.blend'))
for label,pos in [('front',(10,18,13)),('back',(-10,-18,13))]:
    camera.location=pos;camera.rotation_euler=(Vector((0,0,2.4))-camera.location).to_track_quat('-Z','Y').to_euler()
    scene.render.filepath=str(OUT/(label+'.png'));bpy.ops.render.render(write_still=True)
print('Forge complete')
