"""Semantic solid meshes fitted to the approved scene's orthographic measurements.
Original source nodes remain immutable references. Hidden-depth construction is inferred.
"""
import bpy,math,json,random,hashlib
import numpy as np
from pathlib import Path
from mathutils import Vector,Matrix
OUT=Path(__file__).resolve().parent
CAT=json.loads((OUT/'volume-source-catalog.json').read_text(encoding='utf8'))
source=bpy.data.scenes['Miniwow_ExactSource'];sourcecam=source.camera
scene=bpy.data.scenes.new('Miniwow_LockedVolumes');bpy.context.window.scene=scene
collection=bpy.data.collections.new('SOLID_Replacements_at_Source_Nodes');scene.collection.children.link(collection)
root=bpy.data.objects.new('Miniwow_Volumetric_ROOT',None);collection.objects.link(root)
root['basis']='Approved Miniwow_ExactSource: original transforms and camera measurements'
root['depth_note']='Back surfaces inferred; original artwork does not contain unique volumetric depths.'
sourceobjects={o.get('sourceNodeId'):o for o in source.objects if o.get('sourceNodeId')}
right=sourcecam.matrix_world.to_quaternion()@Vector((1,0,0));up=sourcecam.matrix_world.to_quaternion()@Vector((0,1,0));toward=sourcecam.matrix_world.to_quaternion()@Vector((0,0,1))
random.seed(41)
def material(name,color,emission=0):
 m=bpy.data.materials.new('Volume_'+name);m.diffuse_color=(*color,1);m.use_nodes=True;b=next(n for n in m.node_tree.nodes if n.type=='BSDF_PRINCIPLED');b.inputs['Base Color'].default_value=(*color,1);b.inputs['Roughness'].default_value=.86
 if emission:b.inputs['Emission Color'].default_value=(*color,1);b.inputs['Emission Strength'].default_value=emission
 return m
mats=[material(n,c,e) for n,c,e in [('DarkWood',(.18,.075,.035),0),('WarmTimber',(.40,.21,.09),0),('CutWood',(.57,.34,.16),0),('BlueSlate',(.095,.23,.44),0),('BlueLight',(.16,.33,.56),0),('Masonry',(.36,.31,.34),0),('LightStone',(.53,.46,.42),0),('Canvas',(.61,.46,.29),0),('DeepShade',(.045,.035,.03),0),('Iron',(.12,.11,.13),0),('Gold',(.93,.57,.10),0),('Pine',(.10,.19,.18),0),('Leaf',(.15,.22,.14),0),('LeafOchre',(.28,.27,.12),0),('LeafPurple',(.18,.14,.23),0),('Water',(.12,.24,.25),0),('Fire',(.95,.25,.035),.9),('Feather',(.75,.71,.55),0)]]
W,T,C,B,BL,S,SL,CAN,DARK,IRON,GOLD,PINE,LEAF,OCHRE,PURPLE,WATER,FIRE,FEATHER=range(len(mats))

class Geometry:
 def __init__(self):self.v=[];self.f=[];self.m=[]
 def add(self,vs,fs,mat):
  k=len(self.v);self.v.extend(tuple(p) for p in vs);self.f.extend(tuple(k+i for i in f) for f in fs);self.m.extend([mat]*len(fs))
 def box(self,p,size,mat,rz=0):
  x,y,z=p;a,b,c=[s/2 for s in size];co=math.cos(rz);si=math.sin(rz)
  vv=[(x+u*co-v*si,y+u*si+v*co,z+w) for u,v,w in [(-a,-b,-c),(a,-b,-c),(a,b,-c),(-a,b,-c),(-a,-b,c),(a,-b,c),(a,b,c),(-a,b,c)]]
  self.add(vv,[(0,3,2,1),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],mat)
 def beam(self,a,b,r,mat,segments=8,r2=None):
  a=Vector(a);b=Vector(b);axis=(b-a).normalized();ref=Vector((0,0,1)) if abs(axis.z)<.9 else Vector((1,0,0));u=axis.cross(ref).normalized();v=axis.cross(u).normalized();r2=r if r2 is None else r2
  vv=[p+rad*(u*math.cos(i*math.tau/segments)+v*math.sin(i*math.tau/segments)) for p,rad in [(a,r),(b,r2)] for i in range(segments)]
  fs=[(i,(i+1)%segments,(i+1)%segments+segments,i+segments) for i in range(segments)]+[tuple(reversed(range(segments))),tuple(range(segments,2*segments))];self.add(vv,fs,mat)
 def ball(self,p,size,mat,rings=7,segments=12):
  x,y,z=p;a,b,c=size;vs=[(x,y,z-c)];fs=[]
  for j in range(1,rings):
   phi=-math.pi/2+math.pi*j/rings
   for i in range(segments):
    th=math.tau*i/segments;vs.append((x+a*math.cos(phi)*math.cos(th),y+b*math.cos(phi)*math.sin(th),z+c*math.sin(phi)))
  top=len(vs);vs.append((x,y,z+c))
  for i in range(segments):fs.append((0,1+(i+1)%segments,1+i));fs.append((top,1+(rings-2)*segments+i,1+(rings-2)*segments+(i+1)%segments))
  for j in range(rings-2):
   for i in range(segments):a0=1+j*segments+i;b0=1+j*segments+(i+1)%segments;fs.append((a0,b0,b0+segments,a0+segments))
  self.add(vs,fs,mat)
 def skin(self,vs,fs,mat,thickness=.025):
  # Closed double-sided cloth/board shell; holes get real side walls.
  k=len(vs);normals=[Vector((0,0,0)) for _ in vs]
  for f in fs:
   normal=(Vector(vs[f[1]])-Vector(vs[f[0]])).cross(Vector(vs[f[2]])-Vector(vs[f[0]]))
   for i in f:normals[i]+=normal
  vv=list(vs)+[tuple(Vector(p)-(n.normalized() if n.length>1e-8 else Vector((0,0,1)))*thickness) for p,n in zip(vs,normals)];ff=list(fs)+[tuple(i+k for i in reversed(f)) for f in fs];edges={}
  for f in fs:
   for a,b in zip(f,f[1:]+f[:1]):
    key=tuple(sorted((a,b)));edges.setdefault(key,[]).append((a,b))
  for links in edges.values():
   if len(links)==1:a,b=links[0];ff.append((a,b,b+k,a+k))
  self.add(vv,ff,mat)
 def ring(self,p,outer,inner,h,mat,n=16):
  x,y,z=p;vs=[(x+r*math.cos(i*math.tau/n),y+r*math.sin(i*math.tau/n),z+zz) for zz,r in [(0,outer),(h,outer),(h,inner),(0,inner)] for i in range(n)];fs=[]
  for j in range(4):
   for i in range(n):fs.append((j*n+i,j*n+(i+1)%n,((j+1)%4)*n+(i+1)%n,((j+1)%4)*n+i))
  self.add(vs,fs,mat)

