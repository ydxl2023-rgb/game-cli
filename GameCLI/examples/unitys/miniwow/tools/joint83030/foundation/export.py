"""Repeat the product export without installing files or overwriting historical reports."""
import os
os.environ.setdefault('DOTNET_ROLL_FORWARD','Major')
import hashlib, json, re, subprocess, sys, tempfile
from pathlib import Path
from shutil import copyfile
from unittest.mock import patch
import runpy
root=Path(__file__).resolve().parents[3]
def digest(p):
    return hashlib.sha256(p.read_bytes()).hexdigest()
def develop():
    return {p.name:digest(p) for p in (root.parent/'development/config').glob('*.xlsx')}
before=develop()
script=(root/'tools/town/export-scene-config.ps1').read_text(encoding='utf-8-sig')
files=re.findall(r'Copy-Item -LiteralPath "\$root/config/(prop\w+\.xlsx)"',script)
assert 'propTask.xlsx' in files and len(files)==len(set(files))
with tempfile.TemporaryDirectory(dir=root/'client/Library',prefix='foundation-export-') as tmp:
    work=Path(tmp)
    source=work/'input'
    source.mkdir()
    for file in files:
        copyfile(root/'config'/file,source/file)
    for run in ['first','repeat']:
        out=work/run
        out.mkdir()
        subprocess.run([root/'config/bin/Debug/net8.0/e2cs.exe','-i',source,'-o',out,'-f','Config'],check=True,stdout=subprocess.DEVNULL)
        hashes={str(p.relative_to(out)):digest(p) for p in sorted(out.rglob('*')) if p.is_file()}
        assert hashes
        if run=='first':
            baseline=hashes
        else:
            changes=[key for key in sorted(set(hashes)|set(baseline)) if hashes.get(key)!=baseline.get(key)]
            print("Different:", changes[:20])
            assert all(key.startswith("dlls") for key in changes)
    assert develop()==before and before
    verify=root/'tools/task-config/verify.py'
    sys.argv=[str(verify),'--output',str(out),'--language-changes',str(root/'tools/blacksmith-ui/language-changes.json')]
    with patch.object(Path,'write_text',autospec=True) as record:
        runpy.run_path(str(verify),run_name='__main__')
        record.assert_called_once()
        report=json.loads(record.call_args.args[1])
        assert [(r['owner'],r['id']) for r in report['unresolvedInternalReferences']]==[(10003,3000001),(10008,4000001),(10014,4000001),(10020,4000001),(1028007,1028008)]
    installed=root/'client/Assets/Data/Jsons/Excels'
    tasks={p.name:digest(p) for p in (out/'json').glob('Task*Config.bytes')}
    assert tasks and all(digest(installed/name)==sha for name,sha in tasks.items())
    print(json.dumps(dict(inputs=len(files),stable=len(hashes)-len(changes),unchangedReferenceSheets=len(before),installed=tasks,exporter=digest(root/'config/bin/Debug/net8.0/e2cs.exe'))))


