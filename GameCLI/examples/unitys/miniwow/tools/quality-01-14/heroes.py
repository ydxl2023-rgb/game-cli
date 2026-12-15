"""Verify ID-to-asset pairing (membership alone is insufficient)."""
from pathlib import Path
import csv,re,json,struct
here=Path(__file__).resolve().parent
root=here.parents[1]
client=root/'client'
s=(client/'Assets/Data/Widgets/Recruit/UIRecruitCall.prefab').read_text()
old=json.loads((here.parent/'continuous-01-14/results/recruit-assets.json').read_bytes())['heroes']
def ids(key):
    raw=bytes.fromhex(re.search('^  '+key+': ([a-f0-9]+)',s,re.M)[1])
    return [k for k, in struct.iter_unpack('<i',raw)]
def part(a,b):
    return s.split('\n  '+a+':\n',1)[1].split('\n  '+b+':',1)[0]
models=ids('modelIds')
guids=re.findall('guid: ([a-z0-9]{32})',part('models','candidatePortraits'))
frames=re.findall(r'x: ([-\d.]+)\n    y: ([-\d.]+)\n    width: ([-\d.]+)\n    height: ([-\d.]+)',part('portraitFrames','revealSizes'))
sizes=re.findall(r'{x: ([-\d.]+), y: ([-\d.]+)}',s.split('\n  revealSizes:\n',1)[1].split('\n  - {fileID',1)[0])
portraits=ids('portraitIds')
assert len(models)==len(guids)==len(old)==41 and len(portraits)==len(frames)==57
assert len(sizes)>=len(portraits)
with (here/'heroes.csv').open('w',encoding='utf-8-sig',newline='') as f:
    w=csv.writer(f)
    w.writerow(['id','pool','model','scale','portraitX','portraitY','width','height','revealWidth','revealHeight','liveAllStates'])
    for n,i in enumerate(portraits):
        name=scale=''
        if i in models:
            row=old[str(i)]
            p=client/row['path']/'Skeleton.asset'
            assert 'guid: '+guids[models.index(i)] in p.with_suffix('.asset.meta').read_text()
            name=row['model']
            scale=re.search(r'^  scale: (.+)',p.read_text(),re.M)[1]
        w.writerow([i,i in models,name,scale,*frames[n],*sizes[n],'缺证'])

