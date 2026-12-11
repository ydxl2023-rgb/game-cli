"""Repair the user's selected gabled shop without changing existing variants."""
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
OUT = ROOT / 'runs/20261211-gabled-shop'
ART = ROOT / 'art/repaired-buildings'
ASSETS = ROOT / 'client/Assets/Models/Miniwow/Repaired'
OUT.mkdir(parents=True, exist_ok=True)
code = (SOURCE / 'build_locked_volumes.py').read_text(encoding='utf8')
definitions = [n for n in ast.parse(code).body if isinstance(n, (ast.ClassDef, ast.FunctionDef)) and n.name != 'material']
W,T,C,B,BL,S,SL,CAN,DARK,IRON,GOLD,PINE,LEAF,OCHRE,PURPLE,WATER,FIRE,FEATHER = range(18)
exec(compile(ast.Module(body=definitions, type_ignores=[]), 'approved-geometry', 'exec'))
damaged_pavilion = pavilion
function = next(n for n in definitions if n.name == 'pavilion')
repaired = ast.get_source_segment(code, function)
repaired = repaired.replace('-(.24 if i==6 and j%2 else 0)', '')
repaired = repaired.replace('    if (i,j) in [(2,3),(3,3),(4,6),(5,6)]:continue', '')
repaired = repaired.replace(' g.box((0,-.8,2.75),(1.15,.6,.13),T,.15)', '')
repaired = repaired.replace('g.box((x,y,1.75),(.5,.5,.2),C)', 'g.box((x,y,1.68),(.5,.5,.2),C)')
repaired = repaired.replace('(0,y,1.85)', '(0,y,1.69)').replace('(x,0,1.85)', '(x,0,1.69)')
repaired = repaired.replace('g.skin(vs,fs,B,.04)', 'g.skin(vs,[tuple(reversed(f)) for f in fs] if side==1 else fs,B,.04)')
repaired = repaired.replace('g.beam((-1.2,y,1.9),(0,y,2.6),.08,C,4);g.beam((0,y,2.6),(1.2,y,1.9),.08,C,4)',
    'g.beam((-1.2,y,1.76),(0,y,2.46),.08,C,4);g.beam((0,y,2.46),(1.2,y,1.76),.08,C,4)')
exec(repaired)
g = Geometry()
pavilion(g)
# Complete ridge and bargeboards retain the original straight gable silhouette.
g.box((0,0,2.63),(.16,2.7,.10),B)
for y in [-1.29,1.29]:
    for side in [-1,1]:
        g.beam((0,y,2.62),(side*1.36,y,1.78),.055,C,4)
for side in [-1,1]:
    g.box((side*1.34,0,1.73),(.065,2.7,.12),C)
# Repair the existing trading table's supports and front board.
for x in [-.7,.7]:
    for y in [-.55,.55]:
        g.box((x,y,.58),(.12,.12,1.04),W)
g.box((0,.77,.86),(2.1,.10,.30),T)

record = next(r for r in json.loads((ROOT / 'runs/20261210-repaired-buildings/source-audit.json').read_text(encoding='utf8')) if r['name'].startswith('PAVILION'))
fit = np.array(record['fit'])
pivot = np.array(record['pivot'])
world = np.column_stack([np.array(g.v),np.ones(len(g.v))]) @ fit
print('Envelope before trim:',world.min(0).tolist(),world.max(0).tolist())
world = np.clip(world,np.array(record['min']),np.array(record['max']))
local = world-pivot
assert np.all(world.min(0) >= np.array(record['min'])-.001)
assert np.all(world.max(0) <= np.array(record['max'])+.001)
bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
scene.name = 'Gabled_Shop_Repaired'
materials = []
for entry in record['materials']:
    m = bpy.data.materials.new(entry['name'].split('.')[0])
    m.diffuse_color = entry['color']
    m.use_nodes = True
    m.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = entry['color']
    m.node_tree.nodes['Principled BSDF'].inputs['Roughness'].default_value = .86
    materials.append(m)


