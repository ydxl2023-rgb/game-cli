"""Run inside Blender. Simplified 3D interpretation of Building_sdc's playable village.
Unity X/Z -> Blender X/Y; floor Y=35 -> Blender Z=0. No Unity assets modified.
"""
import bpy, math, random, json
from pathlib import Path
from mathutils import Vector

OUT = Path(__file__).resolve().parent
PREFIX = 'Ranch_MiniwowMain'
random.seed(17)
scene = bpy.data.scenes.new('Miniwow_LowPoly')
bpy.context.window.scene = scene
root = bpy.data.objects.new(PREFIX + '_ROOT', None)
scene.collection.objects.link(root)
root['source'] = 'tools/main-scene/scene.json / Building_sdc'
root['coordinates'] = 'Unity (x,y,z) -> Blender (x,z,y-35)'
root['scope'] = 'Playable village; distant placeholder facilities excluded'
groups = {}
for key in ['Terrain','Roads','Facilities','Gate_Bridge','Cemetery','Camp','Forest','Presentation']:
    c = bpy.data.collections.new(PREFIX+'_'+key)
    scene.collection.children.link(c)
    groups[key] = c

def mat(name, color):
    m = bpy.data.materials.new('Ranch_'+name)
    m.diffuse_color = (*color,1)
    m.use_nodes = True
    bs = next(n for n in m.node_tree.nodes if n.type == 'BSDF_PRINCIPLED')
    bs.inputs['Base Color'].default_value = (*color,1)
    bs.inputs['Roughness'].default_value = .86
    return m

grass=mat('MutedGrass',(.29,.38,.16)); dirt=mat('WarmEarth',(.49,.32,.15))
roadmat=mat('SandPath',(.66,.47,.25)); stone=mat('WarmStone',(.43,.43,.38))
wood=mat('WarmWood',(.30,.15,.065)); trim=mat('HoneyWood',(.49,.28,.105))
wall=mat('CreamPlaster',(.78,.63,.38)); blue=mat('BlueRoof',(.10,.27,.46))
red=mat('BarnRed',(.56,.17,.095)); dark=mat('DeepShadow',(.055,.07,.065))
leaf=mat('SageFoliage',(.19,.31,.18)); leaf2=mat('OliveFoliage',(.36,.40,.16))
water=mat('StreamBlue',(.17,.39,.43)); gold=mat('WarmAmber',(.92,.57,.12))

def finish(o,name,material,group='Facilities'):
    o.name=PREFIX+'_'+name
    for c in list(o.users_collection): c.objects.unlink(o)
    groups[group].objects.link(o)
    if group != 'Presentation': o.parent=root
    if material:o.data.materials.append(material)
    return o

def cube(name,pos,size,material,group='Facilities',bevel=0):
    bpy.ops.mesh.primitive_cube_add(size=1,location=pos)
    o=bpy.context.object;o.dimensions=size
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    finish(o,name,material,group)
    if bevel:
        m=o.modifiers.new('SoftCorners','BEVEL');m.width=bevel;m.segments=1
    return o

def cone(name,pos,r1,r2,depth,material,group='Facilities',verts=8):
    bpy.ops.mesh.primitive_cone_add(vertices=verts,radius1=r1,radius2=r2,depth=depth,location=pos)
    return finish(bpy.context.object,name,material,group)

def mesh(name,verts,faces,material,group='Facilities'):
    me=bpy.data.meshes.new(PREFIX+'_'+name);me.from_pydata(verts,[],faces);me.update()
    o=bpy.data.objects.new(PREFIX+'_'+name,me);groups[group].objects.link(o);o.parent=root
    me.materials.append(material);return o

def roof(name,x,y,z,w,d,h,material=blue,group='Facilities'):
    vs=[(x-w/2,y-d/2,z),(x+w/2,y-d/2,z),(x+w/2,y+d/2,z),(x-w/2,y+d/2,z),(x,y-d/2,z+h),(x,y+d/2,z+h)]
    return mesh(name,vs,[(0,1,4),(3,5,2),(0,4,5,3),(4,1,2,5),(0,3,2,1)],material,group)

