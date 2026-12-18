"""Build the 3D Peacebloom and use the firewood pickup's sparkle and vertex layout."""
import bpy, math, re, struct
from pathlib import Path
from mathutils import Vector
root=Path(__file__).resolve().parents[2]
out=root/'client/Assets/Models/Miniwow/Props'
bpy.ops.wm.read_factory_settings(use_empty=True)
colors=['387438','80ce34','c5ed49','9544ca','d88aff','ffe6ff','ffad0b','fff278']
mats=[]
for col in colors:
    mat=bpy.data.materials.new(col)
    mat.diffuse_color=tuple((i/255)**2.2 for i in bytes.fromhex(col))+(1,)
    mats.append(mat)
def bud(pos,scale,idx,axis=(0,0,1),detail=1):
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=detail,location=pos)
    obj=bpy.context.object
    obj.scale=scale
    obj.rotation_euler=Vector(axis).to_track_quat('Z','Y').to_euler()
    obj.data.materials.append(mats[idx])
for i in range(9):
    a=i*math.tau/9
    v=Vector((math.cos(a),math.sin(a),.4+.15*(i%3)))
    bud(v*.36,(.185,.085,.42),i%3,v)
for x,y,z,s in [(0,.09,1.34,1),(-.4,-.11,.86,.65),(.4,-.12,.73,.58)]:
    p=Vector((x,y,z))
    bud(p*.49,(.056,.056,p.length*.54),0,p)
    for i in range(5):
        a=i*math.tau/5+.2
        v=Vector((math.cos(a),math.sin(a),.42))
        bud(p+v*.27*s,(.208*s,.105*s,.27*s),4 if i%2 else 5,v,2)
        bud(p+v*.17*s,(.151*s,.08*s,.19*s),3,v)
    bud(p+Vector((0,0,.12*s)),(.165*s,.165*s,.14*s),6,detail=2)
    bud(p+Vector((0,0,.21*s)),(.117*s,.117*s,.08*s),7)
bpy.ops.object.select_all(action='SELECT')
bpy.ops.object.join()
obj=bpy.context.object
obj.name='Peacebloom'
bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
mesh=obj.data
uv=mesh.uv_layers.new(name='Palette')
buf=bytearray()
for f in mesh.polygons:
    u=(mats.index(mesh.materials[f.material_index])+.5)/32
    for l in f.loop_indices: uv.data[l].uv=(u,.5)
    for i in reversed(f.vertices):
        v=mesh.vertices[i].co
        n=f.normal
        buf.extend(struct.pack('<8f',v.x,v.z,v.y,n.x,n.z,n.y,u,.5))
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(root/'art/repaired-buildings/Peacebloom.blend'))
count=len(buf)//32
asset=(out/'Firewood.asset').read_text().replace('Firewood','Peacebloom')
for key,val in [('vertexCount',count),('m_VertexCount',count),('indexCount',count),('m_DataSize',len(buf)),('m_Center','{x: 0, y: 0.85, z: 0}'),('m_Extent','{x: 1, y: 0.95, z: 1}'),('m_IndexBuffer',struct.pack('<%dH'%count,*range(count)).hex()),('_typelessdata',buf.hex())]:
    asset=re.sub(key+': .*',key+': '+str(val),asset)
(out/'Peacebloom.asset').write_text(asset)
for src,dst,guid in [('Firewood.asset','Peacebloom.asset','82f49814ebe64654879e21a6a93c2a2b'),('Firewood.prefab','Peacebloom.prefab','ab965a8875f6415baec32000be0021dc'),('../Repaired/RepairedPalette.asset','BloomPalette.asset','ef44203f2b84490185d12406e661486a'),('../Repaired/RepairedShared.mat','Bloom.mat','1068ecbf036149ca8ed9b1b6bd965ab2')]:
    meta=(out/(src+'.meta')).read_text()
    (out/(dst+'.meta')).write_text(re.sub('guid: [a-f0-9]{32}','guid: '+guid,meta,count=1))
    if dst=='Peacebloom.asset':continue
    data=(out/src).read_text().replace('Firewood','Peacebloom').replace('RepairedPalette','BloomPalette').replace('RepairedShared','Bloom')
    data=data.replace('543209555c9424c4280ab8b3132ef576','82f49814ebe64654879e21a6a93c2a2b').replace('c876a401840bde14586f344904bff215','1068ecbf036149ca8ed9b1b6bd965ab2').replace('246910fa4e474fa4a89835b4fe4a3c20','ef44203f2b84490185d12406e661486a')
    if dst=='BloomPalette.asset':data=re.sub('_typelessdata: .*','_typelessdata: '+''.join(c+'ff' for c in colors)*4,data)
    (out/dst).write_text(data)
print(count//3,'triangles')
