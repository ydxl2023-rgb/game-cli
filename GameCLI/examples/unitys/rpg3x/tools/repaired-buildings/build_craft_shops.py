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
OUT = ROOT / 'runs/20261211-craft-shops'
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

def gem(g,p,r,mat=BL):
    x,y,z=p
    vs=[(x,y,z-r*.9)]
    vs += [(x+r*math.cos(i*math.tau/6),y+r*math.sin(i*math.tau/6),z) for i in range(6)]
    vs += [(x+r*.52*math.cos(i*math.tau/6),y+r*.52*math.sin(i*math.tau/6),z+r*.5) for i in range(6)]
    fs=[(0,1+(i+1)%6,1+i) for i in range(6)]
    fs += [(1+i,1+(i+1)%6,7+(i+1)%6,7+i) for i in range(6)]
    fs += [tuple(range(7,13))]
    g.add(vs,fs,mat)

def scissors(g,x,y,z):
    # Round handles lie in the vertical sign plane; two modeled crossing blades.
    for sign in [-1,1]:
        for j in range(12):
            a=j*math.tau/12;b=(j+1)*math.tau/12
            g.beam((x+sign*.17+.12*math.cos(a),y,z-.24+.12*math.sin(a)),
                   (x+sign*.17+.12*math.cos(b),y,z-.24+.12*math.sin(b)),.025,GOLD,5)
        g.beam((x+sign*.13,y,z-.15),(x-sign*.22,y,z+.32),.035,FEATHER,5,.012)
    g.ball((x,y+.015,z+.02),(.055,.035,.055),GOLD,4,8)

def shop(kind):
    g=Geometry()
    # Closed building, dressed stone plinth, strong timber uprights.
    g.box((0,0,.12),(2.9,2.45,.24),S)
    g.box((0,-.12,1.02),(2.5,1.95,1.72),CAN)
    for x in [-1.23,0,1.23]:
        for y in [-1.08,.84]: g.box((x,y,1.05),(.14,.14,1.85),W)
    for z in [.28,1.82]:
        for y in [-1.1,.87]: g.box((0,y,z),(2.62,.13,.13),T)
        for x in [-1.26,1.26]: g.box((x,-.12,z),(.13,2.08,.13),T)
    for x in [-1.27,1.27]:
        g.beam((x,-1.02,.35),(x,.78,1.72),.055,T,4)
        g.box((x*1.015,-.25,1.15),(.055,.7,.68),DARK)
        g.box((x*1.04,-.25,1.15),(.065,.58,.54),GOLD)
        for z in [.88,1.15,1.42]: g.box((x*1.07,-.25,z),(.07,.65,.045),T)
        g.box((x*1.07,-.25,1.15),(.07,.05,.57),T)
    # Front door and shop display beneath striped awning.
    g.box((-.76,.887,.91),(.6,.07,1.3),DARK)
    for i in range(5):g.box((-.99+i*.115,.94,.89),(.104,.045,1.21),T)
    for x in [-1.1,-.42]:g.box((x,.97,.96),(.075,.1,1.48),W)
    g.box((-.76,.97,1.68),(.76,.1,.09),W)
    g.ball((-.53,.99,.89),(.045,.04,.045),GOLD,4,8)
    g.box((-.76,1.14,.19),(.9,.45,.16),SL)
    g.box((.48,.91,1.12),(1.08,.06,.92),DARK)
    g.box((.48,.97,1.1),(.96,.06,.79),PURPLE if kind=='jeweler' else CAN)
    for x in [-.06,1.02]:g.box((x,1,1.13),(.065,.11,1.02),T)
    g.box((.48,1.04,.68),(1.22,.4,.12),T)
    g.box((.48,1.11,.5),(1.12,.12,.26),W)
    for i in range(7):
        x=-.15+i*.18
        g.skin([(x,.92,1.8),(x+.18,.92,1.8),(x+.18,1.38,1.55),(x,1.38,1.55)],[(0,1,2,3)],
               CAN if i%2 else (GOLD if kind=='jeweler' else PURPLE),.035)
        g.box((x+.09,1.38,1.51),(.18,.045,.13),CAN if i%2 else (GOLD if kind=='jeweler' else PURPLE))
    for x in [-.18,1.15]:g.beam((x,.93,1.28),(x,1.37,1.54),.025,IRON,6)
    # Complete segmented curved gable roof and filled gable ends.
    for y in [-1.12,.92]:
        g.skin([(-1.27,y,1.84),(1.27,y,1.84),(0,y,2.7)],[(0,1,2)],CAN,.06)
        g.beam((-1.26,y,1.86),(0,y,2.68),.055,T,4)
        g.beam((0,y,2.68),(1.26,y,1.86),.055,T,4)
    roof(g,0,-.12,1.85,2.92,2.55,.91)
    g.box((0,-.12,2.81),(.16,2.7,.1),BL)
    # Projecting shop sign, identifiable at game-camera distance.
    g.box((.76,1.46,2.13),(.75,.12,.52),W)
    for z in [1.85,2.4]:g.box((.76,1.5,z),(.84,.09,.055),GOLD if kind=='jeweler' else T)
    if kind=='jeweler':
        k=len(g.v)
        gem(g,(.76,1.57,2.12),.22,BL)
        for j in range(k,len(g.v)):
            x,y,z=g.v[j];g.v[j]=(x,1.57+(z-2.12),2.12-(y-1.57))
        for i in range(3):
            g.box((.12+i*.34,1.15,.79),(.24,.2,.1),GOLD)
            gem(g,(.12+i*.34,1.15,.95),.11,[BL,GOLD,PURPLE][i])
        g.box((1.03,-.63,2.25),(.29,.34,.8),S)
        g.box((1.03,-.63,2.7),(.39,.44,.14),SL)
    else:
        scissors(g,.76,1.57,2.12)
        for i,col in enumerate([PURPLE,CAN,BL]):
            g.beam((.16+i*.32,1.12,.8),(.16+i*.32,1.12,1.25),.12,col,10)
            g.beam((.16+i*.32,1.12,1.25),(.16+i*.32,1.12,1.3),.045,T,8)
        # Dress form beside entrance, within existing footprint.
        g.beam((-1.18,1.12,.23),(-1.18,1.12,.98),.025,IRON,8)
        g.box((-1.18,1.12,.27),(.35,.3,.06),T)
        g.ball((-1.18,1.12,1.04),(.16,.12,.27),CAN,5,8)
        g.beam((-1.18,1.12,1.23),(-1.18,1.12,1.38),.055,T,8)
    return g

