"""Freeze only the MW-074 candidate and its evidence tools, not mutable player files."""
import json,hashlib,subprocess,sys
from datetime import datetime,timezone
from pathlib import Path
root=Path(__file__).resolve().parents[2]
here=Path(__file__).resolve().parent
def git(*args):
    return subprocess.check_output(['git',*args],cwd=root).decode().strip()
files=set(git('ls-files','-m','-o','--exclude-standard','--','client/Assets','config','tools/town/export-scene-config.ps1','tools/task-config/validation.json').splitlines())
files.update(p.relative_to(root).as_posix() for p in here.iterdir() if p.suffix in ['.py','.cs','.ps1'] or p.name=='widgets.json')
files.update(r['path'].replace('Assets/','client/Assets/',1) for r in json.loads((here/'widgets.json').read_bytes())['images'].values())
files.update(['client/Library/ScriptAssemblies/Assembly-CSharp.dll','client/Library/GameCLI/IdleProduction/observer3/IdleReview.dll'])
for p in (here/'independent/functional').glob('*'):
    if p.suffix in ['.ps1','.py']:
        files.add(p.relative_to(root).as_posix())
hashes={f:hashlib.sha256((root/f).read_bytes()).hexdigest() for f in sorted(files)}
target=here/(sys.argv[1]+'.json')
if target.exists():
    old=json.loads(target.read_bytes())['hashes']
    diff=[f for f in set(old)|set(hashes) if old.get(f)!=hashes.get(f)]
    assert not diff,diff
else:
    target.write_text(json.dumps(dict(utc=datetime.now(timezone.utc).isoformat(),head=git('rev-parse','HEAD'),hashes=hashes),indent=2),encoding='utf8')
print(target.name,hashlib.sha256(target.read_bytes()).hexdigest(),flush=True)
