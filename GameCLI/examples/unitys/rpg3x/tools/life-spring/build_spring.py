"""Build the Home spring. Run with Blender --background --factory-startup --python."""
import bpy, math
from pathlib import Path
from math import pi, sin, cos
from mathutils import Vector
root = Path(__file__).resolve().parents[2]
bpy.ops.wm.read_factory_settings(use_empty=True)
verts, faces, shades, uv = [], [], [], []
stone = ['788594','a6b3b3','d2cdb4','b2bbc0']
gold = ['8c522a','db963b','ffe19b']
jade = ['046879','00bcba','67ffe4','c3fff5']
def pt(a,r,z):
    return Vector((r*cos(a), r*sin(a), z))
def face(points,c,mode=0,t=0):
    faces.append(tuple(range(len(verts),len(verts)+len(points))))
    verts.extend(points)
    shades.extend([tuple(int(c[i:i+2],16)/255 for i in [0,2,4])+(1,)]*len(points))
    uv.extend([(mode,t)]*len(points))
def band(profile,n,colors,mode=0,gap=0):
    for i in range(n):
        a,b=2*pi*i/n+gap,2*pi*(i+1)/n-gap
        for j,((r,z),(s,h)) in enumerate(zip(profile,profile[1:])):
            color=colors[j%len(colors)]
            if isinstance(color,list):color=color[i%len(color)]
            points=[pt(a,r,z),pt(b,r,z),pt(b,s,h),pt(a,s,h)]
            if s==0:points.pop()
            face(points,color,mode)
        if gap:
            for angle,rev in [(a,False),(b,True)]:
                points=[pt(angle,r,z) for r,z in profile]
                face(points[::-1] if rev else points,stone[0])
import sys
broken = '--ruined' in sys.argv
if broken:
    # Retain the original footprint. Broken coping surrounds a dry, silted basin.
    band([(2.05,-.08),(2.05,.13),(1.88,.27),(1.85,.4),(1.54,.4),(0,.31)],12,
         [stone[0],stone[1],'506074','908775',['6d574a','735c4b','786050']])
    def shard(center,radius,height,colors,turn=0):
        base=[center+pt(turn+j*pi/3,radius*(1 if j%2 else .82),0) for j in range(6)]
        rim=[v+(center-v)*.22+Vector((0,0,height*(.68+.14*(j%3)))) for j,v in enumerate(base)]
        for j in range(6):
            face([base[j-1],base[j],rim[j],rim[j-1]],colors[j%2])
            face([rim[j-1],rim[j],center+Vector((0,0,height))],colors[2])
    for i in range(12):
        a=i*pi/6
        if i in (1,2,6,9):
            shard(pt(a+.22,1.57,.32),.28,.22,stone,a)
            continue
        left,right=a+.015,a+pi/6-.015
        edges=[]
        for angle,h in [(left,.72-.12*(i%3)),(right,.73-.1*((i+1)%3))]:
            edges.append([pt(angle,r,z) for r,z in [(1.86,.32),(1.93,h-.08),(1.84,h),(1.5,h),(1.47,.34)]])
        for j in range(4):
            face([edges[0][j],edges[1][j],edges[1][j+1],edges[0][j+1]],stone[[0,1,2,0][j]])
        for edge in edges:face(edge,stone[0])
    shard(Vector((0,0,.3)),.72,.45,stone)
    for i in range(14):
        a=i*2.4
        shard(pt(a,.78+.21*(i%3),.33),.14+.08*(i%3),.14+.12*(i%4),stone,a)
    for i in range(3):
        a=i*2.18
        c=pt(a,.27,.6)
        for j in range(4):
            face([c+pt(a+j*pi/2,.22,0),c+pt(a+(j+1)*pi/2,.22,0),c+pt(a,.31,.61-.15*i)],['285466','49737d','61938f','376069'][j])
