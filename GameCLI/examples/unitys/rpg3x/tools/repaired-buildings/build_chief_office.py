"""Build the chief's office. Run in Blender background with factory settings."""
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
palette.append(dict(name='Window',color=[.85,.48,.1,1]))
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

glass=19
box,beam=g.box,g.beam

def taper(x,y,z,w,d,upperW,upperD,h,m):
    g.add([(x+i*a/2,y+j*b/2,c) for a,b,c in [(w,d,z),(upperW,upperD,z+h)] for i,j in [(-1,-1),(1,-1),(1,1),(-1,1)]],
          [(0,3,2,1),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],m)

# Low stone plinth, plaster infill and dark oak frame
box((0,0,.16),(4.85,4.1,.32),stone)
taper(0,0,.32,4.86,4.12,4.62,3.9,.16,sand)
box((0,0,1.51),(4.44,3.72,2.1),paper)
for z in (.57,2.41):
    box((0,0,z),(4.7,3.96,.19),wood)
for x in (-2.22,2.22):
    for y in (-1.86,0,1.86):
        box((x,y,1.55),(.225,.225,2.15),oak)
        box((x,y,.72),(.28,.28,.31),wood)
        for sign in (-1,1):
            if abs(y+sign*.48)<2:beam((x,y,1.88),(x,y+sign*.54,2.39),.095,wood,4)
for x in (-1.18,.42):
    box((x,1.89,1.49),(.18,.21,2.14),wood)
    box((x,1.94,.72),(.25,.26,.35),edge)
# Arched double doors, studs and paired brass pulls
cx=-.38
for r,y,m in [(.72,1.90,oak),(.61,1.969,dark)]:
    edgepoints=[(cx-r,.46),(cx+r,.46)]+[(cx+r*math.cos(i*math.pi/10),1.60+r*math.sin(i*math.pi/10)) for i in range(11)]
    polygon(g,edgepoints,y,.13,m)
for i in range(6):
    x=(i-2.5)*.185
    top=1.58+math.sqrt(.55**2-x*x)
    box((cx+x,2.045,(top+.46)/2),(.173,.068,top-.46),oak if i%2==0 else edge)
for s in (-1,1):
    for z in (.75,1.63):
        box((cx+s*.382,2.09,z),(.36,.065,.071),iron)
        beam((cx+s*.30,2.1,z),(cx+s*.30,2.14,z),.034,gold,6)
    beam((cx+s*.115,2.085,1.2),(cx+s*.115,2.19,1.2),.07,gold,8)
for i in range(3):
    box((cx,2.16+i*.24,.075+(2-i)*.075),(1.96+i*.18,.62,(3-i)*.15),sand if i!=1 else stone)

# Mullioned windows on four sides
def window(x,y,z,w,front):
    nx,ny=(0,1 if y>0 else -1) if front else (1 if x>0 else -1,0)
    def part(offset,up,width,height,depth,s,m):
        box((x+nx*s+abs(ny)*offset,y+ny*s+abs(nx)*offset,z+up),
            (width,depth,height) if front else (depth,width,height),m)
    part(0,0,w+.2,1.03,.095,.04,wood)
    part(0,0,w,.84,.09,.104,glass)
    part(0,.06,w,.067,.092,.16,oak)
    part(0,0,.07,.94,.095,.164,wood)
    part(0,-.54,w+.35,.117,.34,.108,edge)
    part(0,.56,w+.27,.12,.23,.088,oak)
for side in [-1,1]:
    for offset in [-.94,.94]:window(side*2.22,offset,1.52,.83,False)
    window(side*1.06,-1.86,1.52,.97,True)
window(1.32,1.86,1.48,.93,True)
# Door canopy, mail plaque and wax seal
for x in [cx-.82,cx+.82]:
    beam((x,1.91,1.92),(x,2.52,2.32),.079,oak,4)
