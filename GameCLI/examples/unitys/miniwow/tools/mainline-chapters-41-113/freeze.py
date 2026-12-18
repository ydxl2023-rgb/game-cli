import json,hashlib,datetime,subprocess,sys
from pathlib import Path
here=Path(__file__).resolve().parent
root=here.parents[1]
def sha(f):
    return hashlib.sha256(f.read_bytes()).hexdigest()
def read(f):
    return json.loads(f.read_bytes())
def manifest():
    files=set(root/f for f in read(here/'validation.json')['files'])
    for pattern in ('client/Assets/Scripts/**/*.cs','client/Assets/Data/Jsons/Excels/*.bytes','config/prop*.xlsx',
                    'client/Library/ScriptAssemblies/Assembly-CSharp*.dll','tools/task-config/verify.py','tools/equipment-system/isolated/task/*.*',
                    'tools/growth-capability-batch/m/verify.py','tools/task-config/chapter-release.json',
                    'tools/mainline-chapters-27-40/route/*.py','tools/continuous-01-14/*.py',
                    'tools/mainline-chapters-15-26/route055.py','tools/town/export-scene-config.ps1',
                    'client/Assets/Data/Widgets/**/UIChapter*.prefab','client/Assets/Data/Widgets/Home/UIHome.prefab',
                    'client/Assets/**/*.shader','tools/continuous-01-14/assisted/*.py'):
        files.update(root.glob(pattern))
    for name in ('logic_reuse.py','consumers.csv','evidence-reuse.csv','logic.cs','logic.ps1','audit.py','connect.py','boundary.py','freeze.py','validation.json'):
        files.add(here/name)
    return {f.relative_to(root).as_posix():sha(f) for f in sorted(files)}
if __name__=='__main__':
    out=here/(sys.argv[1]+'.json')
    if '--check' in sys.argv:
        data=read(out)
        assert data['files']==manifest()
    else:
        head=subprocess.check_output(['git','rev-parse','HEAD'],cwd=root,text=True).strip()
        data=dict(head=head,files=manifest(),time=datetime.datetime.now().astimezone().isoformat())
        with out.open('x',encoding='utf8') as f:json.dump(data,f,indent=2,ensure_ascii=False)
    print(out.name,sha(out),len(data['files']),data['time'])