def beam(name,a,b,width,material,group):
    mid=(Vector(a)+Vector(b))/2;o=cube(name,mid,(width,width,(Vector(b)-Vector(a)).length),material,group)
    o.rotation_euler=(Vector(b)-Vector(a)).to_track_quat('Z','Y').to_euler();return o

def path(name,points,width):
    for i,(a,b) in enumerate(zip(points,points[1:])):
        dx=b[0]-a[0];dy=b[1]-a[1];o=cube(name+str(i),((a[0]+b[0])/2,(a[1]+b[1])/2,.065),(math.hypot(dx,dy)+.4,width,.12),roadmat,'Roads')
        o.rotation_euler.z=math.atan2(dy,dx)
        cone(name+'Joint'+str(i),(*a,.07),width/2,width/2,.13,roadmat,'Roads',12)

def house(name,x,y,w,d,h,roofmat=blue):
    cube(name+'_Foundation',(x,y,.25),(w+.5,d+.5,.5),stone,bevel=.1)
    cube(name+'_Walls',(x,y,h/2+.5),(w,d,h),wall,bevel=.08)
    roof(name+'_Roof',x,y,h+.5,w+.9,d+.9,1.8,roofmat)
    for sx in [-1,1]:
        cube(name+'_Corner',(x+sx*(w/2-.13),y-d/2-.05,h/2+.5),(.25,.25,h),wood)
        cube(name+'_Window',(x+sx*w*.29,y-d/2-.08,h*.63),(.85,.12,1),dark)
        cube(name+'_WindowSill',(x+sx*w*.29,y-d/2-.15,h*.63-.55),(1.05,.3,.16),trim)
    cube(name+'_Door',(x,y-d/2-.08,1.35),(1.15,.15,2),wood)
    cube(name+'_Lintel',(x,y-d/2-.12,h+.3),(w,.25,.3),wood)
    return (x,y)

# Compact terrain slab, preserving the main village's world-unit spacing.
outline=[(-60,-10),(-49,-17),(-28,-17),(-8,-14),(9,-6),(13,16),(10,39),(0,48),(-24,50),(-43,44),(-50,26),(-48,11),(-60,10)]
n=len(outline);vs=[(x,y,z) for z in [-2,0] for x,y in outline]
base=mesh('VillageTerrain',vs,[tuple(range(n,2*n)),tuple(reversed(range(n)))]+[(i,(i+1)%n,(i+1)%n+n,i+n) for i in range(n)],grass,'Terrain')
base.data.materials.append(dirt)
for f in base.data.polygons:
    if f.index>0:f.material_index=1
cone('CentralPlaza',(-17,15,.03),8,8,.1,roadmat,'Roads',12)
path('EntryRoad',[(-59,4),(-42,4),(-32,7),(-23,11),(-17,15)],3.3)
path('MarketRoad',[(-17,15),(-14,23),(-9,29),(-4,34)],3)
path('SouthernRoad',[(-23,11),(-25,4),(-25,-3),(-20,-6)],2.8)
path('AuctionLane',[(-17,15),(-12,11),(-10,8)],2.5)
path('CemeteryLane',[(-23,11),(-27,19),(-29,27),(-28,35)],2.4)
path('CampLane',[(-14,23),(-17,32),(-18,39)],2.5)
path('ForgeLane',[(-14,23),(-6,24),(-1.7,26.8)],2.5)

house('Inn_60017',-20.1,-3.6,5.2,4,4.2)
house('Hospital_60018',-28.2,.1,4.5,4,3.3)
cube('Hospital_EmblemVertical',(-28.2,-2.04,3),( .28,.16,1.2),red)
cube('Hospital_EmblemHorizontal',(-28.2,-2.06,3),(.95,.18,.28),red)
house('Auction_60019',-8.9,7.6,6,4.5,3.7)
cube('Auction_Counter',(-8.9,4.5,1),(4,1.1,1.7),trim)
house('Tailor_60016',-10,30.7,4.1,3.7,3.1)
house('Alchemy_60003',-3.8,36,4,3.5,3.2)
house('Forge_60002',-.7,26.8,4.6,4,3.1)
cube('Forge_Chimney',(2.1,27.8,2.9),(1.2,1.6,5.8),stone,bevel=.1)
cube('Forge_Firebox',(2.1,26.94,.9),(.8,.1,1.1),dark)
cube('Forge_AnvilBase',(-1,23.5,.5),(.8,.8,1),wood)
cube('Forge_Anvil',(-1,23.5,1.15),(1.5,.7,.35),stone,bevel=.1)