records=[]
objects=[]
for index,(kind,node) in enumerate([
    ('jeweler','building-60016-6034b8473a1e7dfc69d3'),
    ('tailor','building-60003-83a4ac9a4dcd4df8bae3')]):
    record=next(r for r in layout if r['sourceNode']==node)
    g=shop(kind)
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
    root.location=Vector((-float((local[:,0].min()+local[:,0].max())/2)+(index-.5)*8,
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
d.type='ORTHO';d.ortho_scale=19
scene.world=bpy.data.worlds.new('Studio');scene.world.use_nodes=True
scene.world.node_tree.nodes['Background'].inputs[0].default_value=(.35,.4,.45,1)
scene.world.node_tree.nodes['Background'].inputs[1].default_value=.5
scene.render.engine='CYCLES';scene.cycles.samples=24;scene.cycles.use_denoising=True
scene.render.resolution_x=1500;scene.render.resolution_y=1000;scene.render.resolution_percentage=100
scene.view_settings.view_transform='AgX'
camera.location=(10,18,13);camera.rotation_euler=(Vector((0,0,2.4))-camera.location).to_track_quat('-Z','Y').to_euler()
bpy.ops.wm.save_as_mainfile(filepath=str(ART/'Jeweler-Tailor-Repaired.blend'))
for label,pos in [('front',(10,18,13)),('back',(-10,-18,13))]:
    camera.location=pos;camera.rotation_euler=(Vector((0,0,2.4))-camera.location).to_track_quat('-Z','Y').to_euler()
    scene.render.filepath=str(OUT/(label+'.png'));bpy.ops.render.render(write_still=True)
print('Craft shops complete')
