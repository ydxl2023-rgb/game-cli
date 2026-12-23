"""Archive only whitelisted telemetry. Never copy preferences, databases or SQL inputs."""
from protect import *
from zipfile import ZipFile, ZIP_DEFLATED
import re
def files(folder):
 for f in sorted(folder.rglob('*')):
  if not f.is_file() or f.is_symlink():continue
  if any(x!='previous' for x in f.relative_to(folder).parts[:-1]):continue
  if re.fullmatch(r'(cache|objects|pending|owners|warm|bundles|micro|refs)\d+\.tsv|(?:game.*\.mp4|game\.log|(?:frames|commands|spans|timing|important)\.bin|(?:notes|steps|map|events|pts|startup|tables|sql|results|checks|state|statements|recovery|ledger)\.tsv|(?:thread|threads|os|system|foreground|rounds|sql|original)\.csv|(?:verified|hashes|names|launch|provenance|failure|round\d+)\.json)',f.name):yield f
def archive(folder):
 target=r/'runs'/(folder.name+'.zip')
 target.parent.mkdir(exist_ok=True)
 if not target.exists():
  with ZipFile(target,'x',compression=ZIP_DEFLATED,compresslevel=2,allowZip64=True) as z:
   for f in files(folder):z.write(f,f.relative_to(folder).as_posix())
 with ZipFile(target) as z:
  assert sorted(z.namelist())==sorted(f.relative_to(folder).as_posix() for f in files(folder))
  for f in files(folder):
   name=f.relative_to(folder).as_posix()
   with z.open(name) as h:check=hashlib.file_digest(h,'sha256').hexdigest()
   assert check==sha(f),f
   yield [folder.name,name,f.stat().st_size,check]
 yield [folder.name,target.relative_to(b).as_posix(),target.stat().st_size,sha(target)]
if __name__=='__main__':
 root=Path('C:/MWB23w')
 data=[]
 for d in sorted(root.iterdir()):
  if not d.is_dir() or d.name=='protected' or not (d/'launch.json').exists():continue
  assert d.resolve()==d
  data.extend(archive(d))
 with (b/'measurements.csv').open('w',newline='') as f:
  writer=csv.writer(f);writer.writerow(['tag','file','bytes','sha256']);writer.writerows(data)
 print(len(data))
