"""Build intact geometry variants using measured existing-model transforms.

Read-only source: approved Miniwow solid meshes and original intact artwork.
No sprite cards, source writes, or changes to the playable Home scene.
"""
import ast
import json
import math
import random
from pathlib import Path

import bpy
import bmesh
import numpy as np
from mathutils import Vector, Matrix

ROOT = Path(__file__).resolve().parents[2]
SOURCE = ROOT.parent / 'miniwow/tools/blender-main-scene'
ART = ROOT / 'art/repaired-buildings'
OUT = ROOT / 'runs/20261210-repaired-buildings'
ASSETS = ROOT / 'client/Assets/Models/Miniwow/Repaired'
for folder in [ART, OUT, ASSETS]:
    folder.mkdir(parents=True, exist_ok=True)

source_code = (SOURCE / 'build_locked_volumes.py').read_text(encoding='utf8')
definitions = [n for n in ast.parse(source_code).body
               if isinstance(n, (ast.ClassDef, ast.FunctionDef)) and n.name != 'material']
W,T,C,B,BL,S,SL,CAN,DARK,IRON,GOLD,PINE,LEAF,OCHRE,PURPLE,WATER,FIRE,FEATHER = range(18)
exec(compile(ast.Module(body=definitions, type_ignores=[]), 'approved-geometry', 'exec'))
original_inn = inn
inn_node = next(n for n in definitions if getattr(n, 'name', '') == 'inn')
intact_inn = ast.get_source_segment(source_code, inn_node)
intact_inn = intact_inn.replace('1.3,True)', '1.3,False)')
intact_inn = intact_inn.replace(' for i in range(5):g.box((-1.4+i*.15,-.4,.2+i*.1),(.22,1.4,.1),T,.25+i*.17)', '')
intact_inn = intact_inn.replace(
    '  g.skin([(-1.2,yy,2.35),(1.2,yy,2.35),(0,yy,3.6)],[(0,1,2)],C,.1)',
    '  points=[(-1.2,yy,2.35)]+[(x,yy,2.35+1.3*(1-abs(x)/1.425)**1.45-.08) for x in [-1.2,-.96,-.72,-.48,-.24,0,.24,.48,.72,.96,1.2]]+[(1.2,yy,2.35)]\n  g.skin(points,[tuple(range(len(points)))],C,.1)')
intact_inn = intact_inn.replace('  g.beam((-1.2,yy,2.35),(0,yy,3.6),.12,C,4);g.beam((0,yy,3.6),(1.2,yy,2.35),.12,C,4)', '')
intact_inn = intact_inn.replace(' for yy in [-1,-.5,0,.5,1]:\n  g.beam((-1.2,yy,2.35),(0,yy,3.6),.08,W,4);g.beam((0,yy,3.6),(1.2,yy,2.35),.08,W,4)', '')
exec(intact_inn)
base_intact_inn = inn


def repaired_inn(g):
    base_intact_inn(g)
    # Timber door with a small lit window, hinged planks and iron handle.
    for i in range(5):
        g.box((.0+i*.145,1.26,.94),(.135,.07,1.25),T)
    g.box((.3,1.31,1.36),(.35,.06,.35),GOLD)
    for x in [.13,.3,.47]:
        g.box((x,1.35,1.36),(.025,.035,.38),W)
    g.box((.3,1.35,1.36),(.38,.035,.028),W)
    g.ball((.59,1.33,.87),(.045,.04,.045),IRON,4,8)
    # Fill the existing arched upper windows without changing their outline.
    for yy in [-1.05,1.05]:
        g.box((0,yy+.225,2.71),(.40,.03,.42),GOLD)
        g.ball((0,yy+.225,2.91),(.20,.02,.20),GOLD,6,12)
        g.box((0,yy+.255,2.79),(.04,.04,.60),C)
        g.box((0,yy+.255,2.85),(.43,.04,.04),C)
    g.box((.90,1.17,1.58),(.32,.1,.52),C)
    g.box((.90,1.24,1.58),(.24,.05,.40),GOLD)
    g.box((.90,1.28,1.58),(.03,.03,.42),W)
    g.box((.90,1.28,1.58),(.26,.03,.035),W)
    # Twin beer mugs are modeled relief, not the original image on a card.
    g.box((.30,1.72,2.56),(.91,.10,.38),W)
    for x in [.05,.53]:
        g.beam((x,1.81,2.40),(x,1.81,2.71),.12,GOLD,8)
        g.ring((x,1.81,2.42),.127,.108,.035,C,8)
        for j in range(9):
            a=j*math.tau/9
            b=(j+1)*math.tau/9
            g.beam((x+.14+.095*math.cos(a),1.81,2.55+.12*math.sin(a)),
                   (x+.14+.095*math.cos(b),1.81,2.55+.12*math.sin(b)),.023,GOLD,6)
        for dx,dy,dz in [(-.07,0,0),(.035,.02,.025),(0,-.06,.04)]:
            g.ball((x+dx,1.81+dy,2.72+dz),(.09,.08,.06),FEATHER,4,8)


