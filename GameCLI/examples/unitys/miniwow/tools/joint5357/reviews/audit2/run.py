from pathlib import Path
import sys, json, hashlib, tempfile
assert __debug__
r=Path(__file__).resolve().parent
a=r.parents[1]/"audit"
sys.path.insert(0,str(a))
p=a/"maintain.py"
tempfile.tempdir=str(r)
code=p.read_text(encoding="utf8").replace('out = here / (args.snapshot or "current")','out = Path(__file__).parent.parent/"reviews"/"audit2"/"recomputed"').replace('dir="tools", prefix=', 'prefix=')
code=code.replace('core = (engine / "audit.py").read_text(encoding="utf8")','''core = (engine / "audit.py").read_text(encoding="utf8").replace('os.chdir(base.parents[1])','os.chdir('+repr(str(root))+')').replace("str(base/'snapshot.mjs')","str(Path('tools/mainline-dependency-audit/snapshot.mjs'))")''')
exec(compile(code,str(p),'exec'),{'__file__':str(p),'__name__':'__main__'})
assert (r/"recomputed/validation.json").read_bytes()==(a/"revised/validation.json").read_bytes()
print('live validation identical')
v=json.loads((a/"revised/validation.json").read_bytes())
assert v['outputs']==json.loads((a/'snapshot/validation.json').read_bytes())['outputs']
f=json.loads((a.parent/'R2.json').read_bytes())['files']
for k,h in v['outputs'].items():
    assert f['tools/joint5357/audit/revised/'+k]==h==hashlib.sha256((a/'revised'/k).read_bytes()).hexdigest()
for k,h in v['files'].items():
    assert hashlib.sha256(Path(k).read_bytes()).hexdigest()==h,k
assert (r/'recheck.txt').read_text(encoding='utf-8-sig').splitlines()==(a/'recheck-R2.txt').read_text(encoding='utf-8-sig').splitlines()
print(len(v['files']),len(v['outputs']),"hashes OK, replay identical")
