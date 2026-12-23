"""Local-only evidence preparation. Invoke in miniwow. Never open a production DB with SQLite."""
from pathlib import Path
import json,hashlib,subprocess,sys,os,winreg,datetime
from collections import Counter
here=Path(__file__).resolve().parent/'raw'
work=Path('D:/mwb23w')
def sha(path):
    with open(path,'rb') as f:return hashlib.file_digest(f,'sha256').hexdigest()
def registry(name):
    with winreg.OpenKey(winreg.HKEY_CURRENT_USER,name,0,winreg.KEY_READ) as key:return winreg.QueryInfoKey(key)[:2]
def protect(label):
    target=work/(label+'.reg')
    if target.exists() and label!='before':raise FileExistsError(target)
    name=r'Software\Unity\UnityEditor\GameCLI\Miniwow'
    if not target.exists():subprocess.run(['reg.exe','export','HKCU\\'+name,target],check=True)
    files=[work/'before.reg',Path('client/Library/MW-DB-20261222/original.reg'),Path(os.environ['LOCALAPPDATA'])/'MW-DB-20261222/original.reg',target]
    values=[sha(x) for x in files]
    root=Path.home()/'AppData/LocalLow/GameCLI/Miniwow'
    db={str(x.relative_to(root)):sha(x) for x in root.rglob('miniwow.db*') if x.is_file()}
    try:player=registry(r'Software\GameCLI\Miniwow')
    except FileNotFoundError:player=None
    expected=json.load(open('outputs/sqlite-save/protection.json',encoding='utf-8-sig'))['registryHashes'][0].lower()
    first=json.loads((Path(__file__).parent/'raw/w30before.json').read_bytes())
    backup=json.loads((Path(__file__).parent/'raw/editor-backup.json').read_bytes())
    latest=first['sha256'][-1]
    assert backup['integrity']=='ok' and not backup['isolated']
    copies=[Path(backup[k]) for k in ('primary','mirror')]
    assert all(sha(f)==backup['sha256'] and sha(f.with_name('editor.reg'))==latest for f in copies)
    match=values[:3]==[expected]*3 and values[-1]==latest and db==first['live'] and player is None
    result=dict(time=datetime.datetime.now().isoformat(),beforeTime=datetime.datetime.fromtimestamp(files[0].stat().st_mtime).isoformat(),sha256=values,editor=registry(name),player=player,live=db,match=match,backup=backup["sha256"])
    (here/(label+'.json')).write_text(json.dumps(result,indent=2))
    print(result)
def inputs():
    current=Path('client')
    frozen=work/'client'
    items=[]
    for folder in ['Assets/Scripts','Assets/Data','Assets/Editor','LocalPackages','ProjectSettings','Packages']:
        for f in (current/folder).rglob('*'):
            if not f.is_file() or any(x in f.parts for x in ['Tests~','bin','obj']):continue
            rel=f.relative_to(current);g=frozen/rel
            items.append([rel.as_posix(),sha(f),sha(g) if g.exists() else 'missing'])
    import csv
    with open(work/'inventory.csv','w',newline='',encoding='utf8') as fp:
        out=csv.writer(fp);out.writerow(['path','source','isolated']);out.writerows(items)
    diff=[row for row in items if row[1]!=row[2]]
    (here/'delta.json').write_text(json.dumps(dict(count=len(items),manifest=sha(work/'inventory.csv'),diff=diff),indent=2))
    print(len(items),len(diff),[row[0] for row in diff[:10]])
if __name__=='__main__':
    if sys.argv[1]=='inputs':inputs()
    else:protect(sys.argv[1])
