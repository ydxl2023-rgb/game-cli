import sys,hashlib,shutil,json,subprocess as sp
from pathlib import Path
a=Path(__file__).resolve().parent
w=Path('D:/mwasync23a')
z=Path('D:/mwcfg23a')
p=z/'client'
ed=Path('D:/Program Files/Unity 2022.3.61f1/Editor/Data')
def sha(f):return hashlib.sha256(f.read_bytes()).hexdigest()
def sub(x,y,r):
    assert x.count(y)==1,y
    return x.replace(y,r)
def build(mode):
    assert json.loads((a/'before.json').read_bytes())['match']
    assert 'MWCfg23a' in (z/'A1/Audit_Data/app.info').read_text()
    assert sha(z/'A1/Audit_Data/StreamingAssets/miniwow_config')=='e9d3280f2a985dc19af3a7a4bd22d01edba33643e485a18dd2aba876773c244a'
    target=w/mode
    shutil.copytree(z/'A1',target,ignore=shutil.ignore_patterns('bundles','sandbox','log.txt','*.pdb'))
    bee=next((p/'Library/Bee/artifacts').glob('*P.dag/Assembly-CSharp.rsp'))
    lines=[line for line in bee.read_text(encoding='utf-8-sig').splitlines() if not line.startswith(('-out:','-refout:'))]
    assert all('DEVELOPMENT_BUILD' not in x for x in lines)
    game=p/'Assets/Scripts/GamePlugin.cs'
    assert sha(game)==sha(Path('client/Assets/Scripts/GamePlugin.cs'))
    src=game.read_text(encoding='utf-8-sig')
    src=sub(src,'            InstallEntities();\n            InstallSystems();','''            StartupTrace.Ready=true;
            StartupTrace.Mark(5);
            StartupTrace.Mark(6);
            InstallEntities();
            StartupTrace.Mark(7);
            InstallSystems();
            StartupTrace.Mark(9);''')
    src=sub(src,'        XEntityManager.GetSingleton().Update(deltaTime);','''        if(!StartupTrace.Ready && ++StartupTrace.updateFrames==1)StartupTrace.Mark(10);
        XEntityManager.GetSingleton().Update(deltaTime);''')
    src=sub(src,'Debug.LogError("MINIWOW_CONFIG_LOAD_FAILED");','StartupTrace.Mark(11); Debug.LogError("MINIWOW_CONFIG_LOAD_FAILED");')
    src=sub(src,'        complete(ReadConfigFiles(assembly, assets));\n    }',('        StartupTrace.Begin();\n        complete(ReadConfigFiles(assembly, assets));' if mode=='B1' else (a/'async.inc').read_text())+'\n    }')
    probe=(a/'AuditProbe.cs').read_text()
    probe=sub(probe,'double now = Time.realtimeSinceStartupAsDouble;', 'StartupTrace.Tick();\n        double now = Time.realtimeSinceStartupAsDouble;')
    probe=sub(probe,'case "exit":','case "exit":\n                StartupTrace.Save(root);')
    for name,text in [('GamePlugin',src),('AuditProbe',probe)]:
        dest=target/(name+'.cs')
        dest.write_text(text)
        lines[lines.index('"Assets/Scripts/'+name+'.cs"')]=str(dest)
    if mode=='A3':lines+=['-define:DELAY_TEST']
    if mode=='A4':lines+=['-define:FAILURE_TEST']
    dll=target/'Audit_Data/Managed/Assembly-CSharp.dll'
    rsp=target/'compile.rsp'
    rsp.write_text('\n'.join(lines+[str(a/'StartupTrace.cs'),f'-out:{dll}']))
    with (a/(mode+'.log')).open('x') as log:sp.run([ed/'NetCoreRuntime/dotnet.exe',ed/'DotNetSdkRoslyn/csc.dll','@'+str(rsp)],cwd=p,stdout=log,stderr=sp.STDOUT,check=True)
    print(mode,sha(dll),flush=True)
if __name__=='__main__':
    for mode in sys.argv[1:]:build(mode)
