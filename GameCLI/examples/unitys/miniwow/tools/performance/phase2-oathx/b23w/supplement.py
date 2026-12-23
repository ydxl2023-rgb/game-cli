import sys,json
from suite import *
from pairs import eligible,compare
def fill(left,right,source,final):
 def read(prefix):
  return {f.name:key for f in sorted(root.glob(prefix+'*')) if f.name[len(prefix):].isdigit() and (f/'verified.json').exists() and (key:=eligible(f.name,{})) and key[0]==source[0]}
 x=read(left);y=read(right)
 for attempt in range(14):
  free=list(y.values());n=0
  for k in x.values():
   if k in free:free.remove(k);n+=1
  if n>=3:break
  before=len(x)<len(y) or (len(x)==len(y) and len(x)%2==0)
  prefix,mode,group=(left,source,x) if before else (right,final,y)
  tag=prefix+str(1+max([int(f.name[len(prefix):]) for f in root.glob(prefix+'*') if f.name[len(prefix):].isdigit()] or [0]))
  play(tag,mode,'paired')
  if key:=eligible(tag,{}):group[tag]=key
 compare(left,right)
if __name__=='__main__':
 jobs=sys.argv[1:]
 if 'reload' in jobs and not (root/'sqltrade2').exists():
  invoke('sql/player.py','sqltrade+2')
 for job in jobs:
  try:
   if job=='reload':
    play('finalvideo','YV','cinema')
    play('finalcontrol','TA','cinema')
    extra=b/'sql/extra-jobs.txt'
    if extra.exists():
     for tag in extra.read_text(encoding='utf-8-sig').splitlines():
      if tag.strip():
       invoke('sql/player.py',tag.strip())
    for n in ['30','100']:
     play('final'+n,'Y6','ui'+n)
     invoke(a/'A2/ownership.py',str(root/('final'+n)),n,str(b/('final'+n)))
    invoke('refs.py','final')
    play('reload','Y2','reload')
    play('finalowner','Y3','widget')
    play('finalerror','Y3','widgeterror')
    invoke('reclaim.py')
   elif job=='normal':fill('sync','candidate','YW','Y6')
   elif job=='diag':fill('meter','instrument','YN','YD')
   elif job=='business':
    for tag,mode,scenario,case in [('finalup','YL','improve','chapter-113'),('finalup','YL','recheck','restart'),('finalquest','Y6','task','late'),('finalquest','Y6','quick','restart'),('finaldeal','Y6','deal','trade'),('finaldeal','Y6','quick','restart'),('finalearly','Y6','quick','chapter-1'),('finalmid','Y6','quick','chapter-10')]:play(tag,mode,scenario,case)
    invoke('check_service.py','finalup')
   elif job=='alloc':
    for i in (2,3):
     for tag,mode in [('cfgallocs','C5'),('cfgallocn','N4')]:play(tag+str(i),mode,'boot')
   else:raise ValueError(job)
  except Exception:
   import traceback
   traceback.print_exc()
   if any(p.name()=='Audit.exe' for p in psutil.process_iter()):raise
