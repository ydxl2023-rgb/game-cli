"""Author both bank meshes in the chest pivot. Keep the original collider and NPC transforms."""
from pathlib import Path
import math,re,struct
root=Path(__file__).resolve().parents[2]/'client/Assets/Models/Miniwow'
out=root/'Repaired'
base=(root/'Optimized/chest_832.asset').read_text()
def build(name,guid,vertices,indices):
    data=base.replace('chest_832',name)
    points=list(zip(*[v[:3] for v in vertices]))
    def bounds(sign):
        return '{'+', '.join(k+': '+str((max(a)+sign*min(a))/2) for k,a in zip('xyz',points))+'}'
    raw=b''.join(struct.pack('<12f',*v) for v in vertices)
    for k,v in [('m_Center',bounds(1)),('m_Extent',bounds(-1)),('indexCount',len(indices)),('vertexCount',len(vertices)),('m_VertexCount',len(vertices)),('m_DataSize',len(raw)),('_typelessdata',raw.hex()),('m_IndexBuffer',struct.pack('<%dH'%len(indices),*indices).hex())]:
        data=re.sub(k+': .*',k+': '+str(v),data)
    (out/(name+'.asset')).write_text(data)
    (out/(name+'.asset.meta')).write_text(re.sub('guid: .*','guid: '+guid,(root/'Optimized/chest_832.asset.meta').read_text()))
vertices=[];indices=[]
for model,offset in [('chest_832',(0,0,0)),('barrel_820',(-1.2514305,2.20883556,-3.82415966))]:
    data=(root/'Optimized'/(model+'.asset')).read_text()
    raw=lambda k:bytes.fromhex(re.search(k+': ([0-9a-f]+)',data)[1])
    indices.extend(i+len(vertices) for i, in struct.iter_unpack('<H',raw('m_IndexBuffer')))
    for v in struct.iter_unpack('<12f',raw('_typelessdata')):
        vertices.append(tuple(v[i]+offset[i] for i in range(3))+v[3:])
build('BankRestored','937a45c88b3d40819c27e3b7dc07a41b',vertices,indices)
prefab=(root/'Props/Firewood.prefab').read_text().split('--- !u!1 &6942251251965398623')[0]
prefab=prefab.replace('Firewood','Bank_repaired').replace('543209555c9424c4280ab8b3132ef576','937a45c88b3d40819c27e3b7dc07a41b').replace('c876a401840bde14586f344904bff215','cf707b56999371141804a01b2dffc678')
(out/'Bank_repaired.prefab').write_text(prefab.replace('m_Children:\n  - {fileID: 1186997850216958285}','m_Children: []'))
(out/'Bank_repaired.prefab.meta').write_text(re.sub('guid: .*','guid: 18664ae13330484f858244f4bf4108cd',(root/'Props/Firewood.prefab.meta').read_text()))
vertices=[];indices=[]
def plank(x,y,z,w,h,d,angle,tilt,color):
    a,t=map(math.radians,(angle,tilt))
    def rot(u,v,q):
        u,v=u*math.cos(t)-v*math.sin(t),v*math.cos(t)+u*math.sin(t)
        return (u*math.cos(a)-q*math.sin(a),v,q*math.cos(a)+u*math.sin(a))
    for j in range(3):
        for sign in [-1,1]:
            n=[0]*3;n[j]=sign
            i=len(vertices)
            for b,c in [(1,1),(-1,1),(-1,-1),(1,-1)]:
                p=n[:];p[(j+1)%3]=b;p[(j+2)%3]=sign*c
                dx,dy,dz=rot(p[0]*w/2,p[1]*h/2,p[2]*d/2)
                vertices.append((x+dx-.75302,y+dy+.20252,z+dz-.82129,*rot(*n),*rot(*[int(k==(j+1)%3) for k in range(3)]),1,(color+.5)/32,.5))
            indices.extend(i+k for k in [0,1,2,0,2,3])
# Splintered chest, broken rim, fallen iron bands and loose timber.
for z in [-.68,.65]:
    plank(0,.15,z,2,.30,.14,0,0,4)
for x in [-.93,.93]:
    plank(x,.20,0,1.24,.4,.15,90,0,16)
    plank(x,.44,-.55,.16,.87,.16,0,6*x,4)
for args in [(-.47,.42,-.66,1.04,.22,.15,0,-7,16),(.56,.47,-.66,.8,.20,.13,0,14,3),(.04,.50,.03,2.04,.19,.36,24,-15,16),(-.16,.63,.1,1.67,.15,.31,-38,16,3),(.25,.50,.43,.93,.12,.21,-14,8,4),(.83,.19,-1.41,.82,.32,.62,23,0,4),(1.21,.17,-1.55,.8,.19,.27,78,14,16),(1.05,.37,-1.25,.87,.09,.15,24,-23,9),(.44,.13,-1.02,.55,.19,.32,-23,0,14),(-.7,.18,.31,.45,.34,.37,17,0,9),(.03,.13,.09,.63,.18,.22,-21,0,8)]:
    plank(*args)
build('BankRuins','48da5606f74046168925d223667332f6',vertices,indices)
