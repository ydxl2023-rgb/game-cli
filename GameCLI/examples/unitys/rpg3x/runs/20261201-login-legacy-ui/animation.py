import json,yaml,re
from pathlib import Path
run=Path('GameCLI/examples/unitys/rpg3x/runs/20261201-login-legacy-ui'); p=run/'input.json';d=json.loads(p.read_text())
s=Path('D:/Works/rpg3x/master/v0/client/client/Assets/Art/Clips/login_logo_idle.anim').read_text();body=re.sub(r'^%.*\n|^--- !u!.*\n','',s,flags=re.M); clip=yaml.safe_load(body)['AnimationClip']; curves=[]
for c in clip['m_FloatCurves']:
 prop=c['attribute'];offset=960 if prop.endswith('.x') else -152-731
 keys=[dict(time=k['time'],value=k['value']+offset,inTangent=k.get('inSlope',0),outTangent=k.get('outSlope',0),weightedMode=0,inWeight=k.get('inWeight',1/3),outWeight=k.get('outWeight',1/3),sourceTangentMode=k.get('tangentMode',0)) for k in c['curve']['m_Curve']]
 curves.append(dict(targetNodeId='LegacyLogo',component='UnityEngine.RectTransform',property=prop,sourcePath='',preWrapMode=2,postWrapMode=2,keys=keys))
d['design']['animations']=[dict(id='LegacyLogoIdle',hostNodeId='LegacyLogo',clip=dict(name='LegacyLogoIdle',curves=curves,loopTime=True,startTime=0,stopTime=3,wrapMode=0,frameRate=30),state=dict(name='LegacyLogoIdle',speed=1,default=True,cycleOffset=0,writeDefaultValues=True))]
for n in d['design']['nodes']:
 if n['id']=='LegacyLogo': n['animationHost']=True
p.write_text(json.dumps(d,ensure_ascii=False,indent=2),encoding='utf8')

