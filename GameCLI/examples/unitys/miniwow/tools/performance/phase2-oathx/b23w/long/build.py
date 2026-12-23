from pathlib import Path
import shutil,subprocess as sp,re
import psutil
base=Path(__file__).resolve().parent
old=base.parent
d=Path('D:/mwb23w')
client=d/'client'
work=d/'lfcode'
ed=Path('D:/Program Files/Unity 2022.3.61f1/Editor/Data')
target=d/'lf22/Audit_Data/Managed'
assert not any(p.name()=='Audit.exe' for p in psutil.process_iter())
assert client.resolve()==client and 'companyName: MWB23w' in (client/'ProjectSettings/ProjectSettings.asset').read_text()
assert 'player-connection' not in (d/'Y6/Audit_Data/boot.config').read_text()
assert not target.exists()
shutil.copytree(d/'Y6',d/'lf22',ignore=shutil.ignore_patterns('bundles','sandbox','log.txt'))
shutil.copy(d/'AuditAlloc.dll',d/'lf22')
compiler=work/'compiler'
compiler.mkdir(exist_ok=True,parents=True)
shutil.copy(old/'rewrite.csproj',compiler)
source=(old/'Rewrite.cs').read_text().replace('../rewritten/','../lfcode/').replace('            map.WriteLine','''
            string label=method.Identifier.Text;
            bool keep=name switch {
                "SqlDatabase"=>label is "Transaction" or "ExecuteInternal" or "Execute" or "Scalar" or "Query",
                "XRes" or "XBundleManager" or "XBundle"=>label is "Update" or "GC" or "ReleaseBundle" or "StartLoad" or "LoadDone" or "LoadAssetAsync" or "LoadAsync" or "LoadSceneAsync" or "RemoveDependencies",
                "XPluginUtility"=>label is "FireEvent" or "PostEvent" or "DispatchEvents",
                "GamePlugin"=>label is "Update" or "ReadConfigFiles" or "PrepareConfig" or "PublishConfig",
                "XApp" or "XPluginManager" or "XEntityManager"=>label=="Update",
                "MiniwowStore"=>label is "Import" or "Initialize" or "SaveVillage" or "WriteFields" or "SaveTasks" or "LoadVillage" or "LoadTasks" or "Open" or "Freeze",
                "HomeVillageEntity"=>label is "Commit" or "AdvanceDispatches" or "UpdateIdle" or "AdvanceHospital" or "AdvanceInn" or "Grant",
                "HomeEntity" or "HomeRuntime" or "HomeScene" or "HomeOpeningScene"=>label is "Tick" or "Update" or "LateUpdate" or "ShowVillage",
                "TaskSystem"=>label=="OnProgress",
                _=>name.StartsWith("Home") && (label=="Tick" || label=="RetireRoutes")
            };
            if(!keep)continue;
            map.WriteLine''').replace('dst.Insert(end,"}").Insert(start,"using(var __audit=global::AuditScope.Enter("+id+")){");','''
            string call=label switch {
                "FireEvent"=>"Event(0,fireEvent)", "PostEvent"=>"Event(1,postEvent)",
                "ExecuteInternal"=>"Sql(sql,"+id+")", "Execute"=>"Command(sql,parameters,"+id+")", _=>"Enter("+id+")"};
            dst.Insert(end,"}").Insert(start,"using(var __audit=global::LongTrace."+call+"){");''')
(compiler/'Rewrite.cs').write_text(source)
def run(*args):
    p=sp.run(args,cwd=client,stdout=sp.PIPE,stderr=sp.STDOUT)
    if p.returncode:print(p.stdout.decode(errors='replace')[-2200:]);p.check_returncode()
run('dotnet','build',compiler,'-v:q')
bee=next((client/'Library/Bee/artifacts').glob('*P.dag/Assembly-CSharp.rsp')).parent
names='Oathx.Core Oathx.Entity Oathx.Bundle Oathx.Sql Assembly-CSharp'.split()
run('dotnet',compiler/'bin/Debug/net10.0/rewrite.dll',*[bee/(name+'.rsp') for name in names])
csc=[ed/'NetCoreRuntime/dotnet.exe',ed/'DotNetSdkRoslyn/csc.dll']
run(*csc,'/target:library','/nologo','/nostdlib',f'/out:{target}/LongTrace.dll',f'/r:{ed}/NetStandard/ref/2.1.0/netstandard.dll',base/'LongTrace.cs')
probe=(old/'AuditProbe.cs').read_text().replace('next = start;', 'LongTrace.Open(root); next = start;').replace('writer.Write(Time.frameCount);','LongTrace.Frame(Time.frameCount,(now-last)*1000);writer.Write(Time.frameCount);').replace('writer.Close();','LongTrace.Close();writer.Close();').replace('case "wait":return;', 'case "calibrate":LongTrace.Test();return; case "enable":LongTrace.Enable(true);return; case "disable":LongTrace.Enable(false);return; case "wait":return;')
(work/'probe.cs').write_text(probe)
for name in names:
    lines=[]
    for line in (bee/(name+'.rsp')).read_text(encoding='utf-8-sig').splitlines():
        if line.startswith(('-out:','-refout:')):continue
        if line=='"Assets/Scripts/AuditProbe.cs"':line=str(work/'probe.cs')
        elif line.startswith('"') and line.endswith('.cs"') and (work/line[1:-1]).exists():line='"'+str(work/line[1:-1])+'"'
        elif line.startswith('"') and line.endswith('.cs"') and (d/'Y6/changes'/line[1:-1]).exists():line='"'+str(d/'Y6/changes'/line[1:-1])+'"'
        if line.startswith('-r:') and 'Oathx.Widget' in line:line='-r:'+str(target/Path(line.strip('"')).name.replace('.ref.dll','.dll'))
        lines.append(line)
    path=work/(name+'.rsp')
    path.write_text('\n'.join(lines+[f'-r:{target}/LongTrace.dll','-define:AUDIT_ALLOC',f'-out:{target}/{name}.dll']))
    run(*csc,'@'+str(path))
shutil.copy(work/'map.tsv',base)
print('compiled',len((base/'map.tsv').read_text().splitlines()))