# Well: 12-sided open rim and two supports; no individual bricks or roof tiles.
x,y=-17.2,14.1
cone('Well_Platform',(x,y,.17),2.2,2.2,.34,stone,verts=12)
for i in range(12):
    a=2*math.pi*i/12;o=cube('Well_Rim',(x+1.4*math.cos(a),y+1.4*math.sin(a),.95),(.72,.45,1.2),stone)
    o.rotation_euler.z=a+math.pi/2
cone('Well_Water',(x,y,.55),1.15,1.15,.05,dark,verts=12)
for sx in [-1,1]:cube('Well_Post',(x+sx*1.7,y,2),(.3,.3,3.5),wood)
roof('Well_BlueCanopy',x,y,3.7,4.3,3,1.1)
cube('Well_Chest',(x+2.7,y-.7,.55),(1.4,.9,1.1),trim,bevel=.1)

# Source gate towers are at X -42, Z 0 / 10; arch spans between them.
for yy in [0,10]:
    cube('Gate_Tower',(-42,yy,3),(3.6,3.6,6),stone,'Gate_Bridge',.13)
    cube('Gate_TimberCrown',(-42,yy,6.4),(4,4,1.5),wood,'Gate_Bridge')
    cone('Gate_PyramidRoof',(-42,yy,8.2),3.2,0,2.2,blue,'Gate_Bridge',4).rotation_euler.z=math.pi/4
    beam('Gate_Flagpole',(-42,yy,9.3),(-42,yy,10.3),.1,wood,'Gate_Bridge')
    mesh('Gate_Flag',[(-42,yy,10.3),(-42,yy+1.5,10),(-42,yy,9.7)],[(0,1,2)],blue,'Gate_Bridge')
for i in range(7):
    a=math.pi*i/7;b=math.pi*(i+1)/7
    vv=[(xx,5+r*math.cos(t),4.3+r*.65*math.sin(t)) for xx in [-42.6,-41.4] for r,t in [(3,a),(4,a),(4,b),(3,b)]]
    mesh('Gate_ArchStone',vv,[(0,3,2,1),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],stone,'Gate_Bridge')
cube('Stream',(-55,2,-.03),(4,19,.1),water,'Terrain')
cube('WestBridge_Deck',(-54,4,.4),(10,3.4,.5),trim,'Gate_Bridge')
for yy in [2.3,5.7]:
    beam('Bridge_Rail',(-59,yy,1.6),(-49,yy,1.6),.2,wood,'Gate_Bridge')
    for xx in [-59,-54,-49]:cube('Bridge_Post',(xx,yy,.95),(.3,.3,1.7),wood,'Gate_Bridge')

cube('Cemetery_Plot',(-32,25,.09),(9,11,.18),dirt,'Cemetery')
for xx,yy in [(-34,22),(-30,22),(-34,26),(-30,26),(-34,30)]:
    cube('Grave_Mound',(xx,yy,.2),(1.5,2.4,.3),stone,'Cemetery',.15)
    cube('Grave_Headstone',(xx,yy+1,1),(.85,.35,1.5),stone,'Cemetery',.18)
for xx in [-37,-27]:
    for yy in [19,31]:cube('Cemetery_Pier',(xx,yy,.8),(.7,.7,1.6),stone,'Cemetery')
beam('Cemetery_BackFence',(-37,31,1),(-27,31,1),.25,wood,'Cemetery')
cone('Gryphon_Platform',(-29,36,.3),3,3,.6,stone,'Camp',8)
cube('Gryphon_SignPost',(-31,34,1.4),(.25,.25,2.8),wood,'Camp')
cube('Gryphon_BlueSign',(-31,34,2.4),(1.8,.2,.75),blue,'Camp')

