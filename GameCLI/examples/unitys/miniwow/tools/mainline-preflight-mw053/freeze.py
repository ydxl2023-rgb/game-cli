"""Single joint candidate, only changes and directly relevant inputs. Paths relative to Miniwow."""
import json,sys,hashlib,subprocess
from pathlib import Path
from datetime import datetime
here=Path(__file__).resolve().parent
def digest(p):
    return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def collect():
    changed=subprocess.check_output(['git','diff','--relative','--name-only','HEAD','--','.'],stderr=subprocess.DEVNULL).decode().splitlines()
    paths=set(map(Path,changed))
    for root,pattern in [('client/Assets/Scripts','*.cs'),('client/Assets/Data/Jsons/Excels','*.bytes'),
                         ('client/Assets/Data/Widgets','*.prefab'),('config','*.xlsx')]:
        paths.update(Path(root).rglob(pattern))
    for glob in ('*.py','*.cs','*.ps1','symbols.mjs','chapter*.csv','consumers.csv','capability-matrix.csv','counters.csv','mechanisms.json','frozen-diff.csv','historical-issues.csv'):
        paths.update(p.relative_to(Path.cwd()) for p in here.glob(glob))
    for folder in ('arena-system','continuous-01-14','manor-plunder-cheer','hero-resource-rollout','forge-task-verification','mainline-chapters-27-40/route'):
        paths.update((Path('tools')/folder).glob('*.py'))
    paths.add(Path('client/Library/ScriptAssemblies/Assembly-CSharp.dll'))
    for label in labels:
        review=Path('tools/mainline-chapters-01-10/route/cache')/(label+'-route')/'review.json'
        paths.add(review)
        manifest=json.loads(review.read_bytes())
        for p,h in {**manifest['sources'],**manifest['references'],manifest['dll']:manifest['sha256']}.items():
            assert digest(p)==h,p
        paths.add(Path(manifest['dll']).relative_to(Path.cwd()))
    return {p.as_posix():digest(p) for p in sorted(paths)},changed
if __name__=='__main__':
    mode,number,*labels=sys.argv[1:]
    assert number in ('R1','R2','R3') and __debug__
    f=here/(number+'.json')
    if mode=='freeze':
        assert labels and not f.exists()
        files,changed=collect()
        with f.open('x',encoding='utf8') as out:
            json.dump(dict(timestamp=datetime.now().astimezone().isoformat(),head=subprocess.check_output(['git','rev-parse','HEAD']).decode().strip(),changed=changed,files=files,observers=labels),out,indent=1,ensure_ascii=False)
    else:
        m=json.loads(f.read_bytes())
        labels=m['observers']
        files=m['files']
        assert files==collect()[0]
    print(number,len(files),digest(f))
