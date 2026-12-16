"""Exercise production attribute projection and report resolvers without opening Unity or player data."""
import hashlib
import json
import re
import subprocess
from pathlib import Path

HERE = Path(__file__).resolve().parent
PRODUCT = HERE.parents[2]
CLIENT = PRODUCT / 'client'
SRC = CLIENT / 'Assets/Scripts'
BASE = PRODUCT / 'tools/equipment-system/isolated/battle'
OUT = CLIENT / 'Library/GameCLI/StatueSystem/battle'
OUT.mkdir(parents=True, exist_ok=True)


def method(path, signature):
    source = (SRC / 'Systems' / path).read_text(encoding='utf-8-sig')
    start = source.index('    ' + signature)
    return source[start:source.index('\n    }', start) + 6] + '\n'


project = (BASE / 'Probe.csproj').read_text().replace('../../../../client/', CLIENT.as_posix() + '/')
context = (BASE / 'Context.cs').read_text()
context = 'using System.Linq; using Config;\n' + context
context = context.replace('public class HomeVillageSave {', 'public sealed partial class HomeVillageSave {')
hero = 'Hero/HeroProgress.cs'
smith = 'Blacksmith/BlacksmithEntity.cs'
statue = 'Home/HomeVillageEntity.Statue.cs'
tower = 'Tower/TowerSave.cs'
for source, name in [(statue, 'StatueAffix'), (tower, 'TotemInstance')]:
    body = (SRC / 'Systems' / source).read_text(encoding='utf-8-sig')
    start = body.index('public sealed class ' + name)
    context += '\n' + body[start:body.index('\n}', start) + 2]
context += '\npublic sealed partial class HomeVillageSave {\n' + method(statue, 'internal int StatuePartId(') + '}'
context = context.replace('public class HeroEntity {', '''public class HeroEntity {
 public static implicit operator bool(HeroEntity h) => h!=null;
 public static int ReadLevel(HomeVillageSave save,int id)=>save.level;
 public static int ReadStar(HomeVillageSave save,int id)=>save.star;
''' + method(hero, 'public static int ReadBase(') + method(hero, 'public static int[] ReadSkills('))
context = context.replace('public static BlacksmithAttributes CaptureAttributes(HomeVillageSave save,int id)=>save.a;',
                          method(smith, 'internal static BlacksmithAttributes CaptureAttributes(HomeVillageSave village, int heroId)')
                          + method(smith, 'internal static BlacksmithAttributes CaptureAttributes(HomeVillageSave village, int heroId, int previewStar)'))
tables = '''ArenaRobot ArenaRobotHero ArenaSetting ArenaAttribute HeroSkillMap HeroLevel HeroGrowth HeroStar
HeroResource TowerFloor TowerSetting TowerHero TowerAttribute Totem StatuePart StatueAttribute StatueAttributeLib BlacksmithHero
BlacksmithEnhance BlacksmithSetting BlacksmithAffixPack'''.split()
for name in tables:
    key = name[0].lower() + name[1:] + 'Config'
    context = context.replace('static Excel() {', f'''static Excel() {{
 {key}=JsonConvert.DeserializeObject<{name}Config>(File.ReadAllText("Assets/Data/Jsons/Excels/{name}Config.bytes")).data;''')
for rel in [f'Config/client/{name}Config.cs' for name in tables] + [
        'Config/client/ExcelEnumDefine.cs', 'Systems/Battle/FightResolver.Arena.cs',
        'Systems/Home/HomeVillageEntity.StatueAttributes.cs']:
    project = project.replace('</ItemGroup>', f'<Compile Include="{(SRC / rel).as_posix()}" />\n</ItemGroup>')

(OUT / 'Probe.csproj').write_text(project)
(OUT / 'Context.cs').write_text(context)
(OUT / 'Test.cs').write_bytes((HERE / 'Cases.cs').read_bytes())
run = subprocess.run(['dotnet', 'run', '--project', str(OUT / 'Probe.csproj'), '-c', 'Release', '--', str(OUT)],
                     cwd=CLIENT, stdout=subprocess.PIPE, stderr=subprocess.STDOUT)
(OUT / 'raw.log').write_bytes(run.stdout)
print(run.stdout.decode('utf8', errors='replace'))
run.check_returncode()
files = [Path(x) for x in re.findall(r'<Compile Include="([^"]+)"', project)]
files.extend(CLIENT / x for x in re.findall(r'File.ReadAllText\("([^"]+)"', context))
files.extend(SRC / 'Systems' / source for source in (hero, smith, statue, tower))
files.extend([BASE / 'Context.cs', BASE / 'Probe.csproj', OUT / 'reports.json', OUT / 'raw.log',
              HERE / 'Cases.cs', HERE / 'check.py'])
evidence = dict(scope='Isolated battle calculation using fixture inventory and detached owner records',
                sha256={f.relative_to(PRODUCT).as_posix(): hashlib.sha256(f.read_bytes()).hexdigest() for f in files},
                records=[json.loads(x) for x in run.stdout.splitlines() if x.startswith(b'{')])
assert evidence['records']
(OUT / 'results.json').write_text(json.dumps(evidence, indent=2) + '\n', encoding='utf8')
