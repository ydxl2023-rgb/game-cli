"""Export each visible solid separately, with an explicit layout/material manifest."""
import bpy,json,re,shutil,contextlib,io
from pathlib import Path
from mathutils import Vector,Matrix
OUT=Path('G:/Works/GameCLI/GameCLI/examples/unitys/rpg3x/client/Assets/Models/Miniwow')
OUT.mkdir(parents=True,exist_ok=True)
scene=bpy.data.scenes['Miniwow_LockedVolumes']
models=[o for o in scene.objects if o.type=='MESH' and not o.hide_render]
temp=bpy.data.scenes.new('FBX_Export_Temporary');original_scene=bpy.context.window.scene
bpy.context.window.scene=temp
records=[];materials={}
def safe(s):return re.sub(r'[^A-Za-z0-9_-]','_',s)
def mat_key(m):return re.sub(r'\.\d+$','',m.name)
try:
 for source in models:
  family=source.name.split('__')[0].lower();terrain=source.name.startswith('ORIGINAL_TERRAIN') or source.get('sourceNodeId') in ['1087','1262']
  category='Terrain' if terrain else 'Buildings' if family in ['inn','tower','tent','pavilion','forgebase','wellrim','wellroof','bridge','arch','roof','chimney','pit'] else 'Vegetation' if family in ['tree','bush','pine','dead','grass'] else 'Props'
  node=str(source.get('sourceNodeId','854' if terrain else source.name));name=safe(family+'_'+node)
  folder=OUT/category;folder.mkdir(exist_ok=True)
  pivot=source.matrix_world.translation.copy()
  mesh=source.data.copy();obj=bpy.data.objects.new(name,mesh);temp.collection.objects.link(obj)
  for v in mesh.vertices:v.co=source.matrix_world@v.co-pivot
  used=sorted({p.material_index for p in mesh.polygons});oldmats=list(source.data.materials);indices=[used.index(p.material_index) for p in mesh.polygons]
  mesh.materials.clear();keys=[]
  for index in used:
   mat=oldmats[index];key=mat_key(mat);keys.append(key);mesh.materials.append(mat)
   if key not in materials:
    bs=next((n for n in mat.node_tree.nodes if n.type=='BSDF_PRINCIPLED'),None) if mat.use_nodes else None
    color=list(bs.inputs['Base Color'].default_value) if bs else list(mat.diffuse_color)
    image=next((n.image for n in mat.node_tree.nodes if n.type=='TEX_IMAGE' and n.image),None) if mat.use_nodes else None
    texture=''
    if image:
     td=OUT/'Textures';td.mkdir(exist_ok=True);target=td/(safe(key)+'.png')
     if image.packed_file:target.write_bytes(image.packed_file.data)
     else:shutil.copyfile(bpy.path.abspath(image.filepath),target)
     texture='Assets/Models/Miniwow/Textures/'+target.name
    materials[key]={'name':key,'color':color,'texture':texture,'unlit':bool(image),'roughness':float(bs.inputs['Roughness'].default_value) if bs else 1}
  for face,index in zip(mesh.polygons,indices):face.material_index=index
  obj.select_set(True);bpy.context.view_layer.objects.active=obj
  with contextlib.redirect_stdout(io.StringIO()):
   bpy.ops.export_scene.fbx(filepath=str(folder/(name+'.fbx')),use_selection=True,object_types={'MESH'},axis_forward='-Z',axis_up='Y',global_scale=1,apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',bake_space_transform=True,use_mesh_modifiers=True,mesh_smooth_type='FACE',add_leaf_bones=False,bake_anim=False,path_mode='STRIP')
  world=[source.matrix_world@v.co for v in source.data.vertices]
  records.append({'name':name,'sourceNode':node,'category':category,'file':'Assets/Models/Miniwow/'+category+'/'+name+'.fbx','position':[pivot.x,pivot.z,pivot.y],'materials':keys,'min':[min(v[k] for v in world) for k in [0,2,1]],'max':[max(v[k] for v in world) for k in [0,2,1]],'vertexCount':len(mesh.vertices)})
  bpy.data.objects.remove(obj,do_unlink=True);bpy.data.meshes.remove(mesh)
 cam=scene.camera;pos=cam.matrix_world.translation;forward=cam.matrix_world.to_quaternion()@Vector((0,0,-1));up=cam.matrix_world.to_quaternion()@Vector((0,1,0))
 manifest={'sourceBlend':bpy.data.filepath,'sourceScene':scene.name,'models':records,'materials':list(materials.values()),'camera':{'position':[pos.x,pos.z,pos.y],'forward':[forward.x,forward.z,forward.y],'up':[up.x,up.z,up.y],'verticalSize':cam.data.ortho_scale*scene.render.resolution_y/scene.render.resolution_x/2,'referenceAspect':scene.render.resolution_x/scene.render.resolution_y},'limitations':['Source reconstruction retains documented silhouette and decorative navigation overlap limitations.','No new obstacle colliders or navigation bake are created.']}
 (OUT/'scene-layout.json').write_text(json.dumps(manifest,ensure_ascii=False,indent=2),encoding='utf8')
 print('Exported',len(records),'FBX files;',len(materials),'shared materials')
finally:
 bpy.context.window.scene=original_scene
 bpy.data.scenes.remove(temp)