def roof(g,x,y,z,w,d,h,broken=False):
 for side in [-1,1]:
  for row in range(5):
   a=row/5;b=min(1,(row+1.12)/5);za=z+h*(1-a)**1.45;zb=z+h*(1-b)**1.45
   for col in range(7):
    if broken and 2<=col<=4 and row<4:continue
    yy=y-d/2+col*d/7
    g.skin([(x+side*w/2*a,yy,za),(x+side*w/2*b,yy,zb),(x+side*w/2*b,yy+d/7-.015,zb),(x+side*w/2*a,yy+d/7-.015,za)],[(0,1,2,3)],B if (row+col)%3 else BL,.07)
  for yy in [y-d/2,y+d/2]:
   for j in range(5):
    a=j/5;b=(j+1)/5;g.beam((x+side*w/2*a,yy,z+h*(1-a)**1.45),(x+side*w/2*b,yy,z+h*(1-b)**1.45),.075,C,6)
 for yy in [y-d/2,y+d/2]:g.box((x,yy,z+h+.04),(.25,.3,.15),B)

def barrel(g,p,s=1,broken=False):
 x,y,z=p;n=12
 for i in range(n):
  a=i*math.tau/n;b=(i+1)*math.tau/n-.025;hh=s*(.45 if broken and i%4==0 else .9);rs=[(.0,.30),(.12,.36),(.55,.40),(.9,.30)];vv=[]
  for zz,r in rs:vv.extend([(x+s*r*math.cos(t),y+s*r*math.sin(t),z+min(zz*s,hh)) for t in [a,b]])
  g.skin(vv,[(0,1,3,2),(2,3,5,4),(4,5,7,6)],T,.04*s)
 for zz in [.17,.72]:g.ring((x,y,z+zz*s),.385*s,.345*s,.065*s,IRON,12)
 if not broken:g.beam((x,y,z+.86*s),(x,y,z+.90*s),.30*s,C,12)

def crate(g,p,s=1):
 x,y,z=p;g.box((x,y,z+s/2),(s,s,s),W)
 for side in [-1,1]:
  for i in range(4):g.box((x-s*.375+i*s*.25,y+side*s*.51,z+s/2),(.22*s,.06*s,.9*s),T)
  g.beam((x-s*.4,y+side*s*.55,z+s*.1),(x+s*.4,y+side*s*.55,z+s*.9),s*.06,C,4)
 for xx in [-.45,.45]:g.box((x+xx*s,y,z+s*.98),(.1*s,s,.08*s),C)