def repaired_tent(g):
    # Original intact priest tent: curved cloth shell and open tied curtains.
    for y in [-1.1,1.1]:
        g.beam((0,y,.15),(0,y,1.8),.06,W)
    g.beam((0,-1.2,1.8),(0,1.2,1.8),.07,C)
    for side in [-1,1]:
        vertices = []
        faces = []
        for i in range(9):
            t=i/8
            for j in range(9):
                y=-1.1+j*2.2/8
                vertices.append((side*1.08*t,y,.12+1.8*(1-t*t)**.72))
        for i in range(8):
            for j in range(8):
                k=i*9+j
                faces.append((k,k+1,k+10,k+9))
        g.skin(vertices,faces,CAN,.035)
        # Broad dark edge bindings follow the barrel profile.
        for y in [-1.11,1.11]:
            for i in range(8):
                a=i/8
                b=(i+1)/8
                g.beam((side*1.08*a,y,.12+1.8*(1-a*a)**.72),
                       (side*1.08*b,y,.12+1.8*(1-b*b)**.72),.045,S,6)
        for y in [-.55,.55]:
            for i in range(8):
                a=i/8
                b=(i+1)/8
                g.beam((side*1.085*a,y,.13+1.8*(1-a*a)**.72),
                       (side*1.085*b,y,.13+1.8*(1-b*b)**.72),.012,C,5)
        g.beam((side*1.4,1.25,.05),(0,1.1,1.8),.015,T,6)
        g.beam((side*1.4,1.25,0),(side*1.4,1.25,.20),.035,C,6)
        g.skin([(0,1.13,1.82),(side*.72,1.15,1.30),(side*.94,1.16,.18),
                (side*.64,1.17,.18),(side*.48,1.18,.82)],[(0,1,4),(1,2,3,4)],S,.025)
        g.beam((side*.48,1.20,.83),(side*.69,1.20,.78),.035,C,6)
    # Closed back panel and wooden entrance floor prevent see-through geometry.
    back = [(0,-1.08,.09)] + [(1.08*t,-1.08,.12+1.8*(1-t*t)**.72)
             for t in [1-i/8 for i in range(17)]]
    g.skin(back,[(0,i+1,i+2) for i in range(16)],CAN,.03)
    g.box((0,0,.065),(2.16,2.20,.13),T)
    for side in [-1,1]:
        g.box((side*1.065,0,.08),(.04,2.2,.16),CAN)
    for i in range(6):
        g.box((-.75+i*.3,.10,.09),(.28,2.15,.12),T)
    g.box((0,1.20,.085),(1.60,.22,.13),C)


