"""Incremental B3 diagnostics from the isolated release Bee response. Never edits Unity input."""
from pathlib import Path
import hashlib
import json
import os
import shutil
import subprocess as sp
import sys

here = Path(__file__).resolve().parent
batch = here.parent
exp = batch.parent / 'async23a'
phase = batch.parents[1] / 'phase1-game/p123a'
game = batch.parents[3] / 'client/Assets/Scripts/GamePlugin.cs'
before = batch / 'raw/mirror/project/Assets/Scripts/GamePlugin.cs'
root = Path('D:/mwb23w')
project = root / 'client'
ed = Path('D:/Program Files/Unity 2022.3.61f1/Editor/Data')
ffmpeg = batch.parents[6] / '.codex/skills/analyze-video/bin/ffmpeg.exe'


def sha(path):
    with path.open('rb') as f:
        return hashlib.file_digest(f, 'sha256').hexdigest()


def replace(text, token, value):
    assert text.count(token) == 1, token
    return text.replace(token, value)


def source(mode):
    if mode in ('C1','C5','C6'):
        return before
    if mode.startswith('C'):
        return batch/'raw/configC/GamePlugin.cs'
    return game


def player(mode):
    control = mode in ('C1', 'C5', 'C6')
    text = source(mode).read_text(encoding='utf-8-sig')
    indent = ' ' * (12 if control else 16)
    text = replace(text, indent + 'InstallEntities();\n' + indent + 'InstallSystems();', '''
            StartupTrace.Ready = true;
            StartupTrace.Mark(5);
#if AUDIT_ALLOC
            ConfigProbe.Ready();
#endif
#if FAULT_TEST
            ConfigProbe.Published();
#endif
            StartupTrace.Mark(6);
            InstallEntities();
#if FAULT_TEST
            ConfigProbe.AfterEntities();
#endif
            StartupTrace.Mark(7);
            InstallSystems();
            StartupTrace.Mark(9);''')
    text = replace(text, '        XEntityManager.GetSingleton().Update(deltaTime);', '''
        if (!StartupTrace.Ready && ++StartupTrace.updateFrames == 1)
            StartupTrace.Mark(10);
        XEntityManager.GetSingleton().Update(deltaTime);''')
    begin = '''
        StartupTrace.Begin();
#if AUDIT_ALLOC
        ConfigProbe.Start();
#endif
#if FAULT_TEST
        ConfigProbe.Begin(this);
#endif
'''
    if control:
        token = '        complete(ReadConfigFiles(assembly, assets));\n    }'
        return replace(text, token, begin + token)
    text = replace(text,'        Task job;', begin+'        Task job;')
    text = replace(text,'            job = Task.Run(pendingConfig.Parse);',
                   '            StartupTrace.Mark(1);\n            job = Task.Run(pendingConfig.Parse);')
    text = replace(text, '                var serializer = JsonSerializer.CreateDefault();', '''
                StartupTrace.Worker(true);
#if AUDIT_ALLOC
                ConfigProbe.TrackWorker();
#endif
#if FAULT_TEST
                ConfigProbe.Mutate(input);
#endif
                var serializer = JsonSerializer.CreateDefault();''')
    text = replace(text,'                input.Clear();', '''
                input.Clear();
#if AUDIT_ALLOC
                ConfigProbe.StopWorker();
#endif
                StartupTrace.Worker(false);
#if FAULT_TEST
                ConfigProbe.Hold();
#endif''')
    text = replace(text, '        var batch = pendingConfig;',
                   '        StartupTrace.Mark(4);\n        var batch = pendingConfig;')
    if mode in ('C3','N3'):
        text = replace(text,'                Debug.LogException(exception);\n                Shutdown();',
                       '                Debug.LogException(exception);\n                Shutdown();\n                ConfigProbe.Stopped();')
        text = replace(text, '            var parsed = batch.GetTables();',
                       '            var parsed = batch.GetTables();\n            ConfigProbe.BeforePublish(parsed);')
        text = replace(text,'                field.SetValue(null, pair.Value);',
                       '                field.SetValue(null, pair.Value);\n                ConfigProbe.AfterWrite(previous.Count);')
        text = replace(text,'                Debug.LogError("MINIWOW_CONFIG_LOAD_FAILED");',
                       '                Debug.LogError("MINIWOW_CONFIG_LOAD_FAILED");\n                ConfigProbe.Failed();')
        text = replace(text, '            yield break;\n\n        StartupTrace.Mark(4);',
                       '        {\n            ConfigProbe.Stale();\n            yield break;\n        }\n\n        StartupTrace.Mark(4);')
    return text


def probe(mode):
    text = (batch/'AuditProbe.cs').read_text()
    text = replace(text,'double now = Time.realtimeSinceStartupAsDouble;',
                   'StartupTrace.Tick();\n        ConfigProbe.Tick();\n        double now = Time.realtimeSinceStartupAsDouble;')
    text = replace(text,'case "exit":','case "exit":\n                StartupTrace.Save(root);\n                ConfigProbe.Save(root);')
    assert ffmpeg.exists(), ffmpeg
    movie = (phase/'PlayerRecording.cs.inc').read_text().replace('FFMPEG_PATH',str(ffmpeg))
    movie = replace(replace(movie,'double due = 4;', 'double due = 0;'), 'if (now > 90)', 'if (now > 5.5)')
    if mode in ('C6','N6'):
        movie = (here/'RecordGame.cs.inc').read_text().replace('FFMPEG_PATH',str(ffmpeg))
    text = replace(text,'        next = start;', '''        next = start;
        if (root.Contains("cfgfilm"))
            StartCoroutine(RecordGame());''')
    return replace(text,'    private void Update()',movie+'\n    private void Update()')


