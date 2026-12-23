"""Verify the F26 delta against R24 and the isolated ownership probe."""
from pathlib import Path
import csv, difflib, hashlib, json, subprocess, sys
from collections import Counter

here = Path(__file__).resolve().parent
b = here.parent
raw = here / 'raw'
def read(path):
    return json.loads(path.read_text(encoding='utf-8-sig'))
def rows(path):
    with path.open(encoding='utf-8-sig') as f:
        return list(csv.DictReader(f))
def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()

inputs = read(b/'raw/F26-inputs.json')
prior = {(i['side'], i['path']): i['R24'] for i in rows(b/'trim23/changes.csv')}
delta = rows(here/'changes.csv')
assert len(delta) == 2
for side, name in [('project','miniwow'), ('maintenance','development')]:
    root = b.parents[4]/name/'client'
    changed = []
    for i in rows(b/'sources.csv'):
        if i['side'] != side:
            continue
        k = i['path']
        src = root/k
        previous = prior.get((side,k), i['candidate'])
        if side == 'project':
            assert sha(src) == inputs[k], k
        if sha(src) == previous:
            continue
        changed.append(k)
        row = next(d for d in delta if d['side']==side and d['path']==k)
        before = raw/(name+src.name)
        assert sha(before)==previous==row['R24'] and sha(src)==row['F26']
        diff = difflib.diff_bytes(difflib.unified_diff,before.read_bytes().splitlines(True),
            src.read_bytes().splitlines(True),('a/'+k).encode(),('b/'+k).encode())
        patch = raw/(side+'.patch')
        patch.write_bytes(b''.join(line if line.endswith(b'\n') else line+b'\n\\ No newline at end of file\n' for line in diff))
        subprocess.run(['git','apply','--reverse','--check','--no-index',str(patch)],cwd=root,check=True)
        subprocess.run(['git','diff','--check','--',k],cwd=root,check=True)
    assert changed==['LocalPackages/com.oathx.widget/Runtime/Metadata/MetadataSyncFactory.cs']
    print(name,changed)
for kind in ['code','architecture']:
    def issues(path):
        return Counter((i['file'],i['rule'],i['message'],i['severity']) for i in read(path)['issues'])
    current = issues(raw/('final-'+kind+'.json'))
    assert current == issues(b/'trim23/raw'/('r24-'+kind+'.json'))
    print(kind, sum(current.values()), 'unchanged')
for test,count in [('bindings',80),('pages',48)]:
    assert sum(s.startswith('PASS ') for s in (raw/(test+'.log')).read_text().splitlines())==count
    print(test,count)
for dll in ['Oathx.Widget.dll','Oathx.Widget.Extension.dll']:
    def binary(stage):
        return sha(Path('D:/mwb23w')/stage/'Audit_Data/Managed'/dll)
    assert binary('F26')==binary('F26Checks')
    print(dll,binary('F26'))
if '--source' in sys.argv:
    sys.exit(0)
tag='ownerfinal'
d=Path('C:/MWB23w')/tag
assert Path(read(d/'launch.json')[0][0]).parent.name=='F26Checks'
for part in ['before','after']:
    assert read(b/'raw'/(tag+part+'.json'))['match']
result=read(d/'verified.json')
assert result['integrity']=='ok' and result['isolated']
log=(d/'game.log').read_text(errors='replace')
assert 'Isolated database '+str(d/'miniwow.db') in log and 'Exception:' not in log
notes=(d/'notes.tsv').read_text(encoding='utf-8-sig')
assert 'FAIL' not in notes and '\texit\t' in notes and 'widget\tfinished' in notes
checks=[line.split('\t',1)[1] for line in notes.splitlines() if line.startswith('widget\t') and '\tPASS\t' in line]
assert len(checks)==23
(here/'checks.tsv').write_text('test\tstatus\tframe\taddress\trefs\tpending\n'+'\n'.join(checks)+'\n')
print(tag,len(checks),'passed')
print('\n'.join(l for l in notes.splitlines() if l.split('\t')[0] in ['cache','pending','active'] and l.split('\t')[1] in ['15','16']))