def repaired_pavilion(g):
    for x in [-1,1]:
        for y in [-1,1]:
            g.box((x,y,.2),(.55,.55,.4),S)
            g.box((x,y,1),(.26,.26,1.4),T)
            g.box((x,y,1.75),(.5,.5,.2),C)
            g.box((x,y,.55),(.4,.4,.15),SL)
    for y in [-1,1]:
        g.box((0,y,1.74),(2.5,.25,.2),W)
    for x in [-1,1]:
        g.box((x,0,1.74),(.25,2.5,.2),W)
    # Complete four-sided blue canopy shown in original build1 artwork.
    rings = [(1.38,1.35,1.88),(.95,.93,2.04),(.48,.47,2.44),(.30,.30,2.49)]
    for index in range(len(rings)-1):
        a,b,z=rings[index]
        c,d,w=rings[index+1]
        vertices=[(-a,-b,z),(a,-b,z),(a,b,z),(-a,b,z),
                  (-c,-d,w),(c,-d,w),(c,d,w),(-c,d,w)]
        for side in range(4):
            next_side=(side+1)%4
            g.skin(vertices,[(side,next_side,next_side+4,side+4)],BL if index==0 else B,.045)
    # Square stepped cap, crown and restrained gold hem from the intact canopy.
    g.box((0,0,2.51),(.77,.77,.12),C)
    g.box((0,0,2.61),(.66,.66,.12),B)
    g.box((0,0,2.73),(.38,.38,.12),BL)
    for side in [-1,1]:
        g.box((0,side*1.34,1.88),(2.76,.07,.12),B)
        g.box((side*1.37,0,1.88),(.07,2.70,.12),B)
    for i in range(5):
        g.box((-.85+i*.43,0,1.1),(.4,1.6,.2),T)
    # Red-and-gold fabric strips follow two canopy slopes in the intact artwork.
    for axis in [0,1]:
        for width, material, lift in [(.26,GOLD,.015),(.19,18,.027)]:
            strip=[]
            for distance,height in [(.33,2.47),(.49,2.45),(.94,2.05),(1.34,1.90),(1.34,1.72)]:
                for across in [-width,width]:
                    strip.append((across,distance,height+lift) if axis==0
                                 else (-distance,across,height+lift))
            g.skin(strip,[(j*2,j*2+1,j*2+3,j*2+2) for j in range(4)],material,.018)


audit = json.loads((OUT / 'source-audit.json').read_text(encoding='utf8'))
bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
scene.name = 'Repaired_Buildings_Review'
materials = []
for item in audit[0]['materials']:
    m=bpy.data.materials.new(item['name'].split('.')[0])
    m.diffuse_color=item['color']
    m.use_nodes=True
    shader=m.node_tree.nodes.get('Principled BSDF')
    shader.inputs['Base Color'].default_value=item['color']
    shader.inputs['Roughness'].default_value=.86
    materials.append(m)
red=bpy.data.materials.new('Repaired_BannerRed')
red.diffuse_color=(.37,.055,.035,1)
red.use_nodes=True
red.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value=red.diffuse_color
red.node_tree.nodes['Principled BSDF'].inputs['Roughness'].default_value=.86
materials.append(red)


def mesh_object(name, geometry, vertices, collection):
    mesh=bpy.data.meshes.new(name)
    mesh.from_pydata(vertices,[],geometry.f)
    mesh.update()
    for m in materials:
        mesh.materials.append(m)
    for polygon, material in zip(mesh.polygons,geometry.m):
        polygon.material_index=material
    bm=bmesh.new()
    bm.from_mesh(mesh)
    bmesh.ops.recalc_face_normals(bm,faces=bm.faces)
    bm.to_mesh(mesh)
    bm.free()
    obj=bpy.data.objects.new(name,mesh)
    collection.objects.link(obj)
    return obj


records=[]
review=[]
for index, record in enumerate(audit):
    kind=record['name'].split('__')[0].lower()
    collection=bpy.data.collections.new(kind.title()+'_Repaired')
    scene.collection.children.link(collection)
    g=Geometry()
    globals()['repaired_'+kind](g)
    fit=np.array(record['fit'])
    world=np.column_stack([np.array(g.v),np.ones(len(g.v))]) @ fit
    # Keep added hems and pegs inside the approved model envelope.
    fitted=np.clip(world,np.array(record['min']),np.array(record['max']))
    envelope_adjustment=float(np.abs(fitted-world).max())
    world=fitted
    local=world-np.array(record['pivot'])
    name=kind+'_'+record['node']+'_repaired'
    obj=mesh_object(name,g,local.tolist(),collection)
    obj['sourceNodeId']=record['node']
    obj['variant']='Repaired; 3D geometry, original intact artwork reference'
    obj['sourcePivotBlender']=record['pivot']
    obj['originalAffineFitMaxError']=record['error']
    # FBX retains the existing model's local pivot, axes and unit scale.
    bpy.ops.object.select_all(action='DESELECT')
    obj.select_set(True)
    bpy.context.view_layer.objects.active=obj
    used=sorted(set(g.m))
    obj.data.materials.clear()
    for mi in used:
        obj.data.materials.append(materials[mi])
    for face,mi in zip(obj.data.polygons,g.m):
        face.material_index=used.index(mi)
    bpy.ops.export_scene.fbx(filepath=str(ASSETS/(name+'.fbx')),use_selection=True,
        object_types={'MESH'},axis_forward='-Z',axis_up='Y',global_scale=1,
        apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',bake_space_transform=True,
        use_mesh_modifiers=True,mesh_smooth_type='FACE',add_leaf_bones=False,
        bake_anim=False,path_mode='STRIP')
    obj.location=Vector((-14+index*14,0,0))-Vector(tuple((local.min(0)+local.max(0))/2))
    obj.location.z=-local.min(0)[2]
    review.append(obj)
    records.append(dict(name=name,kind=kind,fbx=str(ASSETS/(name+'.fbx')),
        sourcePivotBlender=record['pivot'],localMin=local.min(0).tolist(),
        localMax=local.max(0).tolist(),vertices=len(g.v),triangles=sum(len(f)-2 for f in g.f),
        fitError=record['error'],maxTrimAdjustment=envelope_adjustment,
        materials=[materials[i].name for i in used]))

