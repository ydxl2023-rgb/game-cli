"""Compile the actual authoring source against installed Unity assemblies and run repository code rules."""
from pathlib import Path
import hashlib
import json
import subprocess
import xml.etree.ElementTree as ET

HERE = Path(__file__).resolve().parent
PRODUCT = HERE.parents[2]
SOURCE = Path('D:/sv_client/game-cli/GameCLI/examples/unitys/miniwow')
REPO = SOURCE.parents[2]
script = PRODUCT / 'client/Assets/Editor/MiniwowBattleFoundationAssetsSetup.cs'
files = [dict(path='Assets/Editor/' + script.name, content=script.read_text(encoding='utf-8'))]
request = json.dumps(dict(files=files), ensure_ascii=False)
result = subprocess.run(['dotnet', '--roll-forward', 'Major',
                         str(REPO / 'clis/code-verify/bin/Release/net8.0/CodeVerify.dll')],
                        input=request, capture_output=True, encoding='utf-8', check=True)
(HERE / 'code-check.json').write_text(result.stdout, encoding='utf-8')
report = json.loads(result.stdout)
print(json.dumps(dict(codeIssues=report.get('issues', [])), ensure_ascii=False))

refs = {}
for name in ('Assembly-CSharp.csproj', 'Assembly-CSharp-Editor.csproj'):
    for reference in ET.parse(SOURCE / 'client' / name).getroot().iter('Reference'):
        hint = reference.find('HintPath')
        if hint is None:
            continue
        path = Path(hint.text)
        if not path.is_absolute():
            path = SOURCE / 'client' / path
        if path.exists() and not path.name.startswith(('System.', 'Microsoft.')) and path.name not in ('mscorlib.dll', 'netstandard.dll'):
            refs[path.name] = path
for path in (SOURCE / 'client/Library/ScriptAssemblies').glob('*.dll'):
    refs[path.name] = path
out = HERE / 'compile'
out.mkdir(exist_ok=True)
sources = [script, SOURCE / 'client/Assets/Editor/MiniwowBattleSceneSetup.cs']
project = ('<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><TargetFramework>netstandard2.1</TargetFramework>'
           '<EnableDefaultCompileItems>false</EnableDefaultCompileItems><DefineConstants>UNITY_EDITOR</DefineConstants>'
           '<LangVersion>9</LangVersion><NoWarn>0436;0649</NoWarn></PropertyGroup><ItemGroup>')
project += ''.join('<Compile Include="' + path.as_posix() + '" />' for path in sources)
project += ''.join('<Reference Include="' + name + '"><HintPath>' + path.as_posix() + '</HintPath></Reference>'
                   for name, path in refs.items())
project += '</ItemGroup></Project>'
(out / 'Authoring.csproj').write_text(project, encoding='utf-8')
result = subprocess.run(['dotnet', 'build', str(out / 'Authoring.csproj'), '--nologo'], capture_output=True, encoding='utf-8')
(HERE / 'compile.log').write_text(result.stdout + result.stderr, encoding='utf-8')
print(json.dumps(dict(compileExit=result.returncode, scriptSha256=hashlib.sha256(script.read_bytes()).hexdigest())))
if result.returncode:
    print(result.stdout[-6000:])
raise SystemExit(result.returncode)