roof('Camp_Tent',-19,40,.2,6,5,3.5,wall,'Camp')
mesh('Tent_Door',[(-19.9,37.46,.2),(-18.1,37.46,.2),(-19,37.46,2.5)],[(0,1,2)],dark,'Camp')
cone('Camp_FireRing',(-18,34,.25),1.3,1.3,.4,stone,'Camp',8)
cone('Camp_Fire',(-18,34,.9),.7,0,1.2,gold,'Camp',5)
for yy in [32,36]:cube('Camp_Bench',(-21,yy,.6),(2.6,.7,.6),wood,'Camp')

def tree(x,y,h,pine=False):
    cone('Tree_Trunk',(x,y,h*.27),.4,.28,h*.54,wood,'Forest',6)
    if pine:
        for z,r in [(h*.53,h*.36),(h*.72,h*.27)]:cone('Pine_Crown',(x,y,z),r,0,h*.55,leaf,'Forest',7)
    else:
        bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=1,radius=1,location=(x,y,h*.7))
        o=bpy.context.object;o.scale=(h*.39,h*.35,h*.4)
        bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
        finish(o,'Tree_Crown',leaf2 if random.random()<.4 else leaf,'Forest')

# Sparse boundary silhouettes, derived from source vegetation anchors.
for i,(x,y,h) in enumerate([(-45,-10,6),(-38,-13,6),(-31,-12,5),(-7,-9,6),(1,-5,6),(8,12,7),(9,23,6),(9,38,7),(-1,45,6),(-12,45,6),(-24,46,6),(-39,40,6),(-44,32,7),(-46,23,5),(-46,15,6),(-48,-4,5)]):tree(x,y,h,i%3==0)
for x,y,s in [(-44,43,6),(-34,48,5),(7,43,5),(10,18,4),(-47,-12,4)]:
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=1,radius=1,location=(x,y,s*.35))
    o=bpy.context.object;o.scale=(s,s*.7,s*.8);bpy.ops.object.transform_apply(location=False,rotation=False,scale=True);finish(o,'Boundary_Rock',stone,'Forest')

# Camera and neutral studio lighting; original startup scene is preserved separately.
world=bpy.data.worlds.new(PREFIX+'_World');scene.world=world;world.use_nodes=True
bg=next(n for n in world.node_tree.nodes if n.type=='BACKGROUND');bg.inputs[0].default_value=(.60,.69,.77,1);bg.inputs[1].default_value=.65
bpy.ops.object.light_add(type='AREA',location=(-25,-20,65));light=bpy.context.object;light.data.energy=23000;light.data.shape='DISK';light.data.size=45;finish(light,'Softbox',None,'Presentation')
bpy.ops.object.light_add(type='SUN',location=(0,0,30));sun=bpy.context.object;sun.data.energy=2;sun.rotation_euler=(.45,-.4,-.5);sun.data.angle=.2;finish(sun,'Sun',None,'Presentation')
bpy.ops.object.camera_add(location=(65,-90,100));cam=bpy.context.object;finish(cam,'Camera',None,'Presentation')
target=Vector((-23,16,1));cam.rotation_euler=(target-cam.location).to_track_quat('-Z','Y').to_euler();cam.data.type='ORTHO';cam.data.ortho_scale=97;scene.camera=cam
scene.render.resolution_x=1500;scene.render.resolution_y=1500;scene.render.resolution_percentage=100
scene.render.image_settings.file_format='PNG';scene.render.filepath=str(OUT/'miniwow-lowpoly-preview.png')
scene.view_settings.view_transform='AgX'
for o in bpy.context.selected_objects:o.select_set(False)
root.select_set(True);bpy.context.view_layer.objects.active=root
for screen in bpy.data.screens:
    for area in screen.areas:
        if area.type=='VIEW_3D':
            area.spaces.active.region_3d.view_perspective='CAMERA'
            area.spaces.active.shading.color_type='MATERIAL'
stats={'objects':len(scene.objects),'mesh_objects':sum(o.type=='MESH' for o in scene.objects),'triangles':sum(sum(len(p.vertices)-2 for p in o.data.polygons) for o in scene.objects if o.type=='MESH'),'source':'Building_sdc','scope':'core playable village','blend':'miniwow-main-lowpoly.blend'}
(OUT/'model-stats.json').write_text(json.dumps(stats,indent=2),encoding='utf8')
bpy.ops.wm.save_as_mainfile(filepath=str(OUT/'miniwow-main-lowpoly.blend'))
print(json.dumps(stats))
