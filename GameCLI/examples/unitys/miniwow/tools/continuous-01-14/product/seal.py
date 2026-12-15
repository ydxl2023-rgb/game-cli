"""Re-evaluate reference rows without overwriting prior records. Seal the candidate for all product paths."""
import sys, json, runpy, tempfile
from pathlib import Path
from collections import Counter
from unittest.mock import patch
sys.path.insert(0,str(Path(__file__).resolve().parents[1]))
from reconcile import BASE, ROOT, HERE, OLD, RESULT, read, digest, rows, IDS
from verified_session import verify
from media import publish
from checkpoint import latest

out=BASE/'Continuous'
assert __debug__
label,observer=sys.argv[1:3]
prior=verify('T1')
assert digest(out/'T1.json')=='06e97c6c247cc79de7944a3f8187c376f7a2d69baa54f4f5da68600a6b9eb4a7'
cache=HERE.parent/'mainline-chapters-01-10/route/cache'
a,b=[read(cache/(k+'-route/review.json')) for k in (prior,observer)]
assert Counter(a['sources'].values())==Counter(b['sources'].values())
assert digest(Path(b['dll']))==b['sha256']
for file,h in {**b['references'],**b['sources']}.items():
    assert digest(ROOT/file)==h,file
core=out/(label+'-core.json')
files={r['path']:r['sha256'] for r in read(core)['files']}
old={r['path']:r['sha256'] for r in read(BASE/'MW078/c3.json')['files']}
assert files.keys()==old.keys()
for f,h in files.items():
    assert digest(ROOT/f)==h,f
changed=[f for f,h in files.items() if old[f]!=h]
print('changed',changed)
with tempfile.TemporaryDirectory(dir=out) as tmp:
    orig=Path.open
    def redirect(path,mode='r',*args,**kw):
        if mode not in ('r','rb'):
            assert path.name in ('tasks.csv','dialogues.csv','guides.csv','rewards.csv','sources.json','economy.json')
            path=Path(tmp)/path.name
        return orig(path,mode,*args,**kw)
    with patch.object(Path,'open',redirect):
        runpy.run_path(str(OLD/'matrix/build_matrix.py'))
        runpy.run_path(str(RESULT/'check_economy.py'))
    assert len(list(Path(tmp).iterdir()))==6
    for path in Path(tmp).iterdir():
        ref=(RESULT if path.name=='economy.json' else OLD/'matrix')/path.name
        if path.name=='sources.json':
            current=read(path)
            original=read(ref)
            assert original.keys()==current.keys()
            delta=[k for k in current if current[k]!=original[k]]
            print('matrix sources',delta)
            assert delta==['client/Assets/Data/Jsons/Excels/LanguageConfig.bytes']
        else:
            assert path.read_text(encoding='utf-8-sig')==ref.read_text(encoding='utf-8-sig'),path.name
assert [int(r['任务']) for r in rows(RESULT/'delivery-96.csv')]==IDS
entry=dict(core=digest(core),changed=changed,observer=observer,dll=b['sha256'],referenceDelta=[
    k for k in b['references'] if b['references'][k]!=a['references'].get(k)],
    tools=digest(out/'T1.json'),drivers={k.name:digest(k) for k in Path(__file__).parent.glob('*.py')},
    source=latest()[1],matrixDelta=delta)
print(entry)
if sys.argv[-1]=='--seal':
    path=out/(label+'.json')
    assert not path.exists()
    publish(path,entry)
    print(label,digest(path))
