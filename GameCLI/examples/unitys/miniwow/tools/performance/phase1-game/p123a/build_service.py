from pathlib import Path
import hashlib,subprocess as sp,shutil,json
b=Path(__file__).resolve().parent
d=Path('D:/mwp123a')
p=d/'client'
ed=Path('D:/Program Files/Unity 2022.3.61f1/Editor/Data')
src=(b/'AuditProbe.cs').read_text()
snippet=(b/'Upgrade.cs.inc').read_text()
source=json.loads((b/'projectstart.json').read_bytes())
for version in ['1','6']:
    target=d/('B'+version)
    target.mkdir()
    probe=target/'probe.cs'
    probe.write_text(src.replace('            case "upgrade":',snippet+'            case "upgrade":'))
    bee=next((p/'Library/Bee/artifacts').glob('*P.dag/Assembly-CSharp.rsp'))
    lines=[line for line in bee.read_text(encoding='utf-8-sig').splitlines() if not line.startswith(('-out:','-refout:'))]
    assert all('DEVELOPMENT_BUILD' not in x for x in lines)
    lines[lines.index('"Assets/Scripts/AuditProbe.cs"')]=str(probe)
    for path,v in json.loads((b/'A6-files.json').read_bytes()).items():
        assert hashlib.sha256((p/path).read_bytes()).hexdigest()==v
        if version=='6':continue
        old=d/'V1/base'/path
        data=old.read_bytes() if old.exists() else sp.check_output(['git','show','HEAD:GameCLI/examples/unitys/miniwow/client/'+path])
        if hashlib.sha256(data).hexdigest()!=source[path]:data=data.replace(b'\r\n',b'\n')
        if hashlib.sha256(data).hexdigest()!=source[path]:data=data.replace(b'\n',b'\r\n')
        assert hashlib.sha256(data).hexdigest()==source[path],path
        f=target/'base'/path
        f.parent.mkdir(parents=True,exist_ok=True)
        f.write_bytes(data)
        lines[lines.index('"'+path+'"')]=str(f)
    rsp=target/'game.rsp'
    dll=target/'Audit_Data/Managed/Assembly-CSharp.dll'
    rsp.write_text('\n'.join(lines+[f'-out:{dll}']))
    shutil.copytree(d/('A'+version),target,ignore=shutil.ignore_patterns('bundles','sandbox','log.txt','game.rsp'),dirs_exist_ok=True)
    with (b/('B'+version+'-compile.log')).open('x') as log:
        sp.run([ed/'NetCoreRuntime/dotnet.exe',ed/'DotNetSdkRoslyn/csc.dll','@'+str(rsp)],cwd=p,stdout=log,stderr=sp.STDOUT,check=True)