def tower(g,watch=False):
 h=3.2 if not watch else 2.9
 g.box((0,0,.15),(1.1,1.1,.3),S)
 for row in range(8):
  for side in range(4):
   for j in range(2):
    v=-.5+(j+.5)*.5;z=.3+(row+.5)*h/8
    g.box((v,.49,z) if side==0 else (v,-.49,z) if side==1 else (.49,v,z) if side==2 else (-.49,v,z),(.48,.18,h/8-.018) if side<2 else (.18,.48,h/8-.018),S if (row+j)%3 else SL)
 g.box((0,0,h+.4),(1.25,1.25,.2),C);g.box((0,0,h+.75),(1.1,1.1,.6),W)
 for xx in [-.46,0,.46]:
  for yy in [-.56,.56]:g.box((xx,yy,h+.75),(.09,.08,.58),T)
 for yy in [-.58,.58]:g.box((0,yy,h+.75),(.22,.03,.32),DARK)
 for j in range(5):
  r=.95-j*.15;z=h+1+j*.19;vs=[(-r,-r,z),(r,-r,z),(r,r,z),(-r,r,z),(-r*.75,-r*.75,z+.25),(r*.75,-r*.75,z+.25),(r*.75,r*.75,z+.25),(-r*.75,r*.75,z+.25)]
  g.add(vs,[(0,3,2,1),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],B if j%2 else BL)
 g.beam((0,0,h+2),(0,0,h+2.7),.035,IRON,6)
 g.skin([(0,0,h+2.65),(.45,0,h+2.5),(0,0,h+2.3)],[(0,1,2)],B)

def inn(g):
 # Damaged asymmetric gables and broken central roof, matching the initial inn.
 g.box((0,0,.15),(2.7,2.5,.3),S)
 for yy in [-1.05,1.05]:
  g.box((0,yy,1.25),(2.4,.18,2.2),T)
  g.skin([(-1.2,yy,2.35),(1.2,yy,2.35),(0,yy,3.6)],[(0,1,2)],C,.1)
  for xx in [-1.1,0,1.1]:g.box((xx,yy+.12,1.4),(.15,.18,2.6),W)
  g.beam((-1.2,yy,2.35),(0,yy,3.6),.12,C,4);g.beam((0,yy,3.6),(1.2,yy,2.35),.12,C,4)
  # Recessed arched window and timber arch, visible as geometry without artwork.
  g.box((0,yy+.15,2.68),(.46,.1,.44),DARK)
  g.ball((0,yy+.15,2.9),(.23,.055,.23),DARK,8,16)
  for xx in [-.29,.29]:g.box((xx,yy+.21,2.68),(.10,.10,.53),C)
  for j in range(10):
   a=j*math.pi/10;b=(j+1)*math.pi/10
   g.beam((.29*math.cos(a),yy+.21,2.94+.29*math.sin(a)),(.29*math.cos(b),yy+.21,2.94+.29*math.sin(b)),.05,C,6)
  g.box((0,yy+.23,2.78),(.045,.08,.6),T)
 for xx in [-1.1,1.1]:
  g.box((xx,0,1.2),(.18,2.1,2.1),W)
  for j in range(7):g.box((xx+(.12 if xx>0 else -.12),0,.4+j*.25),(.11,2.1,.20),T)
 for yy in [-1,-.5,0,.5,1]:
  g.beam((-1.2,yy,2.35),(0,yy,3.6),.08,W,4);g.beam((0,yy,3.6),(1.2,yy,2.35),.08,W,4)
 roof(g,0,0,2.35,2.85,2.65,1.3,True)
 g.box((.3,1.19,1.1),(.75,.1,1.55),DARK)
 for xx in [-.16,.76]:g.box((xx,1.38,1.1),(.12,.2,1.9),C)
 roof(g,.3,1.45,1.9,1.5,.95,.65)
 for i in range(3):
  r=.8-i*.12;z=.04+i*.09;n=12
  vv=[(.3,1.35,zz) for zz in [z,z+.09]]
  for zz in [z,z+.09]:
   vv.extend((.3+r*math.cos(j*math.pi/n),1.35+r*.65*math.sin(j*math.pi/n),zz) for j in range(n+1))
  # Semicircular stair treads, capped above and below.
  g.add(vv,[(0,)+tuple(range(2,n+3)),(1,)+tuple(reversed(range(n+3,2*n+4)))]+[(2+j,3+j,n+4+j,n+3+j) for j in range(n)]+[(0,2,n+3,1),(0,1,2*n+3,n+2)],SL)
 for y,z in [(-.45,.48),(.18,.48),(.80,.48),(-.14,1.02),(.49,1.02)]:
  first=len(g.v);barrel(g,(0,0,0),.78)
  for k in range(first,len(g.v)):
   xx,yy,zz=g.v[k];g.v[k]=(1.15+zz,y+xx,z+yy)
 for i in range(5):g.box((-1.4+i*.15,-.4,.2+i*.1),(.22,1.4,.1),T,.25+i*.17)

def tent(g):
 g.beam((0,-1.1,.2),(0,-1.1,1.8),.06,W);g.beam((0,1.1,.2),(0,1.1,1.8),.06,W);g.beam((0,-1.2,1.8),(0,1.2,1.8),.07,C)
 for side in [-1,1]:
  vs=[];faces=[];rows=7;cols=8
  for i in range(rows+1):
   t=i/rows
   for j in range(cols+1):y=-1.1+j*2.2/cols;vs.append((side*t*(1+.12*math.sin(j)),y,1.8*(1-t)+.12+.08*math.sin(y*3)*t))
  for i in range(rows):
   for j in range(cols):
    if side==1 and (i,j) in [(2,2),(3,2),(3,3),(5,5),(4,5)]:continue
    k=i*(cols+1)+j;faces.append((k,k+1,k+cols+2,k+cols+1))
  g.skin(vs,faces,CAN,.035)
  g.beam((side*.9,1.1,.15),(0,1.1,1.8),.05,C)
  g.beam((side*1.4,1.25,.05),(0,1.1,1.8),.015,T,6)

