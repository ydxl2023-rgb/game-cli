"""Compile a read-only snapshot against the installed Unity/framework assemblies without touching Editor."""
from pathlib import Path
import json,re,xml.etree.ElementTree as ET,hashlib
ROOT=Path(__file__).resolve().parents[3]
WORK=Path('D:/sv_client/miniwow-mw-b/GameCLI/examples/unitys/miniwow')
OUT=Path(__file__).resolve().parent/'compile-check';OUT.mkdir(exist_ok=True)
rows={}
for directory in ['Scripts','Editor']:
 for path in (ROOT/'client/Assets'/directory).rglob('*.cs'):
  rows[path.relative_to(ROOT).as_posix()]=path
for path in (WORK/'client/Assets/Scripts/Systems/BattleEntry').rglob('*.cs'):
 if path.name in ['BattleEntryEntity.cs','BattleEntrySystem.cs','BattleDeploymentEntity.cs','UIBattleEntry.cs','VMBattleEntry.cs']:continue
 rows[path.relative_to(WORK).as_posix()]=path
for name in ['MiniwowBattlePartyPresentationSetup.cs']:
 rows['client/Assets/Editor/'+name]=WORK/'client/Assets/Editor'/name
req=json.loads((ROOT/'tools/multi-party-battle/b/source-table-request-060.json').read_text(encoding='utf-8'))
for sheet in req['sheets']:
 rel='client/Assets/Scripts/Config/client/'+sheet['name']+'Config.cs';src=rows[rel].read_text(encoding='utf-8')
 fields=''
 for name,kind in sheet.get('addColumns',[]):
  if re.search(r'public\s+\S+\s+'+name+r'\s*\{',src):continue
  fields+='[JsonProperty] public '+kind+' '+name+' {get;private set;}\n'
 pos=src.index('        /// <summary>\n        /// override bool operator') if '        /// <summary>\n        /// override bool operator' in src else src.index('        public static implicit operator')
 target=OUT/(sheet['name']+'Config.cs');target.write_text(src[:pos]+fields+src[pos:],encoding='utf-8');rows[rel]=target
refs={}
for project in ['Assembly-CSharp.csproj','Assembly-CSharp-Editor.csproj']:
 tree=ET.parse(ROOT/'client'/project)
 for ref in tree.getroot().iter('Reference'):
  hint=ref.find('HintPath')
  if hint is None:continue
  path=Path(hint.text)
  if not path.is_absolute():path=ROOT/'client'/path
  if path.exists() and not path.name.startswith(('System.','Microsoft.')) and path.name not in ['mscorlib.dll','netstandard.dll']:refs[path.name]=path
for path in (ROOT/'client/Library/ScriptAssemblies').glob('*.dll'):
 if path.name not in ['Assembly-CSharp.dll','Assembly-CSharp-Editor.dll']:refs[path.name]=path
refs['Microsoft.Win32.Registry.dll']=Path('C:/Users/Admin/.nuget/packages/microsoft.win32.registry/4.5.0/ref/netstandard2.0/Microsoft.Win32.Registry.dll')
cs='<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><TargetFramework>netstandard2.1</TargetFramework><EnableDefaultCompileItems>false</EnableDefaultCompileItems><DefineConstants>UNITY_EDITOR;UNITY_2022_3;USE_OLD_TEXT</DefineConstants><AllowUnsafeBlocks>true</AllowUnsafeBlocks><LangVersion>9</LangVersion><NoWarn>0436;0649;0169</NoWarn></PropertyGroup><ItemGroup>'
cs+=''.join('<Compile Include="'+str(p).replace('\\','/')+'" />' for p in rows.values())
cs+=''.join('<Reference Include="'+name+'"><HintPath>'+str(p).replace('\\','/')+'</HintPath></Reference>' for name,p in refs.items())
cs+='<Analyzer Include="'+str(ROOT/'client/Assets/WidgetGenerator.dll').replace('\\','/')+'" /></ItemGroup></Project>'
(OUT/'OfflineUnity.csproj').write_text(cs,encoding='utf-8')
(OUT/'inputs.json').write_text(json.dumps({rel:dict(path=str(p),sha256=hashlib.sha256(p.read_bytes()).hexdigest()) for rel,p in rows.items()},indent=2),encoding='utf-8')
print(json.dumps(dict(files=len(rows),references=len(refs),path=str(OUT))))
