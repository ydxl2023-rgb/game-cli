"""Decode original construction tool animation, including visibility and sorting tracks."""
import json,struct,math,zlib
from pathlib import Path
out=Path(__file__).parent
root=out.parents[1]
d=json.loads((root/'extracted-resources/assets/data/effects/anim/e_jianzhu_jiesuo_priest_smoke_1.anim.json').read_text())
paths={}
def visit(n,path=''):
    paths[zlib.crc32(path.encode())]=path
    for c in n['children']:visit(c,path+'/'+c['name'] if path else c['name'])
visit(json.loads((out/'smoke-source.json').read_text())[0])
clip=d['m_MuscleClip']['m_Clip']['data'];stream=clip['m_StreamedClip'];count=stream['curveCount']
tracks=[[] for _ in range(count)];b=struct.pack('<'+'I'*len(stream['data']),*stream['data']);offset=0
while offset<len(b):
    t,n=struct.unpack_from('<fi',b,offset);offset+=8
    for _ in range(n):
        i,*coeff=struct.unpack_from('<i4f',b,offset);offset+=20
        tracks[i].append((t,coeff))
end=d['m_MuscleClip']['m_StopTime'];times=sorted(set([round(i/240,6) for i in range(math.ceil(end*240))]+[end]))
curves=[];index=0
for binding in d['m_ClipBindingConstant']['genericBindings']:
    tid=binding['typeID'];attr=binding['attribute']
    if tid==4:
        names=[{1:'m_LocalPosition',3:'m_LocalScale',4:'localEulerAnglesRaw'}[attr]+'.'+axis for axis in 'xyz'];component='Transform'
    else:
        names=[{2086281974:'m_IsActive',304273561:'m_Color.a',555744692:'m_FlipX',3762991556:'m_SortingOrder'}[attr]];component={1:'GameObject',212:'SpriteRenderer'}[tid]
    for prop in names:
        values=[]
        for t in times:
            if index>=count:v=clip['m_ConstantClip']['data'][index-count]
            else:
                start,c=max((x for x in tracks[index] if x[0]<=t+1e-7),key=lambda x:x[0]);dt=0 if start<0 else max(0,t-start)
                v=((c[0]*dt+c[1])*dt+c[2])*dt+c[3]
            values.append(v)
        keys=[]
        discrete=prop in ('m_IsActive','m_FlipX','m_SortingOrder')
        for i,(t,v) in enumerate(zip(times,values)):
            incoming=(v-values[i-1])/(t-times[i-1]) if i and not discrete else 0
            outgoing=(values[i+1]-v)/(times[i+1]-t) if i+1<len(times) and not discrete else 0
            keys.append(dict(time=t,value=v,inSlope=incoming,outSlope=outgoing,inWeight=0,outWeight=0,weightedMode=0,tangentMode=103 if discrete else 0))
        curves.append(dict(path=paths[binding['path']],component=component,property=prop,preWrapMode=1,postWrapMode=1,keys=keys));index+=1
assert index==count+len(clip['m_ConstantClip']['data'])
(out/'smoke-animation.json').write_text(json.dumps(dict(schemaVersion='animation-clip/1',frameRate=60,loop=False,curves=curves)))
print(dict(curves=index,duration=end))
