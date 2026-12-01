"""Restore the original arrow Transform tracks from Unity streamed curve coefficients."""
import json,struct,math
from pathlib import Path
OUT=Path(__file__).parent
ROOT=OUT.parents[1]
source=ROOT/'extracted-resources/assets/data/effects/anim/ui_jiantou_ani.anim.json'
d=json.loads(source.read_text(encoding='utf8'))
words=d['m_MuscleClip']['m_Clip']['data']['m_StreamedClip']['data']
b=struct.pack('<'+'I'*len(words),*words)
tracks=[[] for _ in range(10)]
offset=0
while offset<len(b):
    time,count=struct.unpack_from('<fi',b,offset);offset+=8
    for _ in range(count):
        index,*coeff=struct.unpack_from('<i4f',b,offset);offset+=20
        tracks[index].append((time,coeff))
end=max(t for track in tracks for t,c in track if math.isfinite(t) and t>=0)
assert end<10
curves=[]
times=sorted(set([round(i/240,6) for i in range(math.ceil(end*240))]+[end]))
for index in range(10):
    values=[]
    for t in times:
        start,c=max((x for x in tracks[index] if x[0]<=t+1e-7),key=lambda x:x[0])
        dt=0 if start<0 else max(0,t-start)
        values.append(((c[0]*dt+c[1])*dt+c[2])*dt+c[3])
    keys=[]
    for i,(t,v) in enumerate(zip(times,values)):
        incoming=(v-values[i-1])/(t-times[i-1]) if i else 0
        outgoing=(values[i+1]-v)/(times[i+1]-t) if i+1<len(times) else 0
        keys.append(dict(time=t,value=v,inSlope=incoming,outSlope=outgoing,inWeight=0,outWeight=0,weightedMode=0,tangentMode=0))
    path = '' if index<6 else 'ui_glow'
    component = 'Transform' if index<6 else 'ParticleSystemRenderer'
    prop = ('m_LocalPosition.' if index<3 else 'm_LocalScale.')+'xyz'[index%3] if index<6 else 'material._AddColor.'+'rgba'[index-6]
    curves.append(dict(path=path,component=component,property=prop,
                       preWrapMode=1,postWrapMode=1,keys=keys))
(OUT/'arrow-animation.json').write_text(json.dumps(dict(schemaVersion='animation-clip/1',frameRate=30,loop=True,curves=curves)),encoding='utf8')
print(json.dumps(dict(duration=end,tracks=len(curves),source=str(source.relative_to(ROOT)))))
