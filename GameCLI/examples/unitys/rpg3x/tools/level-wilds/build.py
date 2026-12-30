"""Blender 5.2. Run in background with the project root as working directory."""
import bpy, math, random, json
from mathutils import Vector, Matrix
from pathlib import Path
from math import cos, sin, pi
bpy.ops.wm.read_factory_settings(use_empty=True)
out=Path('art/level-wilds').resolve()
out.mkdir(exist_ok=True,parents=True)
data={}
rng=random.Random(826)
V=Vector
def tone(c):
    return [int(c[i:i+2],16) for i in (0,2,4)]
def face(points,c):
    n=len(v)
    v.extend(points)
    f.append(tuple(range(n,n+len(points))))
    colors.extend([tone(c)]*len(points))
def ring(p,r,z,n,angle=0):
    return [V((p[0]+r[0]*cos(i*2*pi/n+angle),p[1]+r[1]*sin(i*2*pi/n+angle),z)) for i in range(n)]
def tube(p,r,h,c,top=None,n=6):
    a=ring(p,(r,r),p[2],n)
    b=ring(p,((top if top!=None else r),)*2,p[2]+h,n)
    for i in range(n):face([a[i-1],a[i],b[i],b[i-1]],c)
    face(b,c)
def gem(p,r,c,n=5):
    x,y,z=p
    a=ring(p,r,z-r[2]*.25,n)
    b=ring(p,(r[0]*.78,r[1]*.78),z+r[2]*.55,n,.25)
    for i in range(n):
        face([a[i],a[i-1],(x,y,z-r[2])],c)
        face([a[i-1],a[i],b[i],b[i-1]],c)
        face([b[i-1],b[i],(x,y,z+r[2])],c)
def box(p,size,c,angle=0,lean=0):
    rot=Matrix.Rotation(angle,3,'Z')@Matrix.Rotation(lean,3,'Y')
    a=[V(p)+rot@V((size[0]*i*.5,size[1]*j*.5,size[2]*k*.5)) for k in [-1,1] for i,j in [(-1,-1),(1,-1),(1,1),(-1,1)]]
    for i in range(4):face([a[(i-1)%4],a[i],a[i+4],a[(i-1)%4+4]],c)
    face(a[4:],c)
    face(a[:4][::-1],c)
def leaf(p,a,r,h,w,c):
    axis=V((cos(a),sin(a),0))
    side=V((-sin(a),cos(a),0))*w
    base=V(p)
    tip=base+axis*r+V((0,0,h))
    mid=base+axis*r*.52+V((0,0,h*.74))
    ridge=mid+V((0,0,w*.55))
    for x,y in [(base,mid-side),(mid-side,tip),(tip,mid+side),(mid+side,base)]:
        face([x,y,ridge],c)
        face([y,x,ridge],c)
def leaves(p,count,size,pal,tall=.42):
    for i in range(count):
        a=2*pi*i/count
        leaf(p,a,rng.uniform(.25,.51)*size,rng.uniform(.13,tall)*size,size*.108,rng.choice(pal))
def flower(x,y,h,c,k):
    tube((x,y,.05),.025,h-.05,'57963e',n=4)
    for i in range(k):
        a=i*2*pi/k
        leaf((x,y,h),a,.17,.06,.077,c)
    gem((x,y,h+.042),(.074,.074,.064),'ffc444',5)
