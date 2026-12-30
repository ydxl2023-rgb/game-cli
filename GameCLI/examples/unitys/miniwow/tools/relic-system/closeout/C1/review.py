from pathlib import Path
from hashlib import sha256
from graphlib import TopologicalSorter
import json,csv
here=Path(__file__).resolve().parent
base=here.parents[3]
root=base/'client/Library/GameCLI/RelicSystem'
def read(p):return json.loads(p.read_text(encoding='utf-8-sig'))
def rows(p):return list(csv.DictReader(p.read_text(encoding='utf-8-sig').splitlines()))
def digest(p):return sha256(p.read_bytes()).hexdigest()
assert __debug__
p=root/'protected-time-1519'
for x in [root/'protected-closeout-1335',p]:
 m=read(x/'manifest.json')
 for t in 'ab':
  assert digest(x/t/'miniwow.db')==m['sha256']
  assert digest(x/t/'native.json')==m['native']
 assert digest(x/'before.json')==digest(x/'after.json')==m['fields']
 v=read(x/'verified.json')
 assert v['mirrors'] and v['fields'] and v['nativeBusiness'] and all(k.startswith('unity.player_session') for k in v['changed'])
 print(x.name,m['sha256'],m['fields'],m['native'],v['changed'])
for name in ['day1','day2','day22','trial']:
 v=read(p/(name+'.json'))
 if name=='trial':assert digest(Path(v['parent']))==v['source']
 else:
  assert set(v['diff'])==({'explore.createdDayTicks'} if name!='day22' else {'explore.createdDayTicks','daily.day','relicDraw.lastDay','relicDraw.freeDay'})
  if name!='day1':assert digest(Path(v['source']))==v['original']
 print(name,v.get('diff'),v['staged'])
r=next(root.glob('recovery-7b8*'))
v=read(r/'result.json')
assert [e['exit_code'] for e in v['processes']]==[1,0,0]
assert v['processes'][0]['terminated_by_supervisor']
for k,h in v['snapshots'].items():assert digest(r/(k+'.json'))==h
s=v['snapshots']
assert s['committed']==s['restored']==s['blocked'] and s['final']==s['acknowledged']
print('recovery verified',s)
index=rows(p/'evidence-index.csv')
assert len(set(t['directory'] for t in index))==48
frames=ledgers=0
for t in index:
 d=root/t['directory']
 assert digest(d/'manifest.json')==t['manifestSha256'] and digest(d/'capture/capture.mp4')==t['movieSha256']
 a=read(d/'manifest.json')
 v=a['validation']
 assert a['capture']['status']=='closed' and v['maximumPtsErrorSeconds']==v['decodeExit']==0
 assert v['frames']==v['sourceSamples']==int(t['frames'])
 frames+=v['frames']
 h=json.loads(t['ledgerHashes'])
 assert {x.name:digest(x) for x in d.glob('ledger-*.json')}==h
 ledgers+=len(h)
print(len(index),'movies',frames,'frames',ledgers,'ledgers')
for x in [*root.glob('closeout-*-errors.json'),root/'time-normal-errors.json',root/'time-compile-errors.json']:
 assert read(x)['data']['totalCount']==0
 print(x.name,0)
assert read(root/'time-compile.json')['data']['isCompiling']==False
profiles=read(root/'time-symbols.json')['profiles']
assert len(profiles)==5
for v in profiles:
 assert not v['issues'] and v['statistics']=={'files':703,'systems':22}
 print(v['symbols'],v['statistics'])
b=Path((p/'build-path.txt').read_text(encoding='utf-8-sig').strip())
m=read(b/'inputs.json')['map']
members=[y for x in m.values() for y in x]
assert len(m)==109 and len(members)==len(set(members))==8564
assert len(m['miniwow_ui_relic'])==152
graph={x['bundle']:set(filter(None,x['direct'].split(' | '))) for x in rows(b/'bundle-dependencies.csv')}
assert set(graph)==set(m)
closed={}
for n in TopologicalSorter(graph).static_order():
 closed[n]={n}.union(*(closed[i] for i in graph[n]))
sizes={k:(b/'bundles'/k).stat().st_size for k in m}
for x in rows(here.parent/'resources/postfix/verified-build.csv'):
 n=x['bundle']
 assert digest(b/'bundles'/n)==x['sha256']
 assert sum(sizes[k] for k in closed[n])==int(x['closure'])
 if n.startswith('miniwow_shared_') or n=='miniwow_ui_common':assert 'miniwow_ui_relic' not in closed[n]
print('Android',len(graph),len(members),sorted(closed['miniwow_ui_relic']))
assert read(base/'client/Assets/Data/Jsons/Excels/TaskChapterConfig.bytes')['data']['113']['NextChapterID']==0
print('113 next=0')
for t in rows(here.parent/'resources/postfix/source-hashes.csv'):
 assert digest(base/'client'/t['asset'])==t['sha256'],t
print('source hashes current')
from itertools import groupby
for group in [152550]:
 u=next(root.glob('window-20261230-'+str(group)+'-*'))
 for key,g in groupby(read(u/'guide.json'),lambda x:x['target']):
  values=list(g)
  print(key,len(values),sum(s['blocked'] for s in values),round(values[0]['ready']-values[0]['time'],3))
for t in index:
 if t['directory'][16:22] in ('152550','152637','153340','153421','153228','134737','133705','134915','135734'):
  print(t['directory'],[(round(a,3),b,c) for a,b,c,_ in json.loads(t['clicks'])])