else:
    # Hexagonal plinth and individually cut limestone coping.
    band([(2.05,-.08),(2.05,.13),(1.88,.27),(1.85,.51),(1.54,.52),(0,.52)],12,[stone[0],stone[1],'506074',stone[2],jade[0]])
    band([(1.88,.25),(1.89,.33),(1.84,.37)],12,gold[1:])
    band([(1.85,.44),(1.93,.51),(1.93,.70),(1.84,.78),(1.53,.78),(1.47,.68),(1.47,.42)],12,[stone[0],stone[1],stone[2],[stone[2],stone[3],stone[2]],stone[1],stone[0]],gap=.009)
    band([(1.52,.63),(1.36,.63),(.89,.63),(0,.63)],36,['36d9bc','12aead','098aa6'],1)
    band([(.65,.60),(.65,.72),(.46,.86),(.30,1.54),(.52,1.64),(.52,1.75),(.43,1.80),(0,1.80)],8,[stone[0],gold[1],stone[1],stone[0],gold[1],gold[2],jade[1]])
    # Fluted bronze petals framing a levitating crystal.
    for i in range(6):
        a=pi*i/3
        bottom=pt(a,.46,.86)
        l,r=pt(a-.25,.72,1.32),pt(a+.25,.72,1.32)
        top=pt(a,.92,2.01)
        ridge=pt(a,.86,1.42)
        for p,q,c in [(bottom,r,0),(r,top,1),(top,l,2),(l,bottom,1)]:face([p,q,ridge],gold[c])
        face([bottom,l,top,r],gold[0])
        # Six animated arcing water ribbons.
        rings=[]
        for j in range(13):
            t=j/12
            origin=pt(a+pi/6,.43+.86*t,1.72+.68*t-1.80*t*t)
            across=pt(a+pi/6+pi/2,1,0)
            tangent=pt(a+pi/6,.86,.68-3.60*t).normalized()
            normal=across.cross(tangent)
            rings.append([origin+.083*(across*cos(v*pi/2)+normal*sin(v*pi/2)) for v in range(4)])
            if j:
                for v in range(4):
                    face([rings[-2][v-1],rings[-2][v],rings[-1][v],rings[-1][v-1]],['54fedd','1bc8d0','a1fff1','12b6cb'][v],2,t)
        # Accents at the rim.
        bandAngle=a+pi/12
        for z,radius,rad,c in [(.78,1.68,.22,gold[1]),(.86,1.68,.14,jade[2])]:
            center=pt(bandAngle,radius,z)
            for j in range(4):
                face([center+pt(a+j*pi/2,rad,0),center+pt(a+(j+1)*pi/2,rad,0),center+Vector((0,0,.12))],c,1 if z>.8 else 0)
    for j in range(6):
        a=j*pi/3
        x,y=pt(a,.49,2.68),pt(a+pi/3,.49,2.68)
        face([Vector((0,0,1.94)),y,x],jade[[0,1,2,1,0,1][j]],3)
        face([x,y,Vector((0,0,3.48))],jade[[1,2,3,2,1,2][j]],3)
mesh=bpy.data.meshes.new('Spring')
mesh.from_pydata(verts,[],faces)
mesh.update()
colors=mesh.color_attributes.new(name='Palette',type='BYTE_COLOR',domain='CORNER')
layer=mesh.uv_layers.new(name='Motion')
for loop in mesh.loops:
    colors.data[loop.index].color_srgb=shades[loop.vertex_index]
    layer.data[loop.index].uv=uv[loop.vertex_index]
name='Ruined' if broken else 'LifeSpring'
obj=bpy.data.objects.new(name,mesh)
bpy.context.collection.objects.link(obj)
obj.select_set(True)
bpy.context.view_layer.objects.active=obj
mat=bpy.data.materials.new('SpringPalette')
mat.use_nodes=True
nodes=mat.node_tree.nodes
node=nodes.new('ShaderNodeVertexColor')
node.layer_name='Palette'
mat.node_tree.links.new(node.outputs[0],nodes.get('Principled BSDF').inputs['Base Color'])
obj.data.materials.append(mat)
bpy.ops.wm.save_as_mainfile(filepath=str(root/f'art/life-spring/{name}.blend'))
bpy.ops.export_scene.fbx(filepath=str(root/f'client/Assets/Models/Miniwow/LifeSpring/{name}.fbx'),use_selection=True,axis_forward='-Z',axis_up='Y',apply_unit_scale=True,bake_space_transform=True,colors_type='SRGB',bake_anim=False)
print(len(verts),len(faces))

