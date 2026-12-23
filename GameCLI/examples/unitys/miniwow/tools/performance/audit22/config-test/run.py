"""Generate typed binary readers in an isolated copy of Miniwow's config model."""
from pathlib import Path
import re,sys,os,shutil,subprocess,tempfile
here=Path(__file__).resolve().parent
root=here.parents[3]
assets=root/'client/Assets'
editor=Path(os.environ.get('UNITY_EDITOR_DATA','D:/Program Files/Unity 2022.3.61f1/Editor/Data'))
work=Path(tempfile.mkdtemp(prefix='cfg-',dir=sys.argv[1]))
print(work,flush=True)
clr=editor/'UnityReferenceAssemblies/unity-4.8-api'
jsonlib='Newtonsoft.Json.dll'
shutil.copy(next((root/'client/Library/PackageCache').glob('com.unity.nuget.newtonsoft-json@*/Runtime/'+jsonlib)),work/jsonlib)
methods=[]
cases=[]
primitives=dict(int='Int32',long='Int64',bool='Boolean',float='Single')
def codec(t,v):
    if t in primitives: return f'w.Write({v});', f'r.Read{primitives[t]}()'
    if t.startswith('ETask'): return f'w.Write((int){v});',f'({t})r.ReadInt32()'
    if t=='string': return f'WriteText(w,{v});','ReadText(r)'
    if t.startswith('List<'):
        item=t[5:-1]
        write,read=codec(item,'x')
        return (f'w.Write({v}?.Count ?? -1); if({v}!=null) foreach(var x in {v}) {{ {write} }}',
                f'ReadList(r, r => {read})')
    return f'Write(w,{v});',f'Read{t}(r)'
tables={'LanguageConfig':'string'}
for p in sorted((assets/'Scripts/Config').rglob('*.cs')):
    s=p.read_text(encoding='utf-8-sig')
    tables.update(re.findall(r'public class (\w+) : Config<(\w+)>',s))
    for name,body in re.findall(r'public class (\w+)\s*\{(.*?)\n    \}',s,re.S):
        props=re.findall(r'public (\S+) (\w+) \{ get; private set; \}',body)
        if not props: continue
        writes,reads=[],[]
        for t,field in props:
            write,read=codec(t,'a.'+field)
            writes.append(write)
            reads.append(field+'='+read)
        methods.append('static void Write(BinaryWriter w,'+name+' a){'+''.join(writes)+'}\nstatic '+name+' Read'+name+'(BinaryReader r)=>new '+name+'{'+','.join(reads)+'};')
    (work/p.name).write_text(s.replace('get; private set;', 'get; internal set;'),encoding='utf-8')
for name,t in tables.items():
    write,read=codec(t,'pair.Value')
    cases.append(f'''case "{name}": {{
        if(w!=null) {{var a=({name})source;w.Write(a.name); w.Write(a.data.Count);
        foreach(var pair in a.data){{w.Write(pair.Key);{write}}} return null;}}
        var field=r.ReadString();int n=r.ReadInt32();var data=new Dictionary<int,{t}>(n);
        for(int i=0;i<n;i++)data.Add(r.ReadInt32(),{read});
        return new {name}{{name=field,data=data}};
    }}''')
(work/'Bench.cs').write_text((here/'Bench.cs.txt').read_text().replace('// METHODS','\n'.join(methods)).replace('// CASES','\n'.join(cases)))
subprocess.run([editor/'NetCoreRuntime/dotnet.exe',editor/'DotNetSdkRoslyn/csc.dll','/nologo','/optimize+','/nostdlib','/out:Bench.exe','/r:'+jsonlib,*['/r:'+str(clr/f) for f in ('mscorlib.dll','System.dll','System.Core.dll','Facades/netstandard.dll')], '*.cs'],cwd=work,check=True)
def launch(mode):
    return subprocess.check_output([sys.executable,'-B',root/'tools/save-db/mono64.py',editor/'MonoBleedingEdge',work/'Bench.exe',mode,assets/'Data/Jsons/Excels'],cwd=work,env=dict(os.environ,MONO_PATH=str(work)),encoding='utf-8-sig').strip()
print(launch('verify'),flush=True)
with (work/'samples.csv').open('w') as out:
    print('format,tables,rows,bytes,ms,allocated',file=out)
    for mode in ['json','bin','bin','json']*3:
        line=launch(mode)
        print(line,flush=True)
        print(line,file=out,flush=True)
