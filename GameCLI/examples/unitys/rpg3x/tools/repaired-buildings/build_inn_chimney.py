"""Blender background build. Coordinates are relative to the repaired inn pivot."""
from pathlib import Path
import bpy

root = Path(__file__).resolve().parents[2]
bpy.ops.wm.read_factory_settings(use_empty=True)
points, faces, colors = [], [], []


def stone(x, y, z, width, depth, height, slot):
    i = len(points)
    for dz in (0, height):
        for dx, dy in ((-1,-1),(1,-1),(1,1),(-1,1)):
            points.append((x+dx*width/2, y+dy*depth/2, z+dz))
    for face in ((0,3,2,1),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)):
        faces.append(tuple(i+j for j in face))
        colors.append(slot)


# Slate flashing, recessed mortar and alternating stone courses.
stone(0,0,0,1.29,1.27,1.01,9)
stone(0,0,1,1.13,1.12,.14,5)
stone(0,0,1.14,.89,.89,1.8,8)
for row in range(5):
    for side in (-1,1):
        x,y = (.24*side,0) if row%2 else (0,.24*side)
        w,d = (.468,.96) if row%2 else (.96,.468)
        stone(x,y,1.14+row*.36,w,d,.35,6 if (row+side)%4==0 else 5)
stone(0,0,2.94,1.06,1.06,.11,9)
stone(0,0,3.05,1.21,1.21,.13,5)
stone(0,0,3.18,.78,.78,.012,8)
for side in (-1,1):
    stone(0,side*.495,3.18,1.26,.27,.25,6)
    stone(side*.495,0,3.18,.27,.709,.25,6)
mesh = bpy.data.meshes.new("InnChimney")
mesh.from_pydata(points, [], faces)
mesh.update()
uv = mesh.uv_layers.new(name="RepairedPalette")
for poly, c in zip(mesh.polygons, colors):
    for loop in poly.loop_indices:
        uv.data[loop].uv = ((c+.5)/32,.5)
obj = bpy.data.objects.new(mesh.name,mesh)
bpy.context.collection.objects.link(obj)
obj.select_set(True)
bpy.context.view_layer.objects.active=obj
bpy.ops.wm.save_as_mainfile(filepath=str(root/'art/repaired-buildings/InnChimney.blend'))
bpy.ops.export_scene.fbx(filepath=str(root/'client/Assets/Models/Miniwow/Repaired/InnChimney.fbx'),
    use_selection=True,axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_ALL',
    bake_space_transform=True,mesh_smooth_type='FACE',bake_anim=False)
