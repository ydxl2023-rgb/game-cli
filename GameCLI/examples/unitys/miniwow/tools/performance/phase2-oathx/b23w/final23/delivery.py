"""Reconcile F26 with opening files, historical deltas and the isolated build. No staging."""
import csv, difflib, hashlib, json, subprocess
from pathlib import Path

here = Path(__file__).resolve().parent
b = here.parent
raw = here/'raw'
root = b.parents[6]
def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()
def read(path):
    return json.loads(path.read_text(encoding='utf-8-sig'))
def rows(path):
    with path.open(encoding='utf-8-sig') as stream:
        return list(csv.DictReader(stream))
def emit(path, data):
    with path.open('w', newline='', encoding='utf-8') as stream:
        csv.writer(stream, lineterminator='\n').writerows(data)
def git(*args, cwd=root):
    return subprocess.check_output(['git',*args],cwd=cwd).decode('utf-8').splitlines()

sources = rows(b/'sources.csv')
inputs = read(b/'raw/F26-inputs.json')
catalog = [[*'group side path opening G6 R24 F26 build_input'.split()]]
manifest = []
patches = {}
for side, name in [('project','miniwow'), ('maintenance','development')]:
    client = b.parents[4]/name/'client'
    opening = read(b/'raw'/(side+'before.json'))
    expected = {r['path']:r for r in sources if r['side']==side}
    changed = {k for k,v in opening.items() if k.endswith('.cs') and
               k.startswith(('LocalPackages/com.oathx.', 'Assets/Scripts/')) and sha(client/k)!=v}
    assert changed == set(expected), changed.symmetric_difference(expected)
    for k, row in expected.items():
        src = client/k
        ref = b/'raw/mirror'/side/k
        assert sha(ref)==row['opening']==opening[k]
        revisions = {'G6':row['candidate']}
        for stage, prev, cur in [('trim23','G6','R24'), ('final23','R24','F26')]:
            revisions[cur]=revisions[prev]
            for d in rows(b/stage/'changes.csv'):
                if d['side']==side and d['path']==k:
                    assert d[prev]==revisions[prev]
                    revisions[cur]=d[cur]
        assert sha(src)==revisions['F26'], k
        if side=='project':
            assert inputs[k]==sha(src)==sha(Path('D:/mwb23w/F26/changes')/k)
        catalog.append([row['group'],side,k,sha(ref),*revisions.values(),inputs[k] if side=='project' else ''])
        diff = difflib.diff_bytes(difflib.unified_diff,ref.read_bytes().splitlines(True),
                src.read_bytes().splitlines(True),('a/'+k).encode(),('b/'+k).encode())
        patches.setdefault((row['group'],side),[]).extend(
            line if line.endswith(b'\n') else line+b'\n\\ No newline at end of file\n' for line in diff)
        manifest.append((row['group'],src))
    for (group, target), lines in patches.items():
        if target!=side:
            continue
        out = raw/(group+'-'+side+'.patch')
        out.write_bytes(b''.join(lines))
        git('apply','--no-index','--reverse','--check',str(out),cwd=client)
        print(out.name,sha(out))
assert len(catalog)==26
emit(here/'sources-F26.csv', catalog)
for doc in ['README.md','STATUS-16.md','PHASE-2-FRAMEWORK.md']:
    manifest.append(('progress',b.parents[1]/'audit22'/doc))
output=here/'git-files.csv'
for name in git('ls-files','--cached','--others','--exclude-standard','--',b.relative_to(root).as_posix()):
    path=root/name
    if path==output:
        continue
    assert path.suffix in {'.md','.json','.tsv','.csv','.ps1','.cs','.csproj','.inc','.py'} or path.name=='.gitignore', name
    assert 'raw' not in path.relative_to(b).parts and path.stat().st_size<1000000, name
    kind='report' if path.suffix=='.md' else 'summary' if path.suffix in {'.json','.tsv','.csv'} else 'tool'
    manifest.append((kind,path))
data = [[kind,path.relative_to(root).as_posix(),sha(path)] for kind,path in manifest]
assert len(set(r[1] for r in data))==len(data)
emit(output,[['category','GameCLI_relative_path','sha256'],*sorted(data)])
from collections import Counter
print(root,len(data),Counter(row[0] for row in data))
