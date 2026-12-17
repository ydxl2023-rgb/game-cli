"""Read the five alpha curves of the shipped notification and compare every key to the decoded transition."""
from pathlib import Path
import re, json,hashlib
base=Path(__file__).resolve().parents[3]
source=base/'tools/prebattle-fidelity/TaskFinishTips-animation-source.json'
clip=base/'client/Assets/Data/Widgets/Task/Finish/TaskFinish.anim'
items=json.loads(source.read_bytes())['transitions'][0]['items']
text=clip.read_text(encoding='utf-8')
for p in [source,clip]:
    print(p.name,hashlib.sha256(p.read_bytes()).hexdigest())
for target,name in enumerate(['ScrollBackground','Badge','TaskIcon','Check','Title']):
    part=text.split('    attribute: m_Color.a\n    path: '+name+'\n')[0].split('    curve:')[-1]
    points=re.findall(r'time: (\S+)\s+value: (\S+)',part)
    assert len(points)==601,(name,len(points))
    delta=[]
    for index,(time,alpha) in enumerate(points):
        t=index/240
        assert abs(float(time)-t)<1e-6
        step=max((i for i in items if i['kind']==4 and i['target']==target and i['time']<=t+1e-7),key=lambda i:i['time'])
        value=step['start']
        if 'duration' in step:
            assert step['ease']==5
            x=min(1,(t-step['time'])/step['duration'])
            value+=(step['end']-value)*(1-(1-x)**2)
        delta.append(abs(float(alpha)-value))
    print(name,len(points),max(delta),'first alpha>0',next(t for t,a in points if float(a)>0))
    assert max(delta)<1e-5