def allocation(dest):
    src = (phase/'Alloc.c').read_text()
    src = replace(src,'static DWORD owner;', '''static DWORD owner;
static DWORD worker;
static unsigned long long workerTotal;
__declspec(dllexport) unsigned long long WorkerBytes(void) {
    worker=GetCurrentThreadId();
    return workerTotal;
}''')
    src = replace(src,'if(GetCurrentThreadId()==owner && obj)total+=sizeOf(obj);', '''
    DWORD current=GetCurrentThreadId();
    if(current==owner && obj)total+=sizeOf(obj);
    if(current==worker && obj)workerTotal+=sizeOf(obj);''')
    (dest/'Alloc.c').write_text(src)
    cl = Path('C:/Program Files (x86)/Microsoft Visual Studio/2022/BuildTools/VC/Tools/MSVC/14.44.35207/bin/Hostx64/x64/cl.exe')
    kernel = Path('C:/Program Files (x86)/Windows Kits/10/Lib/10.0.26100.0/um/x64/kernel32.lib')
    sp.run([cl,'/nologo','/O2','/GS-','/LD','Alloc.c','/link','/NOENTRY','/NODEFAULTLIB','/OUT:AuditAlloc.dll',kernel],
           cwd=dest,check=True)


def watch(dest, dll):
    assert dest in (root/'C3',root/'N3') and dll == dest/'Audit_Data/Managed/Assembly-CSharp.dll'
    work = dest/'watch'
    work.mkdir()
    src = (exp/'Watch.cs').read_text()
    src = replace(src,r'D:\mwasync23a\A',str(dest)+'\\')
    (work/'Watch.cs').write_text(src)
    shutil.copyfile(exp/'watch.csproj',work/'watch.csproj')
    sp.run(['dotnet','run','--project','watch.csproj','--',dll,dest/'sites.tsv'],cwd=work,check=True)


def build(mode):
    assert mode in ('C1','C2','C3','C4','C5','N2','N3','N4','C6','N6') and root.resolve() == root
    assert json.loads((batch/'raw/before.json').read_bytes())['match']
    assert json.loads((batch/'snapshot.json').read_bytes())['delta']==[]
    base = root/'A1'
    assert 'MWB23w' in (base/'Audit_Data/app.info').read_text()
    assert 'player-connection' not in (base/'Audit_Data/boot.config').read_text().lower()
    assert (base/'MonoBleedingEdge').is_dir()
    assert sha(before) == json.loads((batch/'raw/projectbefore.json').read_bytes())['Assets/Scripts/GamePlugin.cs']
    dest = root/mode
    shutil.copytree(base,dest,ignore=shutil.ignore_patterns('bundles','sandbox','log.txt','*.pdb'))
    bee = next((project/'Library/Bee/artifacts').glob('*P.dag/Assembly-CSharp.rsp'))
    lines = [x for x in bee.read_text(encoding='utf-8-sig').splitlines() if not x.startswith(('-out:','-refout:'))]
    assert all('DEVELOPMENT_BUILD' not in x for x in lines)
    for name,src in [('GamePlugin',player(mode)), ('AuditProbe',probe(mode))]:
        path = dest/(name+'.cs')
        path.write_text(src)
        lines[lines.index('"Assets/Scripts/'+name+'.cs"')] = str(path)
    if mode in ('C4','C5','N4'):
        allocation(dest)
        lines.append('-define:AUDIT_ALLOC')
    if mode in ('C3','N3'):
        lines.append('-define:FAULT_TEST')
    dll = dest/'Audit_Data/Managed/Assembly-CSharp.dll'
    rsp = dest/'compile.rsp'
    config = batch/'raw/configC/ConfigProbe.cs' if mode=='C3' else here/'ConfigProbe.cs'
    rsp.write_text('\n'.join(lines + [str(exp/'StartupTrace.cs'),str(config),'-out:'+str(dll)]))
    with (dest/'compile.log').open('x') as log:
        sp.run([ed/'NetCoreRuntime/dotnet.exe',ed/'DotNetSdkRoslyn/csc.dll','@'+str(rsp)],cwd=project,
               stdout=log,stderr=sp.STDOUT,check=True)
    if mode in ('C3','N3'):
        watch(dest,dll)
    files = ['Audit.exe','Audit_Data/app.info','Audit_Data/boot.config','Audit_Data/Managed/Assembly-CSharp.dll',
             'Audit_Data/StreamingAssets/miniwow_config','GamePlugin.cs','AuditProbe.cs','compile.rsp']
    if mode in ('C4','C5','N4'):
        files += ['AuditAlloc.dll']
    if mode in ('C3','N3'):
        files += ['sites.tsv']
    manifest = {name:sha(dest/name) for name in files}
    manifest['production'] = sha(source(mode))
    manifest['bee'] = sha(bee)
    with (here/(mode+'.json')).open('x') as f:
        json.dump(manifest,f,indent=2)
    print(mode,sha(dll),flush=True)


if __name__=='__main__':
    for mode in sys.argv[1:]:
        build(mode)
