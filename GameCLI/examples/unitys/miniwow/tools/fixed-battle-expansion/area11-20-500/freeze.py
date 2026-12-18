from pathlib import Path
import subprocess,sys,hashlib,json
d=Path(__file__).resolve().parent
root=d.parents[2]
w=root/'client/Library/GameCLI/Fixed500'
def digest(p):
    with p.open('rb') as f:return hashlib.file_digest(f,'sha256').hexdigest()
files=set(root/p for p in subprocess.check_output(['git','ls-files','-z','-m','-o','--exclude-standard','--','client','config','tools/recruit/verify.py','tools/task-config/validation.json'],cwd=root).decode().split('\0') if p)
files.update(p for p in d.iterdir() if p.suffix in ('.py','.cs','.ps1','.mjs') or p.stem in ('input','battles','rewards','monsters','skills','resources','scenes','MAINLINE-HANDOFF','provenance'))
files.update((root/'client/Library/ScriptAssemblies').glob('Assembly-CSharp*.dll'))
files.update((w/'logic/samples').glob('*.json'))
files.add(w/'logic/logic.jsonl')
report={p.relative_to(root).as_posix():digest(p) for p in sorted(files)}
target=d/(sys.argv[1]+'.json')
if target.exists():
    old=json.loads(target.read_bytes())
    assert old==report, [p for p in old.keys()|report.keys() if old.get(p)!=report.get(p)]
else:
    target.write_text(json.dumps(report,indent=2))
print(target.name,len(report),digest(target))
