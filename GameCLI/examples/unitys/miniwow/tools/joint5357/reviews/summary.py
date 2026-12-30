from frames import *
import itertools
print(sum(int(x['frames']) for x in M),sum(float(x['seconds']) for x in M),max(float(x['maxInterval']) for x in read('reviews/review')))
for i in [7,65,67]:
 d=root/M[i]['run']
 for p in d.glob('input-*.json'): print(i,p.name,p.read_text()[:180])
 for p in d.glob('inset-*.json'): print(i,p.name,p.read_text()[:180])
for i,m in enumerate(M):
 l=[x for x in L if x['run']==m['run']]
 if not l:continue
 start=l[0];end=l[-1]
 if i in [6,32,38,39,47,63,64,65,66,67] or any(start[str(k)]!=end[str(k)] for k in range(64221,64228)):
  print(i,start['chapter'],start['gold'],start['receipts'],end['gold'],end['receipts'],' '.join(k+'='+','.join(x for x,g in itertools.groupby(y[k] for y in l)) for k in list(start)[5:13] if i in [6,47,63,64,65,66,67] or start[k]!=end[k]))
