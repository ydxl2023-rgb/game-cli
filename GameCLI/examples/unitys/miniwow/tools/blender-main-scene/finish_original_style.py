import bpy,json
from pathlib import Path
from mathutils import Vector
OUT=Path(__file__).resolve().parent
s=bpy.context.scene;cam=s.camera
canopies=[o for o in s.objects if 'Forest_Canopy' in o.name]
for i in range(0,len(canopies),7):
    material=canopies[i].data.materials[0]
    for o in canopies[i:i+7]:o.data.materials[0]=material
for material in {o.data.materials[0] for o in canopies}:
    nt=material.node_tree;bs=next(n for n in nt.nodes if n.type=='BSDF_PRINCIPLED')
    noise=nt.nodes.new('ShaderNodeTexNoise');noise.inputs['Scale'].default_value=8;noise.inputs['Detail'].default_value=3
    bump=nt.nodes.new('ShaderNodeBump');bump.inputs['Strength'].default_value=.23;bump.inputs['Distance'].default_value=.12
    nt.links.new(noise.outputs['Fac'],bump.inputs['Height']);nt.links.new(bump.outputs[0],bs.inputs['Normal'])
for o in s.objects:
    if 'SourcePaintedGround' in o.name:
        nt=o.data.materials[0].node_tree;im=next(n for n in nt.nodes if n.type=='TEX_IMAGE');bs=next(n for n in nt.nodes if n.type=='BSDF_PRINCIPLED')
        cutoff=nt.nodes.new('ShaderNodeMath');cutoff.operation='GREATER_THAN';cutoff.inputs[1].default_value=.8
        nt.links.new(im.outputs['Alpha'],cutoff.inputs[0]);nt.links.new(cutoff.outputs[0],bs.inputs['Alpha'])
s.render.resolution_x=1800;s.render.resolution_y=1600;s.render.resolution_percentage=100
cam.data.ortho_scale=94
s.render.filepath=str(OUT/'miniwow-original-style-preview.png');bpy.ops.render.render(write_still=True)
location=cam.location.copy();rotation=cam.rotation_euler.copy();scale=cam.data.ortho_scale
cam.location=(-6,-23,14);cam.rotation_euler=(Vector((-20,-2,3.5))-cam.location).to_track_quat('-Z','Y').to_euler();cam.data.ortho_scale=17
s.render.resolution_x=1400;s.render.resolution_y=1400;s.render.filepath=str(OUT/'miniwow-original-style-detail.png');bpy.ops.render.render(write_still=True)
cam.location=location;cam.rotation_euler=rotation;cam.data.ortho_scale=scale
s.render.resolution_x=1800;s.render.resolution_y=1600;s.render.filepath=str(OUT/'miniwow-original-style-preview.png')
deps=bpy.context.evaluated_depsgraph_get();tris=0;meshes=0
for o in s.objects:
    if o.type=='MESH' and not o.hide_render:
        meshes+=1;e=o.evaluated_get(deps);me=e.to_mesh();tris+=sum(len(f.vertices)-2 for f in me.polygons);e.to_mesh_clear()
(OUT/'original-style-stats.json').write_text(json.dumps({'visible_mesh_objects':meshes,'evaluated_triangles':tris,'ground':'original hand-painted texture, original UV interpolation','style':'Miniwow original-art-inspired volumetric reconstruction'},indent=2))
bpy.ops.wm.save_as_mainfile(filepath=str(OUT/'miniwow-original-style.blend'))
print('Saved final scene',meshes,tris)
