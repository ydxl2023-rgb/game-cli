"""Translate the recovered click transition to sampled Unity curves and original sprites."""
import json, math, hashlib
from pathlib import Path
OUT=Path(__file__).parent
ROOT=OUT.parents[1]
source=json.loads((OUT/'original-animation.json').read_text(encoding='utf8'))
items=source['transitions'][0]['items']
duration=max(i['time']+i.get('duration',0) for i in items)
def ease(item,t):
    if item['ease']==5: return 1-(1-t)**2
    if item['ease']==20: return math.sqrt(1-(t-1)**2)
    if item['ease']==31:
        _,_,x1,y1,x2,y2=item['customEase'][0]['values']
        lo,hi=0.,1.
        for _ in range(32):
            u=(lo+hi)/2; x=3*(1-u)**2*u*x1+3*(1-u)*u*u*x2+u**3
            if x<t: lo=u
            else: hi=u
        return 3*(1-u)**2*u*y1+3*(1-u)*u*u*y2+u**3
    raise ValueError(item['ease'])
def sample(target,kind,axis,t):
    relevant=[i for i in items if i['target']==target and i['kind']==kind and i['time']<=t+1e-8]
    item=max(relevant,key=lambda i:i['time'])
    def val(v):
        if isinstance(v,dict):v=v['value']
        return v[axis] if isinstance(v,list) else v
    a=val(item['start'])
    if 'duration' not in item:return a
    k=ease(item,min(1,max(0,(t-item['time'])/item['duration'])))
    return a+(val(item['end'])-a)*k
times=sorted(set([0,duration]+[min(duration,i/240) for i in range(math.ceil(duration*240))]+
                 [i['time'] for i in items]+[i['time']+i.get('duration',0) for i in items]))
times=sorted(set(round(t,6) for t in times))
curves=[]
def curve(path,component,prop,values):
    keys=[]
    for index,(t,v) in enumerate(zip(times,values)):
        before=(v-values[index-1])/(t-times[index-1]) if index else 0
        after=(values[index+1]-v)/(times[index+1]-t) if index+1<len(times) else 0
        keys.append(dict(time=t,value=v,inSlope=before,outSlope=after,inWeight=0,outWeight=0,weightedMode=0,tangentMode=0))
    curves.append(dict(path=path,component=component,property=prop,preWrapMode=1,postWrapMode=1,keys=keys))
for target,name in enumerate(['PointRing','PointGlow','Finger']):
    for axis in range(2):
        curve(name,'RectTransform','m_LocalScale.'+'xy'[axis],[sample(target,2,axis,t) for t in times])
    if target<2:
        curve(name,'UnityEngine.UI.Image','m_Color.a',[sample(target,4,0,t) for t in times])
    else:
        curve(name,'RectTransform','m_AnchoredPosition.x',[sample(2,0,0,t)-132+.28 for t in times])
        curve(name,'RectTransform','m_AnchoredPosition.y',[147-sample(2,0,1,t) for t in times])
        for prop,value in [('m_SizeDelta.x',140),('m_SizeDelta.y',136),('m_Pivot.x',.002),('m_Pivot.y',1),
                           ('localEulerAnglesRaw.z',0)]:
            curve(name,'RectTransform',prop,[value]*len(times))
(OUT/'click-animation.json').write_text(json.dumps(dict(schemaVersion='animation-clip/1',frameRate=60,loop=True,curves=curves)),encoding='utf8')
layout=json.loads((OUT/'finger.json').read_text())
nodes=layout['nodes'][0]['children']
nodes[:]=[nodes[0]]
manifest=json.loads((OUT/'finger.materials.json').read_text())
manifest['assets']=manifest['assets'][:1]
for name,asset,color in [('PointRing','ef_tex_aperture_05','#FFB517'),('PointGlow','ef_tex_glow_04','#A06C00')]:
    nodes.append(dict(id=name,name=name,element='Image',rect=dict(x=485.5,y=906,width=109,height=108),children=[]))
    manifest['assets'].append(dict(id=name,file='../../extracted-resources/fairygui/Guide/Images/'+asset+'.png',
        path='Assets/Data/Widgets/Task/Images/'+asset+'.png',usedBy=[name]))
(OUT/'finger-animated.json').write_text(json.dumps(layout),encoding='utf8')
(OUT/'finger-animated.materials.json').write_text(json.dumps(manifest),encoding='utf8')
imports=[]
for asset in manifest['assets']:
    path=(OUT/asset['file']).resolve()
    imports.append(dict(source=str(path.relative_to(ROOT)),destination=asset['path'],
                        sha256=hashlib.sha256(path.read_bytes()).hexdigest(),use=asset['usedBy']))
(OUT/'animation-imports.json').write_text(json.dumps(imports,indent=2),encoding='utf8')
print(json.dumps(dict(duration=duration,curves=len(curves),keysPerCurve=len(times))))
