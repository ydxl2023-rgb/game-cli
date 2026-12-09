"""Independent execution of preserved source iris fit against this review's own raw capture."""
from pathlib import Path
from PIL import Image,ImageDraw
import ast
import hashlib
import json
import numpy as np

here=Path(__file__).resolve().parent
root=here.parents[4]
case=here/'strong'
out=here/'visual-fit';out.mkdir(exist_ok=True)
source_script=root/'tools/first-battle/fidelity/exact/fit_iris.py'
tree=ast.parse(source_script.read_text(encoding='utf8'))
functions=[n for n in tree.body if isinstance(n,ast.FunctionDef) and n.name in ['rgb','fit']]
environment={'np':np,'Image':Image};exec(compile(ast.Module(body=functions,type_ignores=[]),str(source_script),'exec'),environment)
fit=environment['fit'];rgb=environment['rgb']
logs=[json.loads(x) for x in (case/'strong.jsonl').read_text(encoding='utf8').splitlines()]
begin=next(x for x in logs if 'MiniwowBattleVisualCapture' in x['args'] and 'Begin' in x['args'])
click=next(x for x in logs if x['args'][0]=='call' and 'Click' in x['args'] and any('DepartClick' in a for a in x['args']))
relative=click['time']-begin['time']
capture=Path((case/'source.txt').read_text(encoding='utf8').strip())
frames=[(float(t),name) for t,name in (row.split('\t') for row in (case/'frames.tsv').read_text(encoding='utf8').splitlines())]

def frame(t,label=None):
    stamp,name=min(frames,key=lambda row:abs(row[0]-t))
    array=rgb(capture/name,flip=True)
    if label:Image.fromarray(array.astype('uint8')).save(out/(label+'.png'))
    return stamp,array

base_time,base=frame(relative+1.2,'current-unmasked-base')
result={'method':'Reused reviewed robust smoothstep/circle fitter; independently executed on acceptance raw frames',
    'algorithmSource':str(source_script),'algorithmSha256':hashlib.sha256(source_script.read_bytes()).hexdigest(),
    'capture':str(capture),'clickRelativeCli':relative,'clockLimit':'CLI completion and raw JPG cadence do not establish pixel/frame identity',
    'baseTime':base_time,'iris':[]}
for target in [relative+1.7,relative+1.85]:
    t,pixels=frame(target,'current-iris-'+str(round(target-relative,2)))
    value=fit(base,pixels);value.update(frameTime=t,irisStartDelay=t-value['impliedProgress']-relative)
    result['iris'].append(value)

_,revealed=frame(relative+5.2)
crop=(slice(110,170),slice(30,150))
mean=float(np.mean(revealed[crop]));samples=[]
for t,name in frames:
    if relative+3.05<=t<=relative+4.5:
        value=float(np.mean(rgb(capture/name,flip=True)[crop]))/mean
        samples.append({'time':t,'relative':t-relative,'brightness':value,'rawName':name})
points=[x for x in samples if .03<x['brightness']<.97]
matrix=np.column_stack((np.array([p['brightness'] for p in points]),np.ones(len(points))))
duration,onset=np.linalg.lstsq(matrix,np.array([p['relative'] for p in points]),rcond=None)[0]
result['loading']={'onsetDelayFromCliClick':float(onset),'duration':float(duration),'crop':[30,110,120,60],
    'medianTimeResidual':float(np.median(np.abs(matrix@np.array([duration,onset])-np.array([p['relative'] for p in points])))), 'samples':samples}

times=[0,.32,.65,1.0,1.2,1.45,1.7,1.85,2.1,2.5,3.0,3.35,3.5,3.75,4.0,4.5]
atlas=Image.new('RGB',(8*180,2*420),'#222222');draw=ImageDraw.Draw(atlas);index=[]
for i,delta in enumerate(times):
    t,pixels=frame(relative+delta)
    atlas.paste(Image.fromarray(pixels.astype('uint8')).resize((180,400)),(i%8*180,i//8*420+20))
    draw.text((i%8*180+3,i//8*420+2),f'+{t-relative:.3f}s',fill='white');index.append({'tile':i+1,'delta':t-relative,'rawTime':t})
atlas.save(out/'current-transition-atlas.png');(out/'current-transition-atlas.json').write_text(json.dumps(index,indent=2),encoding='utf8')
reference=here.parent/'independent-final7-route/reference-243724ms.png'
current=case/'strong-map-items.png';roi=(0,420,110,675)
a=Image.open(reference).convert('RGB').crop(roi);b=Image.open(current).convert('RGB').crop(roi)
pair=Image.new('RGB',(220,275),'#222222');pair.paste(a,(0,20));pair.paste(b,(110,20));d=ImageDraw.Draw(pair);d.text((2,2),'Reference243.724',fill='white');d.text((112,2),'Current final12',fill='white');pair.save(out/'map-item-source-pair.png')
result['mapPair']={'reference':str(reference),'referenceSha256':hashlib.sha256(reference.read_bytes()).hexdigest(),'current':str(current),'roi':roi}
(out/'fit.json').write_text(json.dumps(result,indent=2),encoding='utf8')
print(json.dumps({'iris':[(x['irisStartDelay'],x['edgeWidth'],x['centerTopLeft']) for x in result['iris']],'loading':result['loading']|{'samples':'retained'}}))