def pavilion(g):
 for x in [-1,1]:
  for y in [-1,1]:
   g.box((x,y,.2),(.55,.55,.4),S);g.box((x,y,1),(.26,.26,1.4),T);g.box((x,y,1.75),(.5,.5,.2),C);g.box((x,y,.55),(.4,.4,.15),SL)
 for y in [-1,1]:g.box((0,y,1.85),(2.5,.25,.2),W)
 for x in [-1,1]:g.box((x,0,1.85),(.25,2.5,.2),W)
 for y in [-1,0,1]:g.beam((-1.2,y,1.9),(0,y,2.6),.08,C,4);g.beam((0,y,2.6),(1.2,y,1.9),.08,C,4)
 for side in [-1,1]:
  vs=[];fs=[]
  for i in range(7):
   t=i/6
   for j in range(9):vs.append((side*t*1.38,-1.35+j*.3375,2.6-t*.85-(.24 if i==6 and j%2 else 0)))
  for i in range(6):
   for j in range(8):
    if (i,j) in [(2,3),(3,3),(4,6),(5,6)]:continue
    k=i*9+j;fs.append((k,k+1,k+10,k+9))
  g.skin(vs,fs,B,.04)
 for i in range(5):g.box((-.85+i*.43,0,1.1),(.4,1.6,.2),T)
 g.box((0,-.8,2.75),(1.15,.6,.13),T,.15)

def tree(g,kind,variant):
 if kind=='dead':
  g.beam((0,0,0),(.08,0,1.7),.2,W,9,.08)
  for a,end in [((0,0,.6),(-.65,.1,1.3)),((0,0,1),(.65,-.1,1.8)),((.05,0,1.4),(-.3,-.2,2.2)),((-.4,.05,1),(-.55,.1,1.75))]:g.beam(a,end,.09,W,7,.025)
 elif kind=='pine':
  g.beam((0,0,0),(0,0,2),.12,W,9,.03)
  for j in range(5):
   r=.9-j*.15;z=.35+j*.38;n=18;vs=[]
   for ring,zz in [(0,z),(1,z+.75)]:
    for i in range(n):a=i*math.tau/n;rr=r*(.85 if i%2 else 1) if ring==0 else .025;vs.append((rr*math.cos(a),rr*math.sin(a),zz-(.10 if ring==0 and i%2==0 else 0)))
   g.add(vs,[(i,(i+1)%n,(i+1)%n+n,i+n) for i in range(n)]+[tuple(reversed(range(n))),tuple(range(n,2*n))],PINE if variant%3 else LEAF)
 else:
  leaf=[LEAF,OCHRE,PURPLE,PINE][variant%4];is_bush=kind=='bush';h=.2 if is_bush else .85
  if not is_bush:
   g.beam((0,0,0),(.08,0,h+.5),.14,W,10,.07)
   for a in [0,2.2,4.4]:g.beam((0,0,.6),(.45*math.cos(a),.45*math.sin(a),h+.15),.07,W,7,.03)
  for i in range(7):a=i*math.tau/6;r=.44 if i<6 else 0;g.ball((r*math.cos(a),r*.8*math.sin(a),h+.35+(.40 if i==6 else .07*math.sin(i))),(.57,.48,.69 if not is_bush else .55),leaf,10,18)
  # Smaller interlocking leaf masses break the artificial seven-ball silhouette.
  for i in range(18):
   a=i*2.39996;z=h+.15+(i%4)*.27;r=.72-.09*(i%4)
   g.ball((r*math.cos(a),r*.8*math.sin(a),z),(.23,.21,.25),leaf,6,10)

FAMILY={}
def assign(kind,ids):
 for i in ids:FAMILY[i]=kind
