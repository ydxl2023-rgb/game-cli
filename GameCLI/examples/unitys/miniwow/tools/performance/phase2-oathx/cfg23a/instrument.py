"""Insert only measurement statements into an external copy of the isolated release Player sources."""
from pathlib import Path
import sys,shutil,subprocess as sp,hashlib,json
q=Path(__file__).resolve().parent
z=Path('D:/mwcfg23a')
p=z/'client'
ed=Path('D:/Program Files/Unity 2022.3.61f1/Editor/Data')
def sha(f):
    with f.open('rb') as fp:return hashlib.file_digest(fp,'sha256').hexdigest()
def insert(text,orig,new):
    assert text.count(orig)==1,orig
    return text.replace(orig,new)
def patch(detail):
    src=(p/'Assets/Scripts/GamePlugin.cs').read_text(encoding='utf-8-sig')
    src=insert(src,'        complete(ReadConfigFiles(assembly, assets));\n    }','''        ConfigSamples.Start();
        var accepted = ReadConfigFiles(assembly, assets);
        ConfigSamples.End();
        complete(accepted);
    }''')
    if not detail:return src
    src=insert(src,'var loaded = new HashSet<string>();','var loaded = new HashSet<string>();\n        ConfigSamples.Stamp();')
    src=insert(src,'var type = assembly.GetType(GetConfigTypeName(asset.name));','var auditName = asset.name;\n                var type = assembly.GetType(GetConfigTypeName(auditName));')
    src=insert(src,'var text = System.Text.Encoding.UTF8.GetString(asset.bytes);','''ConfigSamples.Stamp();
                var auditBytes = asset.bytes;
                ConfigSamples.Stamp();
                var text = System.Text.Encoding.UTF8.GetString(auditBytes);
                ConfigSamples.Stamp();''')
    src=insert(src,'if (configData == null || string.IsNullOrEmpty(configData.GetName()))','ConfigSamples.Stamp();\n                if (configData == null || string.IsNullOrEmpty(configData.GetName()))')
    src=insert(src,'var data = configData.GetData();','ConfigSamples.Stamp();\n                var data = configData.GetData();\n                ConfigSamples.Stamp();')
    src=insert(src,'field.SetValue(null, data);','''ConfigSamples.Stamp();
                field.SetValue(null, data);
                ConfigSamples.Stamp();
                ConfigSamples.Complete(auditName, auditBytes.Length);''')
    return src
def compile_player(mode):
    src=z/'A1'
    target=z/mode
    assert (src/'Audit.exe').exists() and 'Build Finished, Result: Success.' in (src/'log.txt').read_text(errors='ignore')
    shutil.copytree(src,target,ignore=shutil.ignore_patterns('bundles','sandbox','log.txt'))
    dll=target/'Audit_Data/Managed/Assembly-CSharp.dll'
    bee=next((p/'Library/Bee/artifacts').glob('*P.dag/Assembly-CSharp.rsp'))
    lines=[line for line in bee.read_text(encoding='utf-8-sig').splitlines() if not line.startswith(('-out:','-refout:'))]
    assert all('DEVELOPMENT_BUILD' not in x for x in lines)
    for name,content in [('GamePlugin',patch(mode!='A2')),('AuditProbe',insert((q/'AuditProbe.cs').read_text(),'case "exit":','case "exit":\n                ConfigSamples.Save(root);'))]:
        f=target/(name+'.cs')
        f.write_text(content)
        lines[lines.index('"Assets/Scripts/'+name+'.cs"')]=str(f)
    if mode=='A4':
        shutil.copy('D:/mwp123a/AuditAlloc.dll',target)
        lines+=['-define:AUDIT_ALLOC']
    rsp=target/'game.rsp'
    rsp.write_text('\n'.join(lines+[str(q/'ConfigSamples.cs'),f'-out:{dll}']))
    with (q/(mode+'-compile.log')).open('x') as log:
        sp.run([ed/'NetCoreRuntime/dotnet.exe',ed/'DotNetSdkRoslyn/csc.dll','@'+str(rsp)],cwd=p,stdout=log,stderr=sp.STDOUT,check=True)
    files=['Audit.exe','Audit_Data/boot.config','Audit_Data/app.info','Audit_Data/Managed/Assembly-CSharp.dll','Audit_Data/StreamingAssets/miniwow_config','GamePlugin.cs','AuditProbe.cs']
    if mode=='A4':files+=['AuditAlloc.dll']
    (q/(mode+'-hashes.json')).write_text(json.dumps({k:sha(target/k) for k in files},indent=2))
if __name__=='__main__':
    for mode in sys.argv[1:]:compile_player(mode)
