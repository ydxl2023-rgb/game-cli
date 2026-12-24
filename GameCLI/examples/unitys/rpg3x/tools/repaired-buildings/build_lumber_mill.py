"""Blender factory build. Local +X and +Z face the Home camera in Unity."""
import ast, json, math
from pathlib import Path
import bpy, bmesh
from mathutils import Vector

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT/'client/Assets/Models/Miniwow/Repaired'
source = ROOT.parent/'miniwow/tools/blender-main-scene/build_locked_volumes.py'
geometry = next(n for n in ast.parse(source.read_text(encoding='utf8')).body if isinstance(n, ast.ClassDef) and n.name=='Geometry')
exec(compile(ast.Module(body=[geometry], type_ignores=[]),str(source),'exec'))
W,T,C,B,BL,S,SL,CAN,DARK,IRON,GOLD,PINE,LEAF,OCHRE,PURPLE,WATER,FIRE,WHITE=range(18)
palette=json.loads((ROOT/'runs/20261210-repaired-buildings/source-audit.json').read_text())[0]['materials']
bpy.ops.wm.read_factory_settings(use_empty=True)
materials=[]
for entry in palette:
    m=bpy.data.materials.new(entry['name'].split('.')[0])
    m.diffuse_color=entry['color']
    materials.append(m)

def plank(g,a,b,width,depth,mat):
    a,b=Vector(a),Vector(b)
    u=(b-a).normalized()
    v=Vector((0,1,0)) if abs(u.y)<.001 else Vector((1,0,0))
    w=u.cross(v).normalized()
    v=w.cross(u)
    pts=[p+v*i*width/2+w*j*depth/2 for p in (a,b) for i,j in ((-1,-1),(1,-1),(1,1),(-1,1))]
    g.add(pts,[(0,3,2,1),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],mat)

def trunk(g,x,y,z,length,r,tilt=0):
    a=Vector((x,y-length/2,z));b=Vector((x+tilt,y+length/2,z))
    d=(b-a).normalized()
    g.beam(a,b,r,W,10)
    for p,s in ((a,-1),(b,1)):
        g.beam(p,p+d*.026*s,r*.84,C,10)
        g.beam(p+d*.026*s,p+d*.036*s,r*.47,T,10)

def wheel(g,x,y,z,r):
    g.beam((x-.09,y,z),(x+.09,y,z),r,IRON,24)
    for i in range(16):
        a=i*math.pi/8
        pts=[(x+d,y+math.cos(a+b)*r*k,z+math.sin(a+b)*r*k) for d in (-.07,.07)
             for b,k in ((0,.96),(.13,1.19),(.30,.96))]
        g.add(pts,[(0,1,2),(3,4,5),(0,1,4,3),(1,2,5,4),(2,0,3,5)],SL)
    for i,(rad,mat) in enumerate(((.77,S),(.48,DARK),(.31,GOLD),(.18,IRON))):
        g.beam((x+.08+i*.06,y,z),(x+.16+i*.06,y,z),r*rad,mat,12)

