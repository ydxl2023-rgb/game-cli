from frames import *
from collections import Counter
c=Counter()
for m in M:
 d=root/m['run']
 for p in d.glob('click-*.json'):
  x=json.loads(p.read_bytes())
  if x['accepted'] and x['dispatched']:
   c[(tuple(a['phase'] for a in x['events']),len(set(a['frame'] for a in x['events'])))]+=1
 for p in d.glob('input-*.json'):
  if m not in (M[65],M[67]):continue
  e=json.loads(p.read_bytes())['events']; clock=json.loads((d/'capture/clock.json').read_bytes())['inputStartUnix']
  print(m['run'],p.name,e[0]['hit'],*[round((a['stamp']-621355968000000000)/1e7-clock,3) for a in [e[0],e[-1]]])
print(c)
for i,x in [(48,345),(28,237)]:
 im=Image.open('reviews/'+('48-341' if i==48 else '28-249')+'.png')
 print(i,im.crop((x,480,x+75,505)).getextrema())
