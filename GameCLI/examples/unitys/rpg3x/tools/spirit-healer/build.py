"""Run in Blender background mode. Local front is -Y, height is Z."""
import bpy, bmesh
from pathlib import Path
from math import pi, cos, sin
from mathutils import Vector

root = Path(__file__).resolve().parents[2]
art = root / 'art/spirit-healer'
assets = root / 'client/Assets/Data/Heros/SpiritHealer'
for folder in (art, assets):
    folder.mkdir(parents=True, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
scene = bpy.context.scene
verts, faces, colors, groups = [], [], [], []
bone = 'Float'
ink, deep, blue, ice, snow, gold = '102644','155684','399eda','87deff','e7fcff','ffdc83'

def vertex(x,y,z):
    verts.append((x,y,z))
    groups.append(bone)
    return len(verts)-1

def face(indices, color):
    faces.append(indices)
    colors.append(color)

def join(a,b,color):
    for i in range(len(a)):
        face([a[i-1],a[i],b[i],b[i-1]],color)

def lathe(rows, shades, n=12):
    for k,(z,x,y,w,d) in enumerate(rows):
        ring=[vertex(x+w*sin(2*pi*j/n), y-d*cos(2*pi*j/n), z) for j in range(n)]
        if k:
            join(last,ring,shades[k-1])
        else:
            face(ring,shades[0])
        last=ring
    face(last,shades[-1])

def gem(x,y,z,w,d,h,color):
    lathe([(z-h,x,y,.002,.002),(z,x,y,w,d),(z+h,x,y,.002,.002)],[color,color],6)

# Swept robes, a fitted cuirass and a band of pale metal.
lathe([(.23,0,.19,.025,.02),(.48,0,.09,.14,.12),(.81,0,0,.215,.16),
       (.91,0,0,.19,.15),(.97,0,0,.195,.16),(1.16,0,0,.27,.19),
       (1.24,0,0,.19,.14)],[blue,deep,blue,gold,ice,blue])
for s in (-1,1):
    lathe([(.17,s*.27,.17,.009,.01),(.49,s*.195,.07,.077,.096),
           (.78,s*.14,0,.102,.155),(.90,s*.12,0,.082,.143)],[ice,blue,ice],7)
    lathe([(.56,s*.39,-.11,.008,.01),(.79,s*.33,-.08,.09,.12),
           (.95,s*.29,-.05,.076,.084),(1.12,s*.238,0,.103,.13),
           (1.17,s*.20,0,.055,.08)],[ice,blue,deep,ice],8)
    gem(s*.315,-.155,.735,.047,.044,.11,snow)
    gem(s*.235,-.045,1.133,.135,.161,.112,ice)
    gem(s*.235,-.203,1.128,.048,.028,.055,gold)
gem(0,-.18,.73,.114,.04,.23,ice)
gem(0,-.219,.785,.055,.021,.118,blue)
gem(0,-.195,1.105,.128,.045,.142,deep)
gem(0,-.236,1.105,.084,.032,.109,gold)
gem(0,-.261,1.112,.056,.033,.081,snow)

# Continuous hood shell. The pale piping wraps a recessed, dark face.
def oval(z,y,w,h,bend):
    ring=[]
    for j in range(20):
        t=j*pi/10
        ring.append(vertex(w*sin(t)*(1-.15*cos(t)),y+bend*cos(t),z+h*cos(t)))
    return ring

last=oval(1.51,.339,.086,.105,0)
face(last,blue)
for z,y,w,h,bend,c in [
    (1.52,.255,.29,.308,.035,blue),(1.53,.09,.367,.437,.055,ice),
    (1.53,-.126,.379,.46,.034,ice),(1.495,-.305,.33,.364,-.028,ice),
    (1.49,-.339,.286,.322,-.024,snow),(1.485,-.338,.251,.28,-.02,deep),
    (1.485,-.316,.221,.25,-.02,ink),(1.485,-.284,.14,.17,0,'09203c')]:
    ring=oval(z,y,w,h,bend)
    join(last,ring,c)
    last=ring
face(last,'09203c')
for s in (-1,1):
    gem(.094*s,-.333,1.486,.052,.024,.068,'87faff')
    gem(.094*s,-.352,1.5,.024,.014,.041,snow)
gem(0,-.363,1.81,.064,.035,.092,gold)
gem(0,-.394,1.812,.032,.015,.055,blue)

# Layered pinions with individual ridges and pointed tips.
for sign,name in [(-1,'Left'),(1,'Right')]:
    bone=name
    def plume(x,z,tx,tz,w,y,tint):
        u=Vector((tx-x,tz-z)).normalized()
        for j,(t,r,bow) in enumerate([(0,.23,0),(.24,.95,.02),(.54,1,.055),(.79,.57,.033),(1,.015,0)]):
            cx=x+(tx-x)*t-u.y*bow
            cz=z+(tz-z)*t+u.x*bow
            ring=[]
            for a,b in [(1,0),(0,-.68),(-1,0),(0,.68)]:
                ring.append(vertex(sign*(cx-u.y*w*r*a),y+b*w*r+.085*t,cz+u.x*w*r*a))
            if j:
                join(prev,ring,tint if j<4 else snow)
            else:
                face(ring,blue)
            prev=ring
        face(prev,snow)
    plume(.18,1.02,.69,1.575,.126,.115,ice)
    for j in range(5):
        plume(.574-.056*j,1.50-.087*j,1.02-.117*j,.25+.115*j,
              .139-.009*j,.14-.044*j,('a7eaff',ice)[j%2])
    for j in range(4):
        plume(.534-.073*j,1.52-.092*j,.878-.137*j,.858+.048*j,
              .12-.011*j,-.013-.024*j,(snow,ice)[j%2])

mesh=bpy.data.meshes.new('Mantle')
mesh.from_pydata(verts,[],faces)
col=mesh.color_attributes.new(name='Color',type='BYTE_COLOR',domain='CORNER')
for p,c in zip(mesh.polygons,colors):
    for idx in p.loop_indices:
        col.data[idx].color_srgb=tuple(bytes.fromhex(c)[j]/255 for j in range(3))+(1,)
bm=bmesh.new()
bm.from_mesh(mesh)
bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
bm.to_mesh(mesh)
bm.free()
body=bpy.data.objects.new('Spirit',mesh)
scene.collection.objects.link(body)
mat=bpy.data.materials.new('Frost')
mat.use_nodes=True
nodes=mat.node_tree.nodes
vc=nodes.new('ShaderNodeVertexColor')
vc.layer_name='Color'
mat.node_tree.links.new(vc.outputs[0],nodes.get('Principled BSDF').inputs['Base Color'])
mesh.materials.append(mat)
arm=bpy.data.armatures.new('SpiritRig')
rig=bpy.data.objects.new('SpiritRig',arm)
scene.collection.objects.link(rig)
bpy.context.view_layer.objects.active=rig
bpy.ops.object.mode_set(mode='EDIT')
for name,x in [('Float',0),('Left',-.208),('Right',.208)]:
    b=arm.edit_bones.new(name)
    b.head=(x,.09,1.11)
    b.tail=(x,.09,1.4)
    if x:
        b.parent=arm.edit_bones['Float']
    body.vertex_groups.new(name=name).add([j for j,g in enumerate(groups) if g==name],1,'REPLACE')
bpy.ops.object.mode_set(mode='OBJECT')
body.parent=rig
body.modifiers.new('Wings','ARMATURE').object=rig
scene.render.fps=30
scene.frame_start=1
scene.frame_end=91
for frame in range(1,92,3):
    t=(frame-1)*pi/45
    f=rig.pose.bones['Float']
    f.location.y=.072*sin(t)
    f.keyframe_insert('location',frame=frame)
    for name,s in [('Left',-1),('Right',1)]:
        wing=rig.pose.bones[name]
        wing.rotation_mode='XYZ'
        wing.rotation_euler=(0,s*(.14+.165*sin(t+.5)),s*.154*cos(t))
        wing.keyframe_insert('rotation_euler',frame=frame)
rig.animation_data.action.name='Idle'
scene.frame_set(1)
for screen in bpy.data.screens:
    for area in screen.areas:
        if area.type=='VIEW_3D':
            v=area.spaces.active
            v.shading.color_type='VERTEX'
            v.overlay.show_overlays=False
            v.region_3d.view_location=(0,0,1)
            v.region_3d.view_distance=3.6
            v.region_3d.view_rotation=Vector((.2,-1,.22)).to_track_quat('Z','Y')
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(art/'SpiritHealer.blend'))
bpy.ops.export_scene.fbx(filepath=str(assets/'SpiritHealer.fbx'),object_types={'ARMATURE','MESH'},
    axis_forward='-Z',axis_up='Y',apply_scale_options='FBX_SCALE_ALL',add_leaf_bones=False,
    bake_anim_use_all_actions=False,bake_anim_use_nla_strips=False,colors_type='SRGB',bake_anim_simplify_factor=.1)
