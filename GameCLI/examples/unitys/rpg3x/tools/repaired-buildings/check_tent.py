import bpy
from pathlib import Path
from mathutils import Vector
root=Path(__file__).resolve().parents[2]
bpy.ops.wm.open_mainfile(filepath=str(root/'art/repaired-buildings/Home-Repaired-Buildings.blend'))
scene=bpy.context.scene
cam=scene.camera
cam.location=(11,18,14.5)
cam.rotation_euler=(Vector((0,0,2.5))-cam.location).to_track_quat('-Z','Y').to_euler()
cam.data.ortho_scale=11
bpy.context.view_layer.update()
for px,py in [(645,590),(680,620),(612,561),(645,650),(600,700)]:
    origin=cam.matrix_world @ Vector(((px/1000-.5)*11,(.5-py/1000)*11,0))
    direction=cam.matrix_world.to_quaternion() @ Vector((0,0,-1))
    hit,pos,norm,face,obj,mat=scene.ray_cast(bpy.context.evaluated_depsgraph_get(),origin,direction)
    print(px,py,hit,obj.name if obj else None,face,list(pos),obj.data.materials[obj.data.polygons[face].material_index].name if obj and face>=0 else None)
