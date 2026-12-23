from pathlib import Path
import hashlib,csv,json,shutil,sys
b=Path(__file__).resolve().parent
p=b.parents[1];m=p.parents[1];a=p/'phase1-game/p123a'
r=b/'raw'
def sha(f):
 with f.open('rb') as h:return hashlib.file_digest(h,'sha256').hexdigest()
def rows(f):return list(csv.DictReader(f.open(encoding='utf-8-sig')))
def save(name,x):
 with (r/name).open('x') as f:json.dump(x,f,indent=1)
def main(label):
 data={}
 for name,root,dirs in [('project',m/'client','LocalPackages Assets Packages ProjectSettings'),('maintenance',m.parent/'development/client','LocalPackages')]:
  x=data[name]={}
  for dr in dirs.split():
   for f in (root/dr).rglob('*'):
    if not f.is_file() or '.git' in f.parts:continue
    k=f.relative_to(root).as_posix();x[k]=sha(f)
    if label=='before' and (k.startswith(('LocalPackages/com.oathx','Assets/Scripts/')) or f.name=='package.json'):
     t=r/'mirror'/name/k;t.parent.mkdir(exist_ok=True,parents=True);shutil.copyfile(f,t);assert sha(t)==x[k]
  save(name+label+'.json',x)
  y=json.loads((a/(name+'final.json')).read_bytes())
  diff=[k for k in y.keys()|x.keys() if x.get(k)!=y.get(k)]
  print(name,len(x),len(diff),diff[:10],flush=True)
  save(name+label+'Diff.json',diff)
 if label!='before':return
 for file in ['packages-final','changes','builds','manifest','cfg','async']:
  folder={'cfg':b.parent/'cfg23a','async':b.parent/'async23a'}.get(file,a)
  records=rows(folder/({'cfg':'manifest','async':'hashes'}.get(file,file)+'.csv'));bad=[]
  for row in records:
   k=row.get('path',row.get('file'))
   if file=='packages-final':ok=all(data[n].get('LocalPackages/'+k,'')==row[c] for n,c in [('project','productNow'),('maintenance','developmentNow')])
   elif file=='changes':ok=data['project'].get(k,'')==row['after']
   else:
    f=folder/k
    if file=='builds':f=Path('D:/mwp123a')/row['build']/k
    if file=='async' and not f.exists():f=Path('D:/mwasync23a')/k
    ok=f.is_file() and sha(f)==row['sha256']
   if not ok:bad.append(k)
  print(file,len(records),len(bad),bad[:5],flush=True);save(file+'Bad.json',bad)
if __name__=='__main__':main(sys.argv[1])
