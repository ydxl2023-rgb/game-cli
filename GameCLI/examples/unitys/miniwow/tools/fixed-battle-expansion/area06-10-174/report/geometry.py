from pathlib import Path as P
import math,re,json,hashlib,struct,collections
w=P('client/Library/GameCLI/Fixed174')
a=P('client/Library/GameCLI/DFIX174Assets')
ui=P('client/Assets/Data/Widgets/Battle/UIFight.prefab')
def read(p):return json.loads(p.read_bytes())
def keyvals(s,k):return re.search('^  '+k+':\n((?:  - .+\n)+)',s,re.M)[1].splitlines()
def ids(s,k):return [x[0] for x in struct.iter_unpack('<i',bytes.fromhex(re.search('^  '+k+': (.+)$',s,re.M)[1]))]
def nearly(x,y):return math.isclose(x,y,abs_tol=1e-6,rel_tol=1e-6)
def meta(p):return re.search(r'guid: (\w+)',P(str(p)+'.meta').read_text())[1]
issues=[]
sample=read(w/'fixed-expansion-sample.json')['result']['skeletons']
bounds={m['model']:m for m in read(a/'bounds.json')['models']}
data=read(a/'bindings.json')
model=read(P('client/Assets/Data/Jsons/Excels/FightModelConfig.bytes'))['data']
play=read(P('client/Assets/Data/Jsons/Excels/FightPlayConfig.bytes'))['data']
s=ui.read_text()
paths=keyvals(s,'roomPaths');prefabs=keyvals(s,'stageRooms')
assert len(paths)==len(set(paths))==len(prefabs)
for p,ref in zip(paths,prefabs):assert meta(P('client')/p[4:]) in ref
for path,item in sample.items():
 name=path.split('/')[-2];b=bounds[name];binary=P('client/Assets/Data/Scenes/FirstBattle')/name/(name+'.skel.bytes')
 assert hashlib.sha256(binary.read_bytes()).hexdigest()==b['binarySha256']
 if set(item)!={c['name'] for c in b['clips']}:issues.append((name,'clipNames'))
 for c in b['clips']:
  if not nearly(c['duration'],item[c['name']]['duration']) or c['events']!=item[c['name']]['events']:issues.append((name,'clip',c['name']))
for key,rows in data['rooms'].items():
 path='Assets/Data/Scenes/Battle/'+key+'.prefab'; p=P('client')/path;s=p.read_text()
 assert '  - '+path in paths
 modelIds=ids(s,'nativeModelIds'); textIds=ids(s,'textModelIds')
 keys={'textPoints':'text','footPoints':'foot','upPoints':'up','buffPoints':'center','nativeMeshPositions':'position','nativeMeshScales':'scale','nativeMeshRotations':'rotation'}
 for k,source in keys.items():
  values=keyvals(s,k);indices=modelIds if k.startswith('native') else textIds
  assert len(values)==len(indices)
  for v in rows:
   target=(v['mesh'] if k.startswith('native') else v)[source]
   val=values[indices.index(v['id'])]
   if not all(nearly(float(re.search(axis+': ([^, }]+)',val)[1]),x) for axis,x in target.items()):issues.append((key,k,v['id']))
 for v in rows:
  m=model[str(v['id'])];b=bounds[v['model']]
  actual=b['bounds'][3]*v['mesh']['scale']['y']
  if not nearly(m['DisplayHeight'],actual):issues.append((key,v['id'],'height',m['DisplayHeight'],actual))
  for pid in [m['AttackPlayID'],m['SkillPlayID']]:
   if pid and not set(play[str(pid)]['AnimationClips'])<={c['name'] for c in b['clips']}:issues.append((key,'clip',v['id'],pid))
out=dict(pagePaths=len(paths),models=len(sample),motions=sum(len(c) for c in sample.values()),eventCount=sum(len(c['events']) for clips in sample.values() for c in clips.values()),issues=issues)
print(str(out)[:680])
(w/'review/geometry.json').write_text(json.dumps(out,indent=1))

