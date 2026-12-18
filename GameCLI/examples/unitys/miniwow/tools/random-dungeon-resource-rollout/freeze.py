from pathlib import Path
import hashlib,subprocess,sys,json
root=Path(__file__).resolve().parents[2]
here=Path(__file__).resolve().parent
files=subprocess.check_output(['git','ls-files','-m','-o','--exclude-standard','--','client','config','tools/explore-system/configuration/verify_export.py','tools/task-config/validation.json'],cwd=root).decode().splitlines()
files.extend(str(x.relative_to(root).as_posix()) for x in here.glob('*') if x.suffix in ('.py','.mjs','.csv') or x.name=='validation.json')
report={f:hashlib.sha256((root/f).read_bytes()).hexdigest() for f in sorted(set(files))}
data=json.dumps(report,indent=2).encode()
name=here/(sys.argv[1]+'.json')
if name.exists():
    assert name.read_bytes()==data
else:
    name.write_bytes(data)
print(name.name,len(report),hashlib.sha256(data).hexdigest())