def make_object(name, geometry, vertices):
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(vertices, [], geometry.f)
    mesh.update()
    used = sorted(set(geometry.m))
    for index in used:
        mesh.materials.append(materials[index])
    for face,index in zip(mesh.polygons,geometry.m):
        face.material_index = used.index(index)
    bm = bmesh.new()
    bm.from_mesh(mesh)
    bmesh.ops.recalc_face_normals(bm,faces=bm.faces)
    bm.to_mesh(mesh)
    bm.free()
    obj = bpy.data.objects.new(name,mesh)
    scene.collection.objects.link(obj)
    return obj


name = 'shop_gabled_building-60019_repaired'
obj = make_object(name,g,local.tolist())
obj['sourceNodeId'] = record['node']
obj['variant'] = 'Repaired original gabled shop; user selected 2026-12-11'
obj['sourcePivotBlender'] = record['pivot']
obj.select_set(True)
bpy.context.view_layer.objects.active = obj
bpy.ops.export_scene.fbx(filepath=str(ASSETS/(name+'.fbx')),use_selection=True,
    object_types={'MESH'},axis_forward='-Z',axis_up='Y',global_scale=1,
    apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',bake_space_transform=True,
    use_mesh_modifiers=True,mesh_smooth_type='FACE',add_leaf_bones=False,
    bake_anim=False,path_mode='STRIP')
(OUT/'models.json').write_text(json.dumps([dict(name=name,triangles=sum(len(f)-2 for f in g.f),
    localMin=local.min(0).tolist(),localMax=local.max(0).tolist(),sourcePivotBlender=record['pivot'],
    originalAffineFitMaxError=record['error'],sourceNode=record['node'])],indent=2),encoding='utf8')
# Review translation is not part of the exported model.
offset = Vector(tuple(-(local.min(0)+local.max(0))/2))
offset.z = -local.min(0)[2]
obj.location = offset
ground = bpy.data.materials.new('Review_Ground')
ground.diffuse_color = (.07,.08,.09,1)
bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.04))
bpy.context.object.name = 'REVIEW_ONLY_Ground'
bpy.context.object.data.materials.append(ground)
for light_name,location,energy,size in [('Key',(-8,10,15),2000,8),('Fill',(8,5,10),1500,8),('Rim',(0,-8,12),2000,7)]:
    data = bpy.data.lights.new(light_name,'AREA')
    data.energy = energy
    data.shape = 'DISK'
    data.size = size
    light = bpy.data.objects.new(light_name,data)
    scene.collection.objects.link(light)
    light.location = location
    light.rotation_euler = (Vector((0,0,2))-light.location).to_track_quat('-Z','Y').to_euler()
camera_data = bpy.data.cameras.new('Review_Camera')
camera = bpy.data.objects.new('Review_Camera',camera_data)
scene.collection.objects.link(camera)
scene.camera = camera
camera_data.type = 'ORTHO'
camera_data.ortho_scale = 11
camera.location = (11,18,14)
camera.rotation_euler = (Vector((0,0,2.6))-camera.location).to_track_quat('-Z','Y').to_euler()
scene.world = bpy.data.worlds.new('Studio')
scene.world.use_nodes = True
scene.world.node_tree.nodes['Background'].inputs[0].default_value = (.3,.35,.4,1)
scene.world.node_tree.nodes['Background'].inputs[1].default_value = .5
scene.render.engine = 'CYCLES'
scene.cycles.samples = 32
scene.cycles.use_denoising = True
scene.render.resolution_x = 1100
scene.render.resolution_y = 1100
scene.render.resolution_percentage = 100
scene.view_settings.view_transform = 'AgX'
bpy.ops.object.select_all(action='DESELECT')
obj.select_set(True)
bpy.context.view_layer.objects.active = obj
for screen in bpy.data.screens:
    for area in screen.areas:
        if area.type == 'VIEW_3D':
            area.spaces.active.region_3d.view_perspective = 'CAMERA'
            area.spaces.active.shading.type = 'MATERIAL'
scene.render.filepath = str(OUT/'shop-repaired-front.png')
bpy.ops.wm.save_as_mainfile(filepath=str(ART/'Shop-Gabled-Repaired.blend'))
bpy.ops.render.render(write_still=True)
camera.location = (-11,-18,14)
camera.rotation_euler = (Vector((0,0,2.6))-camera.location).to_track_quat('-Z','Y').to_euler()
scene.render.filepath = str(OUT/'shop-repaired-back.png')
bpy.ops.render.render(write_still=True)
print('Complete gabled shop exported:',name)
