"""Compile isolated UI candidates against installed Unity assemblies; do not touch Editor."""
from pathlib import Path
import xml.etree.ElementTree as ET
import json
import hashlib
r=Path(__file__).resolve().parents[4]
a=r/"tools/next-capability-batch/a"
o=a/"ui/compile-check"
o.mkdir(exist_ok=True)
rows={}
for folder in ["Scripts","Editor"]:
 for p in (r/"client/Assets"/folder).rglob("*.cs"):
  rows[p.relative_to(r).as_posix()]=p
for name,rel in [("UIBattleEntry.cs","UI/UIBattleEntry.cs"),("VMBattleEntry.cs","VM/VMBattleEntry.cs"),("BattleEntrySystem.cs","BattleEntrySystem.cs"),("UIBattleStage.cs","UI/UIBattleStage.cs"),("VMBattleStage.cs","VM/VMBattleStage.cs")]:
 rows["client/Assets/Scripts/Systems/BattleEntry/"+rel]=a/"progress-replay"/name if name=="BattleEntrySystem.cs" and (a/"progress-replay"/name).exists() else a/"settlement"/name if name=="BattleEntrySystem.cs" and (a/"settlement"/name).exists() else a/"ui"/name
rows["client/Assets/Editor/MiniwowFixedBattleSetup.cs"]=a/"MiniwowFixedBattleSetup.cs"
rows["client/Assets/Editor/MiniwowBattleStageListSetup.cs"]=a/"ui/MiniwowBattleStageListSetup.cs"
rel="client/Assets/Scripts/Config/client/BattleEntryConfig.cs"
s=rows[rel].read_text(encoding="utf8")
if "public int DropTipItemID" not in s:
 s=s.replace("public class BattleEntry\n    {", "public class BattleEntry\n    {\n        [JsonProperty] public int DropTipItemID { get; private set; }")
p=o/"BattleEntryConfig.cs"
p.write_text(s,encoding="utf8")
rows[rel]=p
p=o/"DiagnosticExcel.cs"
p.write_text("namespace Config { public partial class Excel { public const int TEXT_BATTLE_STAGE_DROP_TIP = 16074006; } }",encoding="utf8")
if not any("TEXT_BATTLE_STAGE_DROP_TIP" in value.read_text(encoding="utf8") for key,value in rows.items() if "/Config/" in key):
 rows["diagnostic/Excel.cs"]=p
refs={}
for name in ["Assembly-CSharp.csproj","Assembly-CSharp-Editor.csproj"]:
 for ref in ET.parse(r/"client"/name).getroot().iter("Reference"):
  hint=ref.find("HintPath")
  if hint is None:continue
  p=Path(hint.text)
  p=p if p.is_absolute() else r/"client"/p
  if p.exists() and not p.name.startswith(("System.","Microsoft.")) and p.name not in ["mscorlib.dll","netstandard.dll"]:refs[p.name]=p
for p in (r/"client/Library/ScriptAssemblies").glob("*.dll"):
 if p.name not in ["Assembly-CSharp.dll","Assembly-CSharp-Editor.dll"]:refs[p.name]=p
reg=Path("C:/Users/Admin/.nuget/packages/microsoft.win32.registry/4.5.0/ref/netstandard2.0/Microsoft.Win32.Registry.dll")
if reg.exists():refs[reg.name]=reg
cs='<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><TargetFramework>netstandard2.1</TargetFramework><EnableDefaultCompileItems>false</EnableDefaultCompileItems><DefineConstants>UNITY_EDITOR;UNITY_2022_3;USE_OLD_TEXT</DefineConstants><AllowUnsafeBlocks>true</AllowUnsafeBlocks><LangVersion>9</LangVersion><NoWarn>0436;0649;0169</NoWarn></PropertyGroup><ItemGroup>'
cs+=''.join('<Compile Include="'+p.as_posix()+'" />' for p in rows.values())
cs+=''.join('<Reference Include="'+name+'"><HintPath>'+p.as_posix()+'</HintPath></Reference>' for name,p in refs.items())
cs+='<Analyzer Include="'+(r/"client/Assets/WidgetGenerator.dll").as_posix()+'" /></ItemGroup></Project>'
(o/"OfflineUnity.csproj").write_text(cs,encoding="utf8")
(o/"inputs.json").write_text(json.dumps({rel:dict(path=p.as_posix(),sha256=hashlib.sha256(p.read_bytes()).hexdigest()) for rel,p in rows.items()},indent=2),encoding="utf8")
print(json.dumps(dict(files=len(rows),references=len(refs))))
