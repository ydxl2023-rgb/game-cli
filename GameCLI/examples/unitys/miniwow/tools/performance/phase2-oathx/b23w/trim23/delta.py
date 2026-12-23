"""Compare R24 to the preserved G6 delivery. Does not restore or stage any file."""
import csv,hashlib,difflib,json,subprocess
from pathlib import Path
from collections import Counter
here=Path(__file__).resolve().parent
b=here.parent
raw=here/'raw'
def sha(f):
 with f.open('rb') as stream:return hashlib.file_digest(stream,'sha256').hexdigest()
def read(f):return json.loads(f.read_text(encoding='utf-8-sig'))
def main():
 inputs=read(b/'raw/R24-inputs.json')
 changes=[]
 for side,name in [('project','miniwow'),('maintenance','development')]:
  root=b.parents[4]/name/'client'
  patch=[]
  for entry in csv.DictReader((b/'sources.csv').open()):
   if entry['side']!=side:continue
   k=entry['path']
   before=raw/'before'/side/k
   after=root/k
   assert sha(before)==entry['candidate']
   if side=='project':assert inputs[k]==sha(after)
   if sha(before)==sha(after):continue
   assert k.startswith('LocalPackages/com.oathx.widget')
   diff=list(difflib.diff_bytes(difflib.unified_diff,before.read_bytes().splitlines(True),after.read_bytes().splitlines(True),('a/'+k).encode(),('b/'+k).encode()))
   patch.extend(line if line.endswith(b'\n') else line+b'\n\\ No newline at end of file\n' for line in diff)
   add,remove=[sum(line.startswith(prefix) for line in diff[2:]) for prefix in (b'+',b'-')]
   changes.append([side,k,add,remove,sha(before),sha(after)])
  path=raw/(side+'.patch')
  path.write_bytes(b''.join(patch))
  subprocess.run(['git','apply','--reverse','--check','--no-index',str(path)],cwd=root,check=True)
  subprocess.run(['git','diff','--check','--',*[v[1] for v in changes if v[0]==side]],cwd=root,check=True)
  print(side,[(Path(k).stem,a,d) for which,k,a,d,*_ in changes if which==side])
 with (here/'changes.csv').open('w',newline='') as f:
  out=csv.writer(f);out.writerow(['side','path','added','removed','G6','R24']);out.writerows(changes)
 for kind in ('code','architecture'):
  def issues(path):
   return Counter((i['file'],i['rule'],i['message'],i['severity']) for i in read(path)['issues'])
  old=issues(b/'raw'/('accepted-'+kind+'.json'))
  new=issues(raw/('r24-'+kind+'.json'))
  assert new==old
  print(kind,len(list(new.elements())))
 for kind,n in [('pages',48),('bindings',68)]:
  log=(raw/(kind+'-final.log')).read_text(encoding='utf-8-sig').splitlines()
  assert sum(row.startswith('PASS ') for row in log)==n
 for tag in ['R24Checks','R24Film']:
  variant=read(b/'raw'/(tag+'-inputs.json'))
  assert all(inputs[k]==v for k,v in variant.items() if k.startswith('Assets/Scripts/'))
  for dll in ['Oathx.Widget','Oathx.Widget.Extension']:
   assert sha(Path('D:/mwb23w')/tag/'Audit_Data/Managed'/(dll+'.dll'))==inputs[dll+'.dll']
if __name__=='__main__':main()