def save(name):
    mesh=bpy.data.meshes.new(name)
    mesh.from_pydata(v,[],f)
    mesh.update()
    co=mesh.color_attributes.new(name="Tint",type="BYTE_COLOR",domain='POINT')
    for item,col in zip(co.data,colors):item.color_srgb=tuple(x/255 for x in col)+(1,)
    obj=bpy.data.objects.new(name,mesh)
    bpy.context.collection.objects.link(obj)
    mesh.calc_loop_triangles()
    data[name]=dict(vertices=[dict(x=x,y=z,z=y) for x,y,z in v],colors=[dict(r=r,g=g,b=b,a=255) for r,g,b in colors],triangles=[i for t in mesh.loop_triangles for i in reversed(t.vertices)])
    obj.location=((len(data)-1)%5*6,((len(data)-1)//5)*6,0)
    v.clear();f.clear();colors.clear()
v=[];f=[];colors=[]
green=['538739','79b238','37814a','a4c63d']
for name,col,pal,k,h in [
    ('Peacebloom','fff5de',green,6,.55),
    ('Silverleaf','b2eafa',['429a95','a8dfd2','60b4b5'],4,.4),
    ('Earthroot','fba447',['52813d','90712f','b7af35'],5,.42),
    ('Mageroyal','c98aff',['5251ab','3a84aa','437d80'],5,.82),
    ('Marigold','ff9819',['608825','8fb531','317048'],8,.65),
    ('Briarthorn','fa5383',['438150','688629','355a44'],5,.6)]:
    leaves((0,0,.04),8,1.15,pal,.47)
    if name=='Earthroot':
        for i in range(3):gem((.16*i-.15,-.12,.16),(.14,.15,.23),'ce7347')
    for i in range(3):
        a=2.094*i
        x,y=.21*cos(a),.21*sin(a)
        if name=='Silverleaf':leaf((x,y,.05),a,.15,.65,.15,'bfece1')
        elif name=='Mageroyal':
            tube((x,y,.1),.028,h-.15*i,'42836a',n=4)
            for j in range(3):gem((x,y,h-.15*i+j*.11),(.124-j*.02,.124-j*.02,.14),['7946c6','ac60eb','e9baff'][j])
        else:flower(x,y,h-.084*i,col,k)
    save(name)
for i,p in enumerate([(0,0,.48),(-.4,.05,.31),(.37,-.08,.35),(.16,.28,.46),(-.12,-.3,.27)]):
    gem(p,(.49,.44,.54) if not i else (.41,.37,.37),['467738','628d2d','5e9a40','81b345','94ba43'][i],7)
save('BerryLeaves')
for x,y,z in [(-.45,0,.67),(.4,-.17,.7),(.05,-.27,.85),(.31,.21,.83),(-.22,.2,.89),(-.15,-.52,.51)]:
    for i in range(3):
        gem((x+.11*cos(i*2.094),y+.11*sin(i*2.094),z+.04*i),(.105,.105,.116),['be193b','f93630','ff6040'][i],4)
save('BerryFruit')
for x,y,h in [(0,0,.41),(-.28,-.15,.28),(.19,-.26,.19)]:
    tube((x,y,.01),h*.2,h,'ffe4bb',h*.15,5)
    tube((x,y,h*.8),h*.64,h*.45,'cf4c26',h*.26,7)
    gem((x,y,h*1.25),(h*.24,h*.24,h*.07),'ffd9a6')
save('Mushroom')
for i in range(6):
    a=1.9*i
    p=(.34*cos(a),.31*sin(a),0)
    leaf(p,a,.24,.63,.055,'a1af48')
    if i%2==0:
        tube(p,.018,.84,'969934',n=4)
        tube((*p[:2],.78),.057,.23,'a36731',n=5)
save('Rushes')
for i in range(5):
    leaves((rng.uniform(-.6,.6),rng.uniform(-.42,.42),.025),5,.71,green)
save('Fern')
for i in range(4):
    flower(rng.uniform(-.6,.6),rng.uniform(-.36,.36),rng.uniform(.16,.27),'ffda62' if i%2 else 'fff1bf',4)
save('Meadow')
stone=['756778','a18c87','897982','7a7388','9d9697']
for i in range(5):
    for j in range([4,3,1,1,2][i]):
        box((i*.76-1.52,.55,.19+j*.38),(.744,.62,.365),rng.choice(stone),rng.uniform(-.045,.045))
for i in range(3):
    for j in range(3-i):box((-1.52,-.14-i*.65,.19+j*.38),(.64,.64,.365),rng.choice(stone))
for i in range(7):gem((rng.uniform(-1,1.8),rng.uniform(-1.2,.1),.12),(.32,.26,.26),rng.choice(stone))
box((-.48,-.52,.63),(2.72,.23,.21),'633d2b',.49,.43)
box((-1.55,.55,1.58),(.92,.72,.14),'869446')
leaves((1.1,-.45,.1),7,1.45,green)
save('FallenHall')
for side in [-1,1]:
    x=side*1.55
    box((x,0,.18),(1.06,1.05,.36),stone[2])
    for i in range(5 if side<0 else 3):box((x,0,.59+i*.46),(.83,.77,.45),rng.choice(stone))
    if side<0:
        box((x,0,2.73),(1.09,.95,.25),stone[1])
        for i in range(3):
            a=.18+.38*i
            box((-1.55*cos(a),0,2.83+1.55*sin(a)),(.72,.75,.58),rng.choice(stone),0,a)
    else:box((x,0,1.83),(1.02,.9,.23),stone[3],.18,-.12)
for i in range(6):box((rng.uniform(-.8,1.3),rng.uniform(-.7,.4),.22),(.62,.6,.4),rng.choice(stone),rng.random(),.2)
for x,y in [(-1.73,-.48),(-1.27,-.55),(1.3,.48)]:leaves((x,y,.02),6,1.05,green)
save('BrokenArch')
for i in range(4):
    h=rng.uniform(.74,1.46)
    box((i*.43-.64,0,h/2),(.36,.26,h),'90522e',0,rng.uniform(-.15,.15))
    tube((i*.43-.64,0,h),.18,.33,'e6aa61',.02,4)
box((0,-.18,.5),(2,.13,.23),'663522',0,-.15)
save('Palisade')
for i in range(4):
    a=1.571*i
    x,y=cos(a)*.27,sin(a)*.27
    tube((x,y,0),.28,.2,'686172',.23,5)
    for j in range(3):gem((x+.06*j,y,.28+j*.13),(.31-.04*j,.28-.05*j,.25),['515365','908398','b09e97'][j])
for i in range(3):gem((-.29+i*.23,-.3,.44),(.14,.15,.35+i*.092),['41acb9','76eaed','38d7cc'][i])
save('CrystalOre')
for i in range(2):
    x=i*.48-.24
    box((x,0,.48),(.43,.48,.92),'c38c43')
    for z in [.21,.71]:box((x,0,z),(.45,.5,.075),'754225')
box((0,-.08,.96),(.95,.42,.14),'f4bc59',.1,.04)
save('HayBales')
for i,pal in enumerate([
    ['315d42','427445','598e48','74a14e'],
    ['516836','688438','839e46','97b450'],
    ['3a645a','417758','4c8960','76a656'],
    ['706633','937a37','af9239','d3a447'],
    ['476434','537939','658f3c','7b9f3f']
]):
    tube((0,0,0),.128,1.27,'694730',.079,7)
    for j in range(3):
        a=j*2.094+i*.7
        gem((.236*cos(a),.224*sin(a),.98+.118*j),(.36,.34,.43),pal[j],8)
    gem((0,0,1.34),(.452,.435,.52),pal[2],8)
    gem((.07,-.06,1.6),(.317,.313,.307),pal[3],7)
    save('Oak'+str(i))
    for j in range(4):
        a=j*1.571
        gem((.26*cos(a),.245*sin(a),.21+.045*j),(.395,.356,.29),pal[j],6)
    save('Hedge'+str(i))
for i in range(5):
    x,y=rng.uniform(-.55,.55),rng.uniform(-.42,.42)
    for j in range(4):
        a=j*1.57
        tip=(x+.19*cos(a),y+.19*sin(a),rng.uniform(.17,.34))
        face([(x,y,0),(x+.11*sin(a),y-.11*cos(a),0),tip],green[j])
        face([tip,(x+.11*sin(a),y-.11*cos(a),0),(x,y,0)],green[j])
save('Tuft')
for ob in bpy.context.scene.objects:
    ob.select_set(True)
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(out/'Wilds.blend'))
bpy.ops.export_scene.fbx(filepath=str(out/'Wilds.fbx'),use_selection=True,colors_type='SRGB',axis_forward='-Z',axis_up='Y')
Path('client/Library/GuardWork/wilds.json').write_text(json.dumps(data))
print([(name,len(obj['triangles'])//3) for name,obj in data.items()])
