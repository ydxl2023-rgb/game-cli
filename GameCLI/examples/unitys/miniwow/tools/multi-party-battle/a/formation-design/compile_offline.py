"""Compile A's frozen Unity source against real installed assemblies without operating Unity."""
from pathlib import Path
import json,hashlib,xml.etree.ElementTree as ET
HERE=Path(__file__).resolve().parent;ROOT=HERE.parents[3]
OUT=HERE/'compile-check';OUT.mkdir(exist_ok=True)
manifest=json.loads((HERE/'candidate-063-v2-files.json').read_text(encoding='utf8'))
rows={p.relative_to(ROOT).as_posix():p for d in ['Scripts','Editor'] for p in (ROOT/'client/Assets'/d).rglob('*.cs')}
for row in manifest['files']:rows[row['target']]=Path(row['source'])
# The shared wrapper request is deliberately overlaid in this read-only compile snapshot until M integrates it.
rel='client/Assets/Scripts/Systems/Home/HomeVillageEntity.cs';s=rows[rel].read_text(encoding='utf-8-sig')
if 'BattleDeploymentSave deployment' not in s:
 s=s.replace('public sealed class HomeVillageSave\n{','public sealed class HomeVillageSave\n{\n    public BattleDeploymentSave deployment { get; set; }\n')
if 'BattleDeploymentStatus ExecuteDeployment' not in s:
 at=s.index('    private void Commit(')
 s=s[:at]+'''    public BattleDeploymentStatus ExecuteDeployment(BattleEntryEntity entry,int heroId,bool deploy)
    { var next=Snapshot(); var result=entry.ExecuteDeployment(next,heroes,heroId,deploy);
      if(result==BattleDeploymentStatus.Applied) Commit(next); return result; }
    public BattleDeploymentStatus FastDeploy(BattleEntryEntity entry)
    { var next=Snapshot(); var result=entry.FastDeploy(next,heroes);
      if(result==BattleDeploymentStatus.Applied) Commit(next); return result; }
    public bool SaveDeployment(BattleEntryEntity entry,FightReport report)
    { var next=Snapshot(); if(!entry.SaveDeployment(next,heroes,report)) return false; Commit(next); return true; }
'''+s[at:]
p=OUT/'HomeVillageEntity.cs';p.write_text(s,encoding='utf8');rows[rel]=p
refs={}
for project in ['Assembly-CSharp.csproj','Assembly-CSharp-Editor.csproj']:
 for ref in ET.parse(ROOT/'client'/project).getroot().iter('Reference'):
  hint=ref.find('HintPath')
  if hint is None:continue
  p=Path(hint.text)
  if not p.is_absolute():p=ROOT/'client'/p
  if p.exists() and not p.name.startswith(('System.','Microsoft.')) and p.name not in ['mscorlib.dll','netstandard.dll']:refs[p.name]=p
for p in (ROOT/'client/Library/ScriptAssemblies').glob('*.dll'):
 if p.name not in ['Assembly-CSharp.dll','Assembly-CSharp-Editor.dll']:refs[p.name]=p
refs['Microsoft.Win32.Registry.dll']=Path('C:/Users/Admin/.nuget/packages/microsoft.win32.registry/4.5.0/ref/netstandard2.0/Microsoft.Win32.Registry.dll')
cs='<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><TargetFramework>netstandard2.1</TargetFramework><EnableDefaultCompileItems>false</EnableDefaultCompileItems><DefineConstants>UNITY_EDITOR;UNITY_2022_3;USE_OLD_TEXT</DefineConstants><AllowUnsafeBlocks>true</AllowUnsafeBlocks><LangVersion>9</LangVersion><NoWarn>0436;0649;0169</NoWarn></PropertyGroup><ItemGroup>'
cs+=''.join('<Compile Include="'+str(p).replace('\\','/')+'" />' for p in rows.values())
cs+=''.join('<Reference Include="'+name+'"><HintPath>'+str(p).replace('\\','/')+'</HintPath></Reference>' for name,p in refs.items())
cs+='<Analyzer Include="'+str(ROOT/'client/Assets/WidgetGenerator.dll').replace('\\','/')+'" /></ItemGroup></Project>'
(OUT/'DeploymentUnity.csproj').write_text(cs,encoding='utf8')
(OUT/'inputs.json').write_text(json.dumps({rel:dict(path=str(p),sha256=hashlib.sha256(p.read_bytes()).hexdigest()) for rel,p in rows.items()},indent=2),encoding='utf8')
print(json.dumps(dict(files=len(rows),references=len(refs),path=str(OUT))))