taper(cx,2.18,2.29,2.46,.96,1.99,.47,.39,blue)
box((cx,2.18,2.29),(2.46,.99,.119),edge)
box((cx,2.68,2.38),(1.16,.14,.66),wood)
box((cx,2.766,2.38),(1.04,.05,.54),gold)
box((cx,2.805,2.38),(.94,.055,.46),paper)
for s in (-1,1):beam((cx+.469*s,2.84,2.61),(cx,2.84,2.325),.036,wood,4)
beam((cx,2.847,2.34),(cx,2.908,2.34),.105,red,8)
# Courses of slate with staggered seams and hip caps
box((0,0,2.55),(5.38,4.51,.21),wood)
for k in range(4):
    w=5.65-k*.91
    d=4.81-k*.91
    z=2.64+k*.335
    taper(0,0,z-.06,w,d,w,d,.11,blue)
    taper(0,0,z+.05,w,d,w-1.03,d-1.03,.38,light if k in (1,3) else blue)
    for s in (-1,1):
        for t in (-1,1):
            beam((s*w/2,t*d/2,z+.05),(s*(w-1.04)/2,t*(d-1.04)/2,z+.433),.082,iron,5)
        for j in range(-2+k//2,3-k//2):
            v=j*.786+(.19 if k%2 else -.12)
            if abs(v)<w/2-.57:beam((v,s*d/2,z+.05),(v,s*(d-1.0)/2,z+.42),.022,blue,4)
            if abs(v)<d/2-.57:beam((s*w/2,v,z+.05),(s*(w-1.0)/2,v,z+.42),.022,blue,4)
# Clock cupola, gold finial and swallowtail village standard
box((0,0,3.94),(2.09,1.29,.16),wood)
box((0,0,4.47),(1.35,1.16,1.05),oak)
for s in (-1,1):
    for t in (-1,1):box((s*.61,t*.54,4.49),(.13,.15,1.13),wood)
    for z in (4.23,4.51,4.79):box((s*.69,0,z),(.09,.74,.135),dark)
for y,r,m in [(.60,.545,wood),(.67,.493,gold),(.72,.405,paper)]:
    beam((0,y,4.49),(0,y+.086,4.49),r,m,12)
for i in range(4):
    a=i*math.pi/2
    beam((.31*math.cos(a),.81,4.49+.31*math.sin(a)),(.31*math.cos(a),.84,4.49+.31*math.sin(a)),.034,wood,4)
for x,h in [(-.19,.13),(.13,.26)]:beam((0,.837,4.49),(x,.837,4.49+h),.04,iron,5)
beam((0,.83,4.49),(0,.88,4.49),.059,red,8)
box((0,0,5.05),(1.82,1.66,.121),edge)
taper(0,0,5.09,1.98,1.82,.42,.39,.74,blue)
taper(0,0,5.44,1.36,1.25,.25,.23,.54,light)
beam((0,0,5.91),(0,0,6.95),.051,gold,8)
g.ball((0,0,6.93),(.103,.103,.103),gold,4,8)
polygon(g,[(0,6.83),(1.28,6.68),(.97,6.43),(1.22,6.16),(0,6.24)],0,.064,red)
polygon(g,[(.48,6.71),(.68,6.51),(.48,6.31),(.28,6.51)],.04,.044,gold)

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
body=make('ChiefOffice',g,Vector((0,0,0)))

bpy.context.view_layer.objects.active=body
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(root/'art/repaired-buildings/ChiefOffice.blend'))
for obj in [body]:
    obj.data.materials.clear()
    obj.data.materials.append(mats[0])
    for f in obj.data.polygons:f.material_index=0
bpy.ops.export_scene.fbx(filepath=str(out/'ChiefOffice.fbx'),object_types={'MESH'},axis_forward='-Z',axis_up='Y',
    global_scale=1,apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',bake_space_transform=True,
    use_mesh_modifiers=True,mesh_smooth_type='FACE',add_leaf_bones=False,bake_anim=False,path_mode='STRIP')
