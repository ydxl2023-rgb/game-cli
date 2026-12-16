"""Exercise the actual arena transaction methods against an in-memory inventory, never a player save."""
from pathlib import Path
import subprocess

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
client = ROOT / 'client'
stage = client / 'Library/GameCLI/ArenaSystem/ledger'
base = stage.parent / 'battle/isolated'
stage.mkdir(exist_ok=True)
if not (base / 'Check.csproj').is_file():
    subprocess.run(['python', '-X', 'utf8', str(HERE/'battle/check.py')], check=True)
project = (base / 'Check.csproj').read_text()
context = (base / 'Context.cs').read_text().replace('public class HomeVillageSave {',
                                                    'public sealed partial class HomeVillageSave {')
context = context.replace('CaptureAttributes(HomeVillageSave save,int id)=>save.a;',
                          'CaptureAttributes(HomeVillageSave save,int id)=>ArenaTest.Attribute(id,60,1);')
tables = ['ArenaShop', 'ArenaRankReward', 'ArenaHistoryReward', 'Task']
for name in tables:
    key = name[0].lower() + name[1:] + 'Config'
    context = context.replace('static Excel() {', f'''static Excel() {{
 {key}=JsonConvert.DeserializeObject<{name}Config>(File.ReadAllText("Assets/Data/Jsons/Excels/{name}Config.bytes")).data;''')
for rel in [f'Config/client/{name}Config.cs' for name in tables] + [
        'Config/client/ExcelEnumDefine.cs', 'Systems/Arena/ArenaSave.cs', 'Systems/Home/HomeVillageEntity.Arena.cs']:
    path = client / 'Assets/Scripts' / rel
    project = project.replace('</ItemGroup>', f'<Compile Include="{path.as_posix()}" />\n</ItemGroup>')
prefix = (HERE / 'battle/Test.cs').read_text().split('    static void Main()')[0]
prefix = prefix.replace('internal static class Test','internal static partial class ArenaTest')
prefix = prefix.replace('static BlacksmithAttributes Attribute', 'internal static BlacksmithAttributes Attribute')
(stage/'Probe.csproj').write_text(project)
(stage/'Context.cs').write_text(context)
(stage/'Test.cs').write_text(prefix+'}\n'+(HERE/'Ledger.cs').read_text())
subprocess.run(['dotnet', 'run', '--project', str(stage/'Probe.csproj'), '-c', 'Release'], cwd=client, check=True)