assign('dead',[0,74,78,88,93,96,118,127,139,147,159,174,179])
assign('tree',[31,36,37,42,51,52,56,63,73,79,83,84,97,107,111,112,119,120,131,158,163])
assign('bush',[2,3,4,5,18,25,34,41,46,54,57,64,82,101,104,106,134,142,166,173,175])
assign('pine',[48,67,71,100,114,116,129,145,151,156,167])
assign('rock',[15,24,30,50,55,94,98,148,164,176])
assign('grass',[8,10,11,14,16,23,27,29,62,65,76,86,95,103,110,113,117,123,124,130,138,140,141,146,150,152,153,155,162,170,172])
assign('decal',[9,26,49,59,66,85,92,122,144,160,177,207,209])
assign('planks',[13,35,38,39,40,53,58,60,61,91,109,149,157,181,182,186,188,189,192,194,197,198,200,202,208])
assign('coin',[72,87,89,105,128,132,133,135])
assign('grave',[28,75,108,121,126,143,154,178])
assign('pillar',[45,47,68,81,169]);assign('ironfence',[33,43,77,136]);assign('rail',[69,171]);assign('crate',[102,168,187,210]);assign('barrel',[6,204,205,206]);assign('wellrim',[7,32]);assign('wellroof',[80]);assign('tower',[1,161]);assign('sign',[22,125]);assign('gryphon',[70,165]);assign('rubble',[183,184,185,203]);assign('fire',[19]);assign('roof',[20]);assign('arch',[90]);assign('bridge',[115]);assign('inn',[190]);assign('chimney',[191]);assign('tent',[193]);assign('rope',[195,196]);assign('pavilion',[199]);assign('pit',[201]);assign('forgebase',[180]);assign('bucket',[17]);assign('ground',[21])
assign('chest',[12]);assign('stonewall',[44]);assign('stoneblock',[99]);assign('sign',[87]);assign('bush',[132]);assign('coin',[133,134,136]);assign('grave',[135]);assign('ironfence',[137]);assign('decal',[118]);assign('post',[60,188,198]);assign('crossbeam',[202]);assign('bench',[194]);assign('cliff',[211,212]);assign('rock',[213])

