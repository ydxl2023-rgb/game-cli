"""Village courier mount. Run with Blender in background mode from the product root."""
from pathlib import Path
from math import sin, cos, tau
import bpy, bmesh
from mathutils import Vector

root = Path(__file__).resolve().parents[2]
out = root / 'client/Assets/Models/Miniwow/Repaired'
bpy.ops.wm.read_factory_settings(use_empty=True)
colors = '553522 845935 a87e50 3c618e 5584b3 796f79 9b8e86 b5976f 29221f 48454d e7af42 3c5552 4b6145 767345 5d4d6c 426569 f98935 d0c7aa a44235'.split()
materials = []
for rgb in colors:
    m = bpy.data.materials.new(rgb)
    m.diffuse_color = [pow(c/255,2.2) for c in bytes.fromhex(rgb)]+[1]
    materials.append(m)
brown, tan, honey, navy, blue, grey, stone, beige, black, slate, gold = range(11)
amber, cream, red = 16,17,18
parts = []

def start(pivot):
    global vertices, faces, shades, center
    vertices, faces, shades, center = [], [], [], Vector(pivot)

def form(color, rings):
    strips = []
    for ring in rings:
        strip = []
        for point in ring:
            strip.append(len(vertices))
            x,y,z = Vector(point)-center
            vertices.append((-x,-y,z))
        strips.append(strip)
    polys = [strips[0],strips[-1]]
    for a,b in zip(strips,strips[1:]):
        for i in range(len(a)):
            polys.append([a[i-1],b[i-1],b[i],a[i]])
    faces.extend(polys)
    shades.extend([color]*len(polys))

def oval(c,p,r,n=8):
    x,y,z = p
    w,d,h = r
    form(c,[[(x+w*u*cos(tau*i/n),y+d*u*sin(tau*i/n),z+h*v) for i in range(n)]
            for u,v in ((.35,-.94),(.86,-.55),(1,0),(.84,.6),(.34,.95))])

def feather(c,a,b,width,depth):
    axis = Vector(b)-Vector(a)
    cross = Vector((-axis.y,axis.x,0)).normalized()
    normal = axis.normalized().cross(cross)
    form(c,[[Vector(a)+axis*t+k*(cross*w*width+normal*h*depth)
             for w,h in ((1,0),(0,1),(-1,0),(0,-1))] for t,k in ((0,.54),(.43,1),(.84,.62),(1,.05))])

def finish(name):
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(vertices,[],faces)
    for m in materials:
        mesh.materials.append(m)
    for poly,c in zip(mesh.polygons,shades):
        poly.material_index=c
    bm=bmesh.new()
    bm.from_mesh(mesh)
    bmesh.ops.recalc_face_normals(bm,faces=bm.faces)
    bm.to_mesh(mesh)
    bm.free()
    uv=mesh.uv_layers.new(name='Palette')
    for f in mesh.polygons:
        for i in f.loop_indices:
            uv.data[i].uv=((f.material_index+.5)/32,.5)
    obj=bpy.data.objects.new(name,mesh)
    obj.location=(-center.x,-center.y,center.z)
    bpy.context.scene.collection.objects.link(obj)
    parts.append(obj)
    print(name,len(mesh.polygons))

start((0,0,0))
oval(tan,(0,-.12,.63),(.42,.85,.41),10)
oval(honey,(0,-.61,.64),(.42,.45,.38))
oval(beige,(0,.39,.79),(.47,.43,.52))
oval(cream,(0,.5,1.04),(.42,.42,.46))
oval(cream,(0,.63,1.35),(.37,.39,.34),10)
# Golden hooked beak and split lower mandible.
feather(amber,(0,.82,1.25),(0,1.23,1.19),.19,.09)
feather(gold,(0,.83,1.37),(0,1.28,1.3),.23,.145)
feather(gold,(0,1.15,1.38),(0,1.27,1.13),.108,.067)
for side in (-1,1):
    s=side
    oval(black,(s*.244,.894,1.411),(.083,.055,.086),6)
    oval(gold,(s*.248,.936,1.418),(.044,.028,.044),5)
    feather(cream,(s*.115,.99,1.44),(s*.396,.67,1.57),.086,.08)
    feather(beige,(s*.20,.52,1.49),(s*.38,.17,1.83),.108,.085)
    feather(cream,(s*.18,.52,1.5),(s*.325,.21,1.82),.094,.087)
    for i in range(3):
        feather(cream,(s*.26,.69-i*.12,1.34),(s*(.44-i*.015),.41-i*.175,1.04-i*.045),.135,.085)
        feather(cream,(s*.29,.54-i*.16,1.08),(s*.40,.45-i*.16,.64),.13,.092)
    oval(honey,(s*.29,-.63,.48),(.195,.285,.313))
    oval(tan,(s*.29,-.7,.226),(.126,.128,.189))
    oval(beige,(s*.29,-.56,.102),(.139,.223,.1))
    oval(gold,(s*.255,.46,.337),(.096,.109,.252))
    oval(brown,(s*.255,.46,.433),(.13,.138,.107))
    oval(gold,(s*.255,.54,.12),(.144,.178,.107))
    for i in (-1,0,1):
        feather(black,(s*.255+i*.07,.59,.14),(s*.255+i*.106,.8-abs(i)*.04,.024),.049,.054)
    feather(tan,(0,-.79,.65),(s*.16,-1.33,.51),.088,.076)
    feather(brown,(s*.11,-1.18,.52),(s*.235,-1.67,.67),.119,.07)
# Royal blue blanket, leather saddle, breast clasp.
oval(gold,(0,-.215,.82),(.452,.46,.239))
oval(navy,(0,-.215,.854),(.46,.45,.225))
oval(brown,(0,-.215,1.02),(.315,.354,.106))
oval(tan,(0,-.511,1.069),(.293,.097,.133))
oval(navy,(0,.813,.846),(.191,.094,.179))
oval(gold,(0,.888,.853),(.13,.063,.121))
oval(blue,(0,.94,.86),(.072,.04,.077))
finish('Gryphon')
for s,name in ((-1,'WingA'),(1,'WingB')):
    start((s*.32,.16,.905))
    feather(brown,(s*.29,.18,.916),(s*1.53,.18,1.075),.34,.12)
    for i in range(8):
        t=i/7
        base=(s*(.45+.62*t),.055+.228*t,.94+.094*t)
        end=(s*(.83+1.29*t),-.998+.98*t*t,.82+.36*t)
        feather(brown if i%2 else tan,base,end,.18,.064)
        feather(honey if i%2 else beige,(base[0],base[1],base[2]+.037),Vector(base).lerp(Vector(end),.677)+Vector((0,0,.044)),.146,.073)
    feather(cream,(s*.28,.23,.99),(s*1.35,.3,1.127),.214,.133)
    for i in range(4):
        feather(cream,(s*(.28+i*.17),.24,1.09),(s*(.49+i*.235),-.37+i*.071,1.015),.14,.079)
    finish(name)
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(root/'art/repaired-buildings/CourierGryphon.blend'))
for obj in parts:
    obj.data.materials.clear()
    obj.data.materials.append(materials[0])
bpy.ops.export_scene.fbx(filepath=str(out/'CourierGryphon.fbx'),object_types={'MESH'},axis_forward='-Z',axis_up='Y',
    apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',bake_space_transform=True,
    mesh_smooth_type='FACE',add_leaf_bones=False,bake_anim=False,path_mode='STRIP')
