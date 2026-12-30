import os, sys, runpy, types, json, hashlib, csv
from pathlib import Path
from collections import Counter
assert __debug__
a=Path("tools/joint5357/audit")
s=a/"snapshot"
assert (s/"validation.json").read_bytes()==(a/"current/validation.json").read_bytes()
v=json.loads((s/"validation.json").read_bytes())
for name,h in v["outputs"].items():
    assert hashlib.sha256((s/name).read_bytes()).hexdigest()==h
def rows(n):return list(csv.DictReader((s/(n+".csv")).open(encoding="utf-8-sig")))
jobs={r['id']:r for r in rows('tickets')}
seen=set()
def visit(k):
    for p in jobs[k]['direct'].split('|'):
        if p and p not in seen:
            seen.add(p)
            visit(p)
visit('MW-057')
assert seen==set(v['mandatory057']) and {p for p in seen if jobs[p]['status']!='done'}=={'MW-053'}
print(len(seen),len(v['outputs']),"verified")
m=rows('mainline')
assert len(set(x['id'] for x in m))==len(m)==754
assert len(set((x['chapter'],x['position']) for x in m))==754
assert {x['id'] for x in rows('tasks') if x['group']=='主线'}=={x['id'] for x in m}
for x in m:
    assert x['batch'] in seen|{'MW-057'}
    assert all(y.split()[0] in seen for y in x['ability'].split('|'))
    assert bool(x['pending'])==(x['chapter']=='114')
    for p in x['supporting'].split('|'):
        assert (Path('tools')/p).is_file(),p
print(Counter(x['batch'] for x in m))
d=rows('deferred')
for diff in (True,False):
    sub=[x for x in d if ('ExploreDifficultPage' in x['path'])==diff]
    print(diff,len(sub),len(set(x['path'] for x in sub)),len(set(x['node'] for x in sub)))
print(Counter(x['condition'] for x in rows('external')))
p=Path('tools/mw080/check_business.py').resolve()
source=p.read_text(encoding='utf8')
assert source.count('["NextChapterID"] == 0')==2
source=source.replace('["NextChapterID"] == 0','["NextChapterID"] == 114').replace("113 -> 0","113 -> 114")
module=types.ModuleType('check_business')
module.__file__=str(p)
sys.modules[module.__name__]=module
exec(compile(source,str(p),'exec'),vars(module))
assert module.workbook_rows("Task","TaskChapter",{114})[114]["NextChapterID"]==module.export("TaskChapter")["114"]["NextChapterID"]==0
runpy.run_path("tools/joint83030/audit/recheck.py",run_name="__main__")