# Review scene only: floor, studio lighting and camera are never exported.
floor_mat=bpy.data.materials.new('Review_Charcoal')
floor_mat.diffuse_color=(.045,.055,.065,1)
bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.04))
floor=bpy.context.object
floor.name='REVIEW_ONLY_Ground'
floor.data.materials.append(floor_mat)
for name,loc,energy,size in [('Key',(-12,12,22),4200,13),('Fill',(12,3,14),2600,12),('Rim',(0,-12,18),3400,10)]:
    data=bpy.data.lights.new(name,'AREA')
    data.energy=energy
    data.shape='DISK'
    data.size=size
    ob=bpy.data.objects.new(name,data)
    scene.collection.objects.link(ob)
    ob.location=loc
    ob.rotation_euler=(Vector((0,0,2))-ob.location).to_track_quat('-Z','Y').to_euler()
camera_data=bpy.data.cameras.new('Review_Camera')
camera=bpy.data.objects.new('Review_Camera',camera_data)
scene.collection.objects.link(camera)
camera.location=(16,32,24)
camera.rotation_euler=(Vector((0,0,2))-camera.location).to_track_quat('-Z','Y').to_euler()
camera_data.type='ORTHO'
camera_data.ortho_scale=45
scene.camera=camera
scene.world=bpy.data.worlds.new('Studio')
scene.world.use_nodes=True
scene.world.node_tree.nodes['Background'].inputs[0].default_value=(.3,.35,.4,1)
scene.world.node_tree.nodes['Background'].inputs[1].default_value=.5
scene.render.engine='CYCLES'
scene.cycles.samples=24
scene.cycles.use_denoising=True
scene.render.resolution_x=1800
scene.render.resolution_y=900
scene.render.resolution_percentage=100
scene.view_settings.view_transform='AgX'
bpy.ops.object.select_all(action='DESELECT')
for obj in review:
    obj.select_set(True)
bpy.context.view_layer.objects.active=review[0]
for screen in bpy.data.screens:
    for area in screen.areas:
        if area.type=='VIEW_3D':
            area.spaces.active.region_3d.view_perspective='CAMERA'
            area.spaces.active.shading.type='MATERIAL'
scene.render.filepath=str(OUT/'repaired-overview.png')
bpy.ops.wm.save_as_mainfile(filepath=str(ART/'Home-Repaired-Buildings.blend'))
(OUT/'models.json').write_text(json.dumps(records,indent=2),encoding='utf8')
bpy.ops.render.render(write_still=True)
# Individual front and back views are visual checks of actual closed geometry.
scene.render.resolution_x=1000
scene.render.resolution_y=1000
for index,obj in enumerate(review):
    target=Vector((-14+index*14,0,3 if index==0 else 2.5))
    camera_data.ortho_scale=15 if index==0 else 11
    for suffix,offset in [('front',(11,18,12)),('back',(-11,-18,12))]:
        camera.location=target+Vector(offset)
        camera.rotation_euler=(target-camera.location).to_track_quat('-Z','Y').to_euler()
        scene.render.filepath=str(OUT/(records[index]['kind']+'-'+suffix+'.png'))
        bpy.ops.render.render(write_still=True)
print('Repaired model build completed:',[(r['kind'],r['triangles']) for r in records])
