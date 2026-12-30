import sys
sys.path.insert(0,'reviews')
from frames import *
from collections import Counter
from PIL import ImageStat
frozen=json.load(open('R2.json',encoding='utf8'))['files']
c=Counter()
with open('reviews/media2/checked.csv','x',newline='') as out:
 w=csv.writer(out); w.writerow(['id','run','frames','maxDelta','clicks','success','ledger'])
 for i,m in enumerate(M):
  d=root/m['run'];f=d/'capture'
  ts=[float(x.split()[0]) for x in (f/'video-timestamps.tsv').read_text().splitlines()]
  assert len(ts)==int(m['frames']) and all(a<b for a,b in zip(ts,ts[1:]))
  h=[x for x in H if x['run']==d.name];l=[x for x in L if x['run']==d.name]
  for p in [f/'capture.mp4',f/'video-timestamps.tsv',f/'clock.json']+[d/x['request'] for x in h]+[d/x['file'] for x in l]:
   assert sha(p)==frozen[p.as_posix()[6:]]
  assert sha(f/'capture.mp4')==m['video'] and sha(f/'video-timestamps.tsv')==m['pts']
  for r in l:
   assert sha(d/r['file'])==r['sha256']
   t=json.loads(json.loads((d/r['file']).read_bytes())['task.taskcollectionentity.chapterid'])
   assert str(t['chapterId'])==r['chapter'] and all(r[str(x['id'])]==str(x['progress'])+'/'+str(x['status']) for x in t['tasks'] if str(x['id']) in r)
  for r in h:
   x=json.loads((d/r['request']).read_bytes())
   assert (x['accepted'] and x['dispatched'])==(r['ok']=='True')
   if r['ok']=='True':
    z=(x['stamp']-621355968000000000)/1e7-json.loads((f/'clock.json').read_bytes())['inputStartUnix']
    assert bisect.bisect_right(ts,z)-1==int(r['frame']) and x['handler']==r['handler'] and x['hit']==r['hit']
    c[(tuple(a['phase'] for a in x['events']),len(set(a['frame'] for a in x['events'])))]+=1
  w.writerow([i,d.name,len(ts),max(b-a for a,b in zip(ts,ts[1:])),len(h),sum(x['ok']=='True' for x in h),len(l)])
print(c,len(L),len(H),sum(int(m['frames']) for m in M))
for p in sorted(Path('reviews/media2/70').glob('*.png')):
 a=Image.open(p).crop((345,480,420,505)).convert('RGB')
 print(p,a.getextrema(),ImageStat.Stat(a).mean)