def create_geometry(kind,cat):
 g=Geometry();random.seed(1000+cat)
 if kind in ['tree','bush','pine','dead']:tree(g,kind,cat)
 elif kind=='tower':tower(g,cat==161)
 elif kind=='inn':inn(g)
 elif kind=='tent':tent(g)
 elif kind=='pavilion':pavilion(g)
 elif kind=='roof':roof(g,0,0,.1,2,2,1)
 elif kind=='arch':
  # Gate passage runs along X; the arch spans Y as in the source.
  for i in range(13):
   a=i*math.pi/13;b=(i+1)*math.pi/13-.01;vv=[(xx,r*math.cos(t),1.25+.7*r*math.sin(t)) for xx in [-.18,.18] for r,t in [(1,a),(1.35,a),(1.35,b),(1,b)]];g.add(vv,[(0,3,2,1),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],S if i%3 else SL)
  for yy in [-1.16,1.16]:g.box((0,yy,.65),(.36,.35,1.3),S)
 elif kind=='bridge':
  for i in range(28):x=-2.4+i*4.8/27;z=.45*math.sin(i*math.pi/27);g.box((x,0,z),(.17,1.7,.13),T if i%4 else C)
  for side in [-1,1]:
   for i in range(12):x=-2.4+i*.4;nx=x+.4;g.beam((x,side*.75,-.15+.35*math.sin(i*math.pi/12)),(nx,side*.75,-.15+.35*math.sin((i+1)*math.pi/12)),.10,W,6)
 elif kind=='rail':
  for i in range(5):g.beam((-1+i*.5,0,0),(-1+i*.5,0,.7+random.random()*.1),.055,W,5)
  for z in [.25,.65]:
   for i in range(4):g.beam((-1+i*.5,0,z),(-.5+i*.5,0,z+.07*math.sin(i)),.04,T,5)
 elif kind=='wellrim':g.ring((0,0,0),1,.72,.5,S,20);g.ring((0,0,.5),1.08,.7,.16,SL,20)
 elif kind=='wellroof':
  for x in [-.85,.85]:g.beam((x,0,0),(x,0,1.5),.09,T,8)
  roof(g,0,0,1.45,2.4,1.7,.65);g.beam((-.95,0,.9),(.95,0,.9),.07,W);g.beam((0,0,.35),(0,0,.9),.016,T)
 elif kind=='bucket':g.ring((0,0,0),.4,.33,.65,T,12);g.beam((0,0,-.04),(0,0,.03),.33,W,12);g.beam((-.38,0,.6),(-.3,0,1),.025,IRON);g.beam((-.3,0,1),(.3,0,1),.025,IRON);g.beam((.3,0,1),(.38,0,.6),.025,IRON)
 elif kind=='rock':
  g.ball((0,0,.5),(1,.75,.8),S,5,9)
  if cat in [15,30,55,98,176]:g.ball((.8,.2,.1),(.35,.3,.3),SL,4,7)
 elif kind=='cliff':
  for i in range(9):
   x=-3.5+i*.85;h=2.4+.6*math.sin(i*1.7);g.ball((x,0,h*.38),(.75,.9,h*.65),S if i%3 else SL,5,7)
 elif kind=='chest':
  g.box((0,0,.35),(1.2,.8,.7),W);g.box((0,0,.78),(1.2,.8,.18),T)
  for xx in [-.48,.48]:g.box((xx,0,.81),(.10,.85,.1),GOLD);g.box((xx,.42,.4),(.10,.07,.7),GOLD)
  g.box((0,.46,.6),(.18,.08,.2),GOLD)
 elif kind=='stonewall':
  for row in range(2):
   for i in range(5):g.box((-1+i*.5+row*.07,0,.2+row*.35),(.47,.4,.32),S if i%3 else SL)
 elif kind=='stoneblock':g.box((0,0,.3),(1,.65,.6),S)
 elif kind=='post':g.box((0,0,.7),(.22,.20,1.4),T)
 elif kind=='crossbeam':g.beam((-.5,0,.1),(.5,0,.1),.1,IRON);g.beam((0,0,.1),(0,0,.9),.1,IRON)
 elif kind=='bench':
  for x in [-.6,.6]:g.box((x,0,.3),(.2,.6,.6),W)
  for y in [-.22,.22]:g.box((0,y,.65),(1.8,.4,.12),T)
 elif kind=='grass':
  for i in range(5):a=i*2.4;h=random.uniform(.35,.8);g.skin([(0,0,0),(.12*math.cos(a),.12*math.sin(a),0),(.28*math.cos(a),.28*math.sin(a),h)],[(0,1,2)],OCHRE,.012)
 elif kind=='barrel':barrel(g,(0,0,0),1,cat==205)
 elif kind=='crate':
  crate(g,(0,0,0))
  if cat in [102,210]:crate(g,(.9,-.2,0),.7);crate(g,(.15,.1,1),.6)
 elif kind=='planks':
  count=1 if cat in [13,35,58,60,91,157,188,198,202,208] else 4
  for i in range(count):g.box(((i-(count-1)/2)*.2,0,.1+i*.05),(.23,1.25,.1),T if i%2 else C,.2*i)
  if cat in [38,39,53,189,192]:g.box((0,0,.6),(.22,.22,1.2),W);g.box((0,0,.8),(1,.16,.16),T)
 elif kind=='grave':
  if cat not in [143]:g.box((0,0,.06),(.8,1.3,.12),S);g.box((0,0,.14),(.58,1.1,.1),W)
  if cat in [135,143,154,178]:g.box((0,-.5,.45),(.6,.13,.7),S);g.ball((0,-.5,.8),(.3,.075,.14),S,4,10)
  if cat in [75,108,126]:g.ball((0,0,.15),(.45,.7,.2),T,5,10)
 elif kind=='pillar':g.box((0,0,.15),(.8,.8,.3),S);g.box((0,0,.7),(.48,.48,.85),S);g.box((0,0,1.15),(.7,.7,.2),SL)
 elif kind=='ironfence':
  for x in [-.55,.55]:g.beam((x,0,0),(x,0,1.3),.04,IRON,6);g.beam((x,0,1.2),(x,0,1.5),.12,IRON,4,.001)
  g.beam((-.8,0,.65),(.8,0,.72),.04,IRON,6)
 elif kind=='coin':
  for i in range(6 if cat==105 else 2):g.beam((random.uniform(-.3,.3),random.uniform(-.2,.2),i*.04),(random.uniform(-.3,.3),random.uniform(-.2,.2),i*.04+.04),.22,GOLD,16)
 elif kind=='sign':
  g.beam((0,0,0),(0,0,2),.09,W);g.beam((-.8,0,1.7),(.35,0,1.8),.08,T)
  if cat==22:g.box((-.6,0,1.15),(.25,.25,.45),GOLD);g.box((-.6,0,1.4),(.35,.35,.1),IRON)
  else:
   for i in range(4):g.box((0,0,.8+i*.22),(1.6,.12,.20),T)
 elif kind=='fire':
  for i in range(12):a=i*math.tau/12;g.ball((.85*math.cos(a),.85*math.sin(a),.15),(.24,.2,.19),S,4,7)
  for i in range(5):g.beam((random.uniform(-.4,.4),random.uniform(-.4,.4),.1),(random.uniform(-.2,.2),random.uniform(-.2,.2),random.uniform(.5,.9)),.25,FIRE,7,.001)
 elif kind=='forgebase':
  g.ring((0,0,0),1,.7,.35,S,16)
  for i in range(12):a=i*math.tau/12;g.box((.85*math.cos(a),.85*math.sin(a),.4+(.16 if i<7 else 0)),(.45,.27,.28),SL,a+math.pi/2)
  for i in range(4):g.box((-.4+i*.2,0,.2),(.15,1.3,.08),T,.2)
 elif kind=='rubble':
  for i in range(11):g.box((random.uniform(-.8,.8),random.uniform(-.5,.5),.05+i*.035),(.22,random.uniform(.8,1.5),.09),C if i%3 else W,random.uniform(-.8,.8))
  if cat in [183,185]:
   g.skin([(-.6,-.4,.5),(.2,-.4,.35),(.8,.5,.12),(-.7,.6,.12)],[(0,1,2),(0,2,3)],B if cat==183 else CAN,.04)
  if cat==184:barrel(g,(.4,0,.05),.8);g.box((-.4,0,.6),(.5,.5,.4),T)
  if cat==203:crate(g,(0,0,0),.7);g.box((0,0,.9),(1,.8,.12),T,.3)
 elif kind=='pit':
  for i in range(7):
   for side in [-1,1]:g.box((-1.3+i*.43,side*1.1,0),(.40,.3,.2),S);g.box((side*1.45,-.9+i*.3,0),(.3,.28,.2),SL)
  g.box((0,0,-.3),(2.6,2,.12),DARK)
 elif kind=='rope':
  for i in range(12):x=-1+i/6;nx=x+1/6;g.beam((x,0,.5+.3*x*x),(nx,0,.5+.3*nx*nx),.035,T,6)
  if cat==196:g.skin([(-.2,0,.65),(.4,0,.65),(.2,0,-.1),(-.3,0,.05)],[(0,1,2,3)],B)
 elif kind=='chimney':g.box((0,0,.8),(.6,.6,1.6),S);g.box((0,0,1.6),(.85,.85,.2),SL);g.box((0,0,1.72),(.55,.55,.04),DARK)
 elif kind=='gryphon':
  g.box((0,0,.1),(1.8,1.5,.2),T);g.ball((0,0,.5),(.6,.4,.4),W,8,14);g.ball((.3,.2,.95),(.28,.26,.48),FEATHER,8,14);g.ball((.35,.35,1.3),(.25,.22,.23),FEATHER,8,14);g.beam((.35,.4,1.3),(.35,.8,1.15),.13,GOLD,6,.01)
  for side in [-1,1]:
   g.ball((side*.48,-.15,.7),(.3,.6,.16),T,6,12)
   for j in range(5):g.beam((side*.5,-.2,.7),(side*(.65+j*.08),-.7-j*.04,.4),.08,W,6,.01)
   g.beam((side*.25,.25,.5),(side*.25,.45,.2),.06,GOLD,8)
 else:g.box((0,0,.3),(1,1,.6),T)
 return g

