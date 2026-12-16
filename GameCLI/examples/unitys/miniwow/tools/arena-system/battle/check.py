"""Run the production resolver against exported data without creating or changing a Unity save."""
from pathlib import Path
import subprocess

ROOT = Path(__file__).resolve().parents[3]
CLIENT = ROOT / 'client'
WORK = CLIENT / 'Library/GameCLI/ArenaSystem/battle/isolated'
REFERENCE = ROOT / 'tools/equipment-system/isolated/battle'
SCRIPTS = CLIENT / 'Assets/Scripts'
WORK.mkdir(parents=True, exist_ok=True)

# Use the existing isolated equipment DTOs and standalone Excel bootstrap. The test substitutes
# only the external roster/village and supplies configured level and skill-map inputs.
project = (REFERENCE/'Probe.csproj').read_text().replace('../../../../client/', CLIENT.as_posix()+'/')
context = (REFERENCE/'Context.cs').read_text().replace('public class HeroEntity {', '''public class HeroEntity {
 public static implicit operator bool(HeroEntity h) => h!=null;
 public static int[] ReadSkills(int heroId,int star) =>
     Config.Excel.heroSkillMapConfig[heroId*1000+star].Skills.ToArray();''')
context += '''public static class HeroResources {
 public static bool BattleReady(int id) => Config.Excel.heroResourceConfig[id].BattleReady;
}'''
tables = ['ArenaRobot', 'ArenaRobotHero', 'ArenaSetting', 'ArenaAttribute', 'HeroSkillMap', 'HeroResource', 'HeroLevel']
for table in tables:
    key = table[0].lower()+table[1:]+'Config'
    context = context.replace('static Excel() {',f'''static Excel() {{
 {key}=JsonConvert.DeserializeObject<{table}Config>(File.ReadAllText("Assets/Data/Jsons/Excels/{table}Config.bytes")).data;''')
for source in [f'Config/client/{t}Config.cs' for t in tables] + [
        'Systems/Battle/FightResolver.Arena.cs', 'Systems/Battle/ArenaBattleStatistics.cs']:
    project = project.replace('</ItemGroup>',f'<Compile Include="{(SCRIPTS/source).as_posix()}" />\n  </ItemGroup>')
(WORK/'Check.csproj').write_text(project)
(WORK/'Context.cs').write_text(context)
(WORK/'Test.cs').write_text((Path(__file__).parent/'Test.cs').read_text())
subprocess.run(['dotnet','run','--project',str(WORK/'Check.csproj'),'-c','Release'], cwd=CLIENT,check=True)