def mill(broken):
    g=Geometry()
    # Raised sill, stone shoes, pegged timbers.
    for x in (-2.7,1.0):
        for y in (-2.1,1):
            g.box((x,y,.24),(.8,.8,.48),S)
            g.box((x,y,.49),(.9,.9,.16),SL)
            top=(1.27 if x>0 else 2.18)+(0 if y>0 else .54) if broken else 3.5
            g.box((x,y,(top+.5)/2),(.43,.43,top-.5),T)
            g.box((x,y,.76),(.49,.49,.16),IRON)
            if not broken:
                for z in (2.94,3.4):
                    g.box((x,y,z),(.52,.52,.15),W)
                plank(g,(x,y,2.35),(x,1.75 if y>0 else -2.72,3.04),.23,.22,W)
    for i in range(5 if not broken else 3):
        g.box((-.85,-2.08,.77+i*.44),(3.6,.25,.42),W if i%2 else T)
    for i in range(8):
        g.box((-.85,-2+i*.43,.2),(3.84,.41,.36),T if i%2 else W)
    # Crosscut stack and timber rack.
    for i in range(3):
        trunk(g,-3.91+i*.68,-.05,.35,4.3-i*.23,.35)
    for i in range(2):
        trunk(g,-3.57+i*.68,-.22,1.0,3.87-i*.34,.35,.18 if broken else 0)
    if not broken:
        trunk(g,-3.23,-.2,1.62,3.7,.33)
    for i in range(4 if not broken else 2):
        g.box((-.97,.75,.51+i*.22),(2.76,.69,.2),C if i%2 else T,.08*i if broken else 0)
    if not broken:
        for x in (-2.7,1):
            g.box((x,-.53,3.14),(.42,4.8,.34),W)
        for y in (-2.72,1.69):
            g.box((-.85,y,3.45),(5.48,.33,.36),T)
            for side in (-1,1):
                plank(g,(-.85,y,5.15),(-.85+side*2.8,y,3.35),.31,.32,W)
                plank(g,(-.85+side*1.8,y,3.43),(-.85,y,4.74),.22,.24,T)
            g.box((-.85,y,4.15),(.27,.28,1.54),W)
        # Overlapping courses of slate and oak verge boards.
        for side in (-1,1):
            for j in range(4):
                a=j*.71;b=a+.78;h=.64
                for k in range(5):
                    y=-2.56+k
                    plank(g,(-.85+side*a,y,5.36-a*h-j*.04),(-.85+side*b,y,5.36-b*h-j*.04),.983,.17,BL if (j+2*k)%5==1 else B)
            for y in (-3.1,1.98):
                plank(g,(-.85,y,5.42),(-.85+side*2.98,y,3.34),.18,.26,T)
        g.box((-.85,-.56,5.45),(.34,5.56,.27),W)
        for y in (-3.15,2.04):
            g.box((-.85,y,5.47),(.4,.31,.34),GOLD)
        # Hanging log-end sign with an evergreen silhouette.
        for x in (-1.29,-.41):
            g.beam((x,1.99,3.57),(x,1.99,2.88),.047,IRON)
        for y,r,m in ((2,.83,W),(2.13,.72,C),(2.24,.58,T)):
            g.beam((-.85,y-.12,2.8),(-.85,y+.04,2.8),r,m,12)
        for z,r in ((2.56,.41),(2.83,.31)):
            g.add([(-.85-r,2.3,z),(-.85+r,2.3,z),(-.85,2.3,z+.48)],[(0,2,1)],PINE)
        g.box((-.85,2.31,2.47),(.12,.08,.25),W)
        wheel(g,1.3,-.58,1.78,1.0)
        for y in (-1.56,.35):
            g.box((1.74,y,.59),(.52,.44,1.18),W)
        g.box((1.88,-.59,1.07),(1.26,3.08,.19),T)
        trunk(g,2.09,-.57,1.58,3.93,.39)
    else:
        # Fallen roof bay and displaced braces within the same footprint.
        for k in range(4):
            y=-2.11+k*.84
            plank(g,(-2.72,y,2.48),(.69,y,.88),.81,.21,B if k!=1 else BL)
        for y in (-2.65,.91):
            plank(g,(-2.95,y,2.67),(.99,y,.87),.28,.26,W)
        plank(g,(-1.96,1.45,.24),(1.44,1.45,1.3),.33,.33,T)
        g.box((1.72,-.56,.28),(1.33,3,.45),W,.13)
        wheel(g,1.63,-.6,.91,.75)
        for i in range(3):
            g.box((.31+i*.43,1.99,.12+i*.217),(2.8,.39,.2),T if i==2 else B,.31-i*.36)
        trunk(g,2.4,-1.18,.35,2.1,.35,.39)
    # Cutting block, split wood and stacked boards.
    g.beam((2.79,1.83,0),(2.79,1.83,.66),.62,W,11,.53)
    g.beam((2.79,1.83,.66),(2.79,1.83,.71),.47,C,11)
    g.beam((2.79,1.83,.71),(2.79,1.83,1.03),.22,T,8)
    for i in range(5):
        g.box((3.41,-1.1,.1+i*.18),(.83,3,.17),T if i%2 else C,.1 if broken and i>2 else 0)
    for y in (-2.07,-.16):
        g.box((3.41,y,.46),(.89,.12,.91),IRON)
    return g

bpy.context.preferences.filepaths.save_version=0
for broken in (False,True):
    name='LumberMill'+('Ruined' if broken else 'Intact')
    g=mill(broken)
    mesh=bpy.data.meshes.new(name)
    mesh.from_pydata([(-x,-y,z) for x,y,z in g.v],[],g.f)
    mesh.update()
    for mat in materials:mesh.materials.append(mat)
    for face,index in zip(mesh.polygons,g.m):face.material_index=index
    bm=bmesh.new();bm.from_mesh(mesh);bmesh.ops.recalc_face_normals(bm,faces=bm.faces);bm.to_mesh(mesh);bm.free()
    uv=mesh.uv_layers.new(name='Palette')
    for face in mesh.polygons:
        for i in face.loop_indices:uv.data[i].uv=((face.material_index+.5)/32,.5)
    obj=bpy.data.objects.new(name,mesh)
    bpy.context.scene.collection.objects.link(obj)
    bpy.ops.object.select_all(action='DESELECT')
    obj.select_set(True)
    bpy.context.view_layer.objects.active=obj
    bpy.ops.export_scene.fbx(filepath=str(OUT/(name+'.fbx')),use_selection=True,object_types={'MESH'},
        axis_forward='-Z',axis_up='Y',global_scale=1,apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',
        bake_space_transform=True,use_mesh_modifiers=True,mesh_smooth_type='FACE',add_leaf_bones=False,bake_anim=False,path_mode='STRIP')
    if broken:obj.location.x=11
bpy.ops.wm.save_as_mainfile(filepath=str(ROOT/'art/repaired-buildings/LumberMill.blend'))