records=[];retained=[];seen=set();removed=[]
for row in CAT:
 cat=row['catalog'];kind=FAMILY.get(cat,'planks');old=sourceobjects[row['node']]
 if kind=='ground':
  o=old.copy();o.data=old.data.copy();collection.objects.link(o);o.parent=None;o.matrix_world=old.matrix_world.copy();o.name='ORIGINAL_TERRAIN_GEOMETRY_'+row['node'];retained.append(row['node']);continue
 if kind=='decal':removed.append(row['node']);continue
 # Repeated exact overlays in GuideObjs/Money states are one physical object.
 bbox=tuple(round(v,4) for v in row['minUnity']+row['maxUnity']);key=(cat,bbox)
 if key in seen:removed.append(row['node']);continue
 seen.add(key);g=create_geometry(kind,cat)
 raw=[Vector(v) for v in g.v];original=[old.matrix_world@v.co for v in old.data.vertices]
 target_u=[v.dot(right) for v in original];target_v=[v.dot(up) for v in original]
 tw=max(target_u)-min(target_u);th=max(target_v)-min(target_v)
 # Physical axes stay vertical. Fit view width by horizontal scale and height by Z.
 pu=[v.dot(right) for v in raw];sx=tw/max(1e-6,max(pu)-min(pu));scaled=[Vector((v.x*sx,v.y*sx,v.z)) for v in raw]
 low=.00001;high=max(1,th*4)
 for _ in range(50):
  sz=(low+high)/2;vv=[Vector((v.x,v.y,v.z*sz)).dot(up) for v in scaled]
  if max(vv)-min(vv)>th:high=sz
  else:low=sz
 sz=(low+high)/2;scaled=[Vector((v.x,v.y,v.z*sz)) for v in scaled]
 pu=[v.dot(right) for v in scaled];pv=[v.dot(up) for v in scaled]
 delta=right*((min(target_u)+max(target_u)-min(pu)-max(pu))/2)+up*((min(target_v)+max(target_v)-min(pv)-max(pv))/2)
 desired_bottom=max(.1613922,row['minUnity'][1]-35)
 if kind in ['bridge','pit','coin','wellrim','wellroof','rope','arch','roof','rail','chimney']:desired_bottom=row['minUnity'][1]-35
 # The newly recovered ground contact follows the source camera ray; source origin stays exact.
 currentbottom=min(v.z+delta.z for v in scaled);delta+=toward*((desired_bottom-currentbottom)/toward.z)
 worldverts=[v+delta for v in scaled]
 # Lock actual world-space envelopes too, rather than merely leaving an unchanged empty.
 # Alternating convex projection keeps solid vertices inside the approved world and view bounds.
 av=np.asarray([tuple(v) for v in worldverts],dtype=float);ov=np.asarray([tuple(v) for v in original],dtype=float)
 boundlo=ov.min(0);boundhi=ov.max(0);thinaxes=[]
 for axis in range(3):
  if boundhi[axis]-boundlo[axis]<.025:
   thinaxes.append(axis)
   if axis==2:boundlo[axis]=boundhi[axis]-.04
   else:boundlo[axis]-=.02;boundhi[axis]+=.02
 for iteration in range(350):
  lo=av.min(0);size=np.maximum(av.max(0)-lo,1e-9);av=(av-lo)/size*(boundhi-boundlo)+boundlo
  for direction,target in [(right,target_u),(up,target_v)]:
   direction=np.asarray(tuple(direction));values=av@direction
   av+=(np.clip(values,min(target),max(target))-values)[:,None]*direction[None,:]
  av=np.clip(av,boundlo,boundhi)
 worldverts=[Vector(v) for v in av]
 world_error=float(max(np.max(np.abs(av.min(0)-boundlo)),np.max(np.abs(av.max(0)-boundhi))))
 anchor=bpy.data.objects.new('SOURCE_ANCHOR_'+row['node'],None);collection.objects.link(anchor);anchor.parent=root;anchor.matrix_world=old.matrix_world.copy();anchor['sourceNodeId']=row['node'];anchor['sourceWorldMatrix']=list(sum((list(r) for r in old.matrix_world),[]))
 inv=anchor.matrix_world.inverted();me=bpy.data.meshes.new('Solid_'+row['node']);me.from_pydata([inv@v for v in worldverts],[],g.f);me.update()
 for m in mats:me.materials.append(m)
 for p,mi in zip(me.polygons,g.m):p.material_index=mi
 o=bpy.data.objects.new(kind.upper()+'__'+row['node'],me);collection.objects.link(o);o.parent=anchor;o.matrix_basis=Matrix.Identity(4);o['sourceNodeId']=row['node'];o['type']='semantic volumetric reconstruction';o['originalImageCatalogId']=cat
 projected_u=[v.dot(right) for v in worldverts];projected_v=[v.dot(up) for v in worldverts];err=max(abs(min(projected_u)-min(target_u)),abs(max(projected_u)-max(target_u)),abs(min(projected_v)-min(target_v)),abs(max(projected_v)-max(target_v)))
 records.append({'node':row['node'],'catalog':cat,'family':kind,'sourceAnchorUnchanged':True,'cameraBoundsError':err,'worldBoundsError':world_error,'sourceZeroThicknessAxesExpanded':thinaxes,'targetCameraWidth':tw,'targetCameraHeight':th,'worldBoundsMin':[min(v[k] for v in worldverts) for k in range(3)],'worldBoundsMax':[max(v[k] for v in worldverts) for k in range(3)],'groundContactHeight':min(v.z for v in worldverts),'inferredDepth':True,'vertices':len(g.v),'triangles':sum(len(f)-2 for f in g.f)})

