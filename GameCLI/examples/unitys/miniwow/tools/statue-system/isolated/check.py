"""Run installed production code in the existing equipment DTO harness, without Unity or player storage."""
import hashlib
import json
import subprocess
from pathlib import Path

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
CLIENT = ROOT / 'client'
BASE = ROOT / 'tools/equipment-system/isolated/battle'
ARENA = ROOT / 'tools/arena-system/battle'
STAGE = CLIENT / 'Library/GameCLI/StatueSystem/isolated'
STAGE.mkdir(parents=True, exist_ok=True)
project = (BASE / 'Probe.csproj').read_text().replace('../../../../client/', CLIENT.as_posix() + '/')
context = (BASE / 'Context.cs').read_text().replace('public class HeroEntity {', '''public class HeroEntity {
 public static implicit operator bool(HeroEntity h) => h!=null;
 public static int[] ReadSkills(int heroId,int star) =>
     Config.Excel.heroSkillMapConfig[heroId*1000+star].Skills.ToArray();''')
context += '''public static class HeroResources {
 public static bool BattleReady(int id) => Config.Excel.heroResourceConfig[id].BattleReady;
}'''
context = context.replace('public class HomeVillageSave {', 'public sealed partial class HomeVillageSave {')
context = context.replace('CaptureAttributes(HomeVillageSave save,int id)=>save.a;',
                          'CaptureAttributes(HomeVillageSave save,int id)=>Probe.Loadout(id,save.level,save.tier);')
tables = ['ArenaRobot', 'ArenaRobotHero', 'ArenaSetting', 'ArenaAttribute', 'HeroSkillMap', 'HeroLevel',
          'HeroResource', 'Task', 'TowerFloor', 'TowerSetting', 'TowerHero', 'TowerAttribute', 'TowerDrop',
          'TowerItem', 'Totem', 'StatuePart', 'StatueAttributeLib', 'HomeFeature', 'TaskSetting', 'RecruitResult', 'BlacksmithEnhance']
for name in tables:
    key = name[0].lower() + name[1:] + 'Config'
    context = context.replace('static Excel() {', f'''static Excel() {{
 {key}=JsonConvert.DeserializeObject<{name}Config>(File.ReadAllText("Assets/Data/Jsons/Excels/{name}Config.bytes")).data;''')
for rel in [f'Config/client/{name}Config.cs' for name in tables] + [
        'Config/client/ExcelEnumDefine.cs', 'Systems/Battle/FightResolver.Arena.cs',
        'Systems/Tower/TowerSave.cs', 'Systems/Home/HomeVillageEntity.Statue.cs', 'Systems/Home/HomeVillageEntity.Tower.cs']:
    path = CLIENT / 'Assets/Scripts' / rel
    project = project.replace('</ItemGroup>', f'<Compile Include="{path.as_posix()}" />\n</ItemGroup>')
prefix = (ARENA / 'Test.cs').read_text().split('    static void Main()')[0]
prefix = prefix.replace('internal static class Test', 'internal static partial class Probe')
prefix = prefix.replace('static BlacksmithAttributes Attribute', 'internal static BlacksmithAttributes Attribute')
# Compile the unchanged production claim method with its external consumers stubbed out.
village = (CLIENT / 'Assets/Scripts/Systems/Home/HomeVillageEntity.cs').read_text(encoding='utf-8-sig')
start = village.index('    public bool Grant(Config.Task definition)')
end = village.index('\n    }', start) + 6
claim = 'using System.Linq;\npublic sealed partial class HomeVillageEntity\n{\n' + village[start:end] + '\n}\n'
(STAGE / 'Grant.cs').write_text(claim)
(STAGE / 'Probe.csproj').write_text(project)
(STAGE / 'Context.cs').write_text(context)
(STAGE / 'Test.cs').write_text(prefix + '}\n' + (HERE.parent.parent / 'tower-system/isolated/Cases.cs').read_text(encoding='utf8').replace('id == 61506', '(id == 61506 || id == 61507)').replace('        Milestones();','        Statues();').replace('        AllFloors();','') + (HERE / 'Cases.cs').read_text(encoding='utf8'))
result = subprocess.run(['dotnet', 'run', '--project', str(STAGE / 'Probe.csproj'), '-c', 'Release'],
                        cwd=CLIENT, stdout=subprocess.PIPE, stderr=subprocess.STDOUT)
(STAGE / 'raw.log').write_bytes(result.stdout)
print(result.stdout.decode('utf8', errors='replace'))
result.check_returncode()
sources = [CLIENT / 'Assets/Scripts/Systems' / file for file in (
    'Home/HomeVillageEntity.Statue.cs', 'Home/HomeVillageEntity.cs', 'Home/HomeVillageEntity.Tower.cs', 'Tower/TowerSave.cs',
    'Battle/FightResolver.cs', 'Battle/FightResolver.Arena.cs', 'Battle/FightResolver.Mechanics.cs',
    'Battle/FightRuleSnapshot.cs', 'Battle/FightReport.cs')]
sources.extend([HERE / 'Cases.cs', HERE / 'check.py', ROOT / 'tools/tower-system/isolated/Cases.cs'])
sources.extend(CLIENT / 'Assets/Data/Jsons/Excels' / (name + 'Config.bytes') for name in tables)
evidence = dict(scope='Detached .NET fixture, no Unity or player profile',
                sha256={p.relative_to(ROOT).as_posix(): hashlib.sha256(p.read_bytes()).hexdigest() for p in sources},
                records=[json.loads(x) for x in result.stdout.splitlines() if x.startswith(b'{')])
(STAGE / 'results.json').write_text(json.dumps(evidence, indent=2) + '\n', encoding='utf8')
