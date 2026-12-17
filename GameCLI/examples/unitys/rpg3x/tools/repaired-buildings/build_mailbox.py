"""Build a two-part village postbox. Run in Blender background with factory settings."""
import ast, math, json
from pathlib import Path
import bpy, bmesh
from mathutils import Vector

root = Path(__file__).resolve().parents[2]
out = root/'client/Assets/Models/Miniwow/Repaired'
lib = root.parent/'miniwow/tools/blender-main-scene/build_locked_volumes.py'
geom = next(n for n in ast.parse(lib.read_text(encoding='utf8')).body if isinstance(n, ast.ClassDef) and n.name=='Geometry')
exec(compile(ast.Module(body=[geom],type_ignores=[]),str(lib),'exec'))
bpy.ops.wm.read_factory_settings(use_empty=True)
palette = json.loads((root/'runs/20261210-repaired-buildings/source-audit.json').read_text())[0]['materials']
palette.append(dict(name='BannerRed',color=[.37,.055,.035,1]))
mats=[]
for color in palette:
    mat=bpy.data.materials.new(color['name'].split('.')[0])
    mat.diffuse_color=color['color']
    mats.append(mat)
wood,oak,edge,blue,light,stone,sand,leather,dark,iron,gold=range(11)
paper,red=17,18
g=Geometry()

def polygon(g, xz, y, depth, material):
    n=len(xz)
    pts=[(x,t,z) for t in (y-depth/2,y+depth/2) for x,z in xz]
    faces=[tuple(range(n)),tuple(range(n,2*n))]
    faces += [(i,(i+1)%n,(i+1)%n+n,i+n) for i in range(n)]
    g.add(pts,faces,material)

def arch(radius,bottom):
    return [(-radius,bottom),(radius,bottom)]+[(radius*math.cos(i*math.pi/10),1.55+radius*math.sin(i*math.pi/10)) for i in range(11)]

# Octagonal stone foot, mortised oak upright and bronze ferrules.
for z,r,h,m,top in [(0,.48,.13,stone,.48),(.13,.47,.10,sand,.39),(.23,.30,.1,iron,.30),
                    (.33,.275,.56,oak,.235),(.34,.279,.045,gold,.279),(.83,.27,.1,wood,.29)]:
    g.beam((0,0,z),(0,0,z+h),r,m,8,top)
for s in [-1,1]:
    g.beam((0,0,.51),(.48*s,0,.96),.098,wood,4)
g.box((0,0,.965),(1.28,1.18,.13),wood)
g.box((0,0,1.048),(1.19,1.09,.065),edge)
# Rolled blue roof and inset oxblood front panel.
polygon(g,arch(.53,1.07),0,1.0,blue)
for y in [-.51,.51]:
    polygon(g,arch(.575,1.063),y,.096,iron)
    polygon(g,arch(.548,1.083),y*1.085,.048,gold)
    polygon(g,arch(.497,1.125),y*1.145,.045,red)
for i in range(10):
    a,b=[j*math.pi/10 for j in (i,i+1)]
    polygon(g,[(r*math.cos(t),1.55+r*math.sin(t)) for r,t in ((.53,a),(.567,a),(.567,b),(.53,b))],0,.94,light if i%3==1 else blue)
for s in [-1,1]:
    g.box((s*.539,0,1.304),(.038,.93,.42),oak)
    g.box((s*.557,0,1.50),(.052,.93,.055),edge)
    for y in [-.34,.34]:
        g.box((s*.57,y,1.31),(.038,.086,.46),iron)
        g.beam((s*.585,y,1.28),(s*.62,y,1.28),.042,gold,8)
# Brass rain hood, dark letter slot and readable ivory envelope with a wax seal.
g.box((0,.62,1.766),(.74,.066,.172),gold)
g.box((0,.656,1.758),(.64,.025,.094),dark)
g.box((0,.674,1.851),(.81,.17,.049),edge)
g.box((0,.736,1.866),(.78,.057,.04),gold)
g.box((0,.622,1.395),(.83,.044,.468),wood)
g.box((0,.653,1.395),(.772,.045,.416),paper)
for s in [-1,1]:
    g.beam((s*.366,.68,1.20),(0,.68,1.45),.016,leather,4)
    g.beam((s*.39,.685,1.60),(0,.685,1.36),.027,wood,4)
polygon(g,[(-.38,1.603),(.38,1.603),(0,1.385)],.689,.018,paper)
g.beam((0,.69,1.393),(0,.74,1.393),.082,red,8)
g.beam((0,.742,1.393),(0,.752,1.393),.035,gold,4)
for x in [-.33,.33]:
    g.box((x,-.62,1.18),(.155,.042,.14),iron)
    g.beam((x,-.63,1.18),(x,-.66,1.18),.043,gold,8)
g.box((0,-.622,1.65),(.19,.062,.32),wood)
g.beam((0,-.64,1.57),(0,-.72,1.57),.073,gold,8)
pivot=Vector((.627,.06,1.425))
g.beam((.53,.06,1.425),pivot,.146,iron,10)
flag=Geometry()
flag.box((0,0,.49),(.078,.084,1.035),gold)
flag.beam((-.05,0,0),(.074,0,0),.104,gold,10)
flag.beam((.074,0,0),(.092,0,0),.057,wood,8)
flag.ball((0,0,1.04),(.071,.071,.071),gold,4,8)
polygon(flag,[(0,.99),(.50,.99),(.39,.82),(.50,.66),(0,.66)],0,.077,red)
polygon(flag,[(.22,.94),(.32,.83),(.22,.72),(.12,.83)],.045,.025,gold)

# Bake all faces to the same Home palette strip; retain editable colour slots in the source.
def make(name, geo, origin):
    mesh=bpy.data.meshes.new(name)
    mesh.from_pydata([(-x,-y,z) for x,y,z in geo.v],[],geo.f)
    for mat in mats:mesh.materials.append(mat)
    for f,m in zip(mesh.polygons,geo.m): f.material_index=m
    bm=bmesh.new();bm.from_mesh(mesh);bmesh.ops.recalc_face_normals(bm,faces=bm.faces)
    assert all(e.is_manifold for e in bm.edges)
    bm.to_mesh(mesh);bm.free()
    uv=mesh.uv_layers.new(name='Palette')
    for f in mesh.polygons:
        for i in f.loop_indices:uv.data[i].uv=((f.material_index+.5)/32,.5)
    obj=bpy.data.objects.new(name,mesh)
    obj.location=(-origin.x,-origin.y,origin.z)
    bpy.context.scene.collection.objects.link(obj)
    print(name,'triangles',sum(len(f.vertices)-2 for f in mesh.polygons))
    return obj
body=make('Mailbox',g,Vector((0,0,0)))
arm=make('MailFlag',flag,pivot)
bpy.context.view_layer.objects.active=body
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(root/'art/repaired-buildings/VillageMailbox.blend'))
for obj in [body,arm]:
    obj.data.materials.clear()
    obj.data.materials.append(mats[0])
    for f in obj.data.polygons:f.material_index=0
bpy.ops.export_scene.fbx(filepath=str(out/'VillageMailbox.fbx'),object_types={'MESH'},axis_forward='-Z',axis_up='Y',
    global_scale=1,apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',bake_space_transform=True,
    use_mesh_modifiers=True,mesh_smooth_type='FACE',add_leaf_bones=False,bake_anim=False,path_mode='STRIP')