# Preserve only distant scenery as a separate reference collection; not mislabeled as models.
back=bpy.data.collections.new('Distant_Backdrop_REFERENCE_not_converted');scene.collection.children.link(back)
catalogids={r['node'] for r in CAT}
for old in source.objects:
 if old.type=='MESH' and old.get('sourceNodeId') and old.get('sourceNodeId') not in catalogids and not old.hide_render:
  verts=[old.matrix_world@v.co for v in old.data.vertices];lo=min(v.z for v in verts);hi=max(v.z for v in verts)
  if hi>15 and lo>-20:
   o=old.copy();o.data=old.data;back.objects.link(o);o.parent=None;o.matrix_world=old.matrix_world.copy();o['role']='distant scenic background, not a rebuilt prop'

camdata=sourcecam.data.copy();cam=bpy.data.objects.new('LOCKED_OriginalCamera',camdata);scene.collection.objects.link(cam);cam.matrix_world=sourcecam.matrix_world.copy();scene.camera=cam
world=bpy.data.worlds.new('VolumeWorld');world.use_nodes=True;scene.world=world;bg=next(n for n in world.node_tree.nodes if n.type=='BACKGROUND');bg.inputs[0].default_value=(.45,.51,.59,1);bg.inputs[1].default_value=.7
ld=bpy.data.lights.new('VolumeSun','SUN');ld.energy=2;ld.angle=.15;sun=bpy.data.objects.new('VolumeSun',ld);scene.collection.objects.link(sun);sun.rotation_euler=(.45,-.4,-.9)
ld=bpy.data.lights.new('VolumeFill','AREA');ld.energy=16000;ld.shape='DISK';ld.size=40;light=bpy.data.objects.new('VolumeFill',ld);scene.collection.objects.link(light);light.location=(-15,15,55)
scene.render.resolution_x=1600;scene.render.resolution_y=1400;scene.render.resolution_percentage=100;scene.render.image_settings.file_format='PNG';scene.render.filepath=str(OUT/'miniwow-volumes-preview.png');scene.view_settings.view_transform='AgX'
report={'records':records,'retainedTerrainNodes':retained,'removedDuplicateOrPaintedShadowNodes':removed,'sourceNavSha256':hashlib.sha256((OUT/'original-nav-triangulation.json').read_bytes()).hexdigest(),'reconstructedInstances':len(records),'triangles':sum(r['triangles'] for r in records),'maxCameraBoundsError':max(r['cameraBoundsError'] for r in records),'maxWorldBoundsError':max(r['worldBoundsError'] for r in records),'limitations':['Depth and unseen faces are inferred; cannot claim recovered original geometry.','Zero-thickness source axes need new thickness, explicitly recorded per object.','Exact silhouette interior detail remains an artistic reconstruction, not captured 3D data.']}
(OUT/'volumetric-constraints-report.json').write_text(json.dumps(report,ensure_ascii=False,indent=2),encoding='utf8')
bpy.context.view_layer.update();bpy.ops.wm.save_as_mainfile(filepath=str(OUT/'miniwow-locked-volumes.blend'))
print({k:v for k,v in report.items() if k!='records'})
