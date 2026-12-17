"""Compile the paid realm battle path against real combat sources and a disposable in-memory village."""
from pathlib import Path
import re
import subprocess

root = Path(__file__).resolve().parents[2]
out = root / "client/Library/GameCLI/MysticBattle/probe"
out.mkdir(parents=True, exist_ok=True)
equipment = root/"tools/equipment-system/isolated/battle"
manor = root/"tools/manor-resource-system/isolated"
assets = root/"client/Assets/Scripts"
fixture = (manor/"Fixture.cs").read_text()
fixture = fixture.replace("public class HeroCard { }", "").replace("public class FightReport { }", "")
types = (equipment/"Context.cs").read_text()
fixture += types[types.index("public sealed class BlacksmithEquipment"):types.index("public class HomeVillageSave")]
paths = set(re.findall('<Compile Include="../../../../client/Assets/Scripts/(.*?)"', (equipment/"Probe.csproj").read_text()))
paths.update(re.findall('<Compile Include="[$][(]Sources[)]/(.*?)"', (Path(__file__).parent/"isolated/Realm.csproj").read_text()))
paths.update(["Systems/Home/HomeVillageEntity.MysticBattle.cs", "Systems/Hero/HeroResources.cs",
              "Systems/Hero/HeroProgress.cs"])
paths.update("Config/client/"+k+"Config.cs" for k in (
    "HeroLevel","HeroGrowth","HeroStar","HeroSkillMap","HeroResource","HomeSettlement","RecruitHero",
    "BlacksmithHero","VillageSetting"))
files = sorted({file for path in paths for file in assets.glob(path)})
init = []
for file in files:
    if file.stem.endswith("Config"):
        name = file.stem[:-6]
        binding = name[0].lower()+name[1:]+"Config"
        if binding+" =" not in fixture:
            init.append(f"            {binding} = Load<{name}>();")
fixture = fixture.replace("            manorGlobalConfig =", "\n".join(init)+"\n            manorGlobalConfig =")
(out/"Fixture.cs").write_text(fixture)
files += [out/"Fixture.cs",Path(__file__).with_name("BattleProbe.cs")]
includes = "\n".join(f'    <Compile Include="{p.as_posix()}" />' for p in files)
project = out/"RealmBattle.csproj"
project.write_text(f"""<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>
    <OutputType>Exe</OutputType>
    <EnableDefaultCompileItems>false</EnableDefaultCompileItems>
  </PropertyGroup>
  <ItemGroup>
    <Reference Include="Newtonsoft.Json">
      <HintPath>$(MSBuildSDKsPath)/../Newtonsoft.Json.dll</HintPath>
    </Reference>
{includes}
  </ItemGroup>
</Project>
""")
with (out/"result.log").open("w",encoding="utf-8") as log:
    result = subprocess.run(["dotnet","run","--project",str(project),"-c","Release"], cwd=root,
                            stdout=log, stderr=subprocess.STDOUT)
print((out/"result.log").read_text())
raise SystemExit(result.returncode)
