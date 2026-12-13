"""Run retained independent semantic probes on immutable CURRENT resolver copies.

Only B05/B06/B07 of the frozen whole batch calls this runner. It reads current
exported bytes and generated schema, never a live workbook or Unity. The 686 old
field-equality rows are not described as 686 execution tests.
"""
import hashlib
import json
from pathlib import Path
import re
import shutil
import subprocess

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[3]
OLD = Path("D:/sv_client/miniwow-parallel-battle-20261211/GameCLI/examples/unitys/miniwow/tools/battle-system/acceptance")


def sha(path):
    return hashlib.sha256(Path(path).read_bytes()).hexdigest()


def run(output, execute=True):
    output = Path(output)
    output.mkdir(parents=True, exist_ok=False)
    source_rows = []
    for name in ("FightReport.cs", "FightResolver.cs", "FightResolver.Legacy.cs", "FightRuleSnapshot.cs",
                 "FightResolver.Mechanics.cs", "FightSkillEffectType.cs", "FightSnapshotConverter.cs"):
        path = ROOT / "client/Assets/Scripts/Systems/Battle" / name
        target = output / name
        shutil.copyfile(path, target)
        source_rows.append({"source": str(path), "sha256": sha(path), "copy": str(target)})
    names = ("FightRule", "FightModel", "FightLane", "FightWave", "FightPlay", "BattleEntry", "FightSkill",
             "FightSkillEffect", "FightBuff", "FightModelSkill", "FightBuffPlay", "FightBuffShow", "FightProjectile",
             "ExploreDispatchEvent", "ExploreDispatchSetting")
    code = ["using System.Collections.Generic; namespace Config {"]
    table_rows = []
    for name in names:
        schema = ROOT / f"client/Assets/Scripts/Config/client/{name}Config.cs"
        fields = re.findall(r"public\s+([\w<>]+)\s+(\w+)\s*\{\s*get;\s*private set;", schema.read_text(encoding="utf-8-sig"))
        assert fields and any(field == "ID" for _, field in fields), name
        code.append("public class " + name + " {")
        for kind, field in fields:
            default = " = new " + kind + "();" if kind.startswith("List<") else ""
            code.append(f"public {kind} {field} {{get;set;}}{default}")
        code.append("}")
        path = ROOT / f"client/Assets/Data/Jsons/Excels/{name}Config.bytes"
        rows = json.loads(path.read_bytes())["data"]
        (output / (name + ".json")).write_text(json.dumps(list(rows.values())), encoding="utf-8")
        table_rows.append({"source": str(path), "sha256": sha(path), "schema": str(schema), "schemaSha256": sha(schema)})
    code.append("public static class Excel {")
    code.extend(f"public static IReadOnlyDictionary<int,{name}> {name[0].lower()+name[1:]}Config;" for name in names)
    code.append("}}")
    (output / "DiagnosticConfig.cs").write_text("\n".join(code), encoding="utf-8")
    environment = """using System;
public sealed class HeroEntity { public int configurationId; public int healthPercent; public long health; }
public sealed class BlacksmithAttributes { public int ruleVersion; public int heroId; public int level; public int star;
public int[] skillIds; public long power; public int baseAttack; public int baseHealth; public int baseArmor; public int equipmentAttack;
public int equipmentHealth; public int equipmentArmor; public long[] equipmentIds=Array.Empty<long>(); }
public sealed class ExploreRandomEventSave { public string eventId; public int defId; }
public static class CommonText { public static string Get(int id,params object[] args) { return id.ToString(); } }
"""
    (output / "Environment.cs").write_text(environment, encoding="utf-8")
    prior = OLD / "RuleSemanticReview.cs"
    body = prior.read_text(encoding="utf-8-sig")
    old_call = "CompleteCombatant(participant, Config.Excel.fightModelConfig[model])"
    assert body.count(old_call) == 1
    body = body.replace(old_call, old_call[:-1] + ", new FightRuleSnapshot(101005))")
    body = body.replace("public static class RuleSemanticReviewProgram", "public static class OriginalSemanticProgram")
    (output / prior.name).write_text(body, encoding="utf-8")
    shutil.copyfile(HERE / "SpeedChecks.cs", output / "SpeedChecks.cs")
    shutil.copyfile(HERE / "ClosureChecks.cs", output / "ClosureChecks.cs")
    shutil.copyfile(ROOT / "tools/hero-system/completion/mechanism-types.json", output / "MechanismTypes.json")
    for name, target in (("heroskill", "OriginalHeroSkills"), ("heroskilleffect", "OriginalHeroSkillEffects")):
        shutil.copyfile(ROOT / f"research/config-study/tables/tb{name}.json", output / (target + ".json"))
    shutil.copyfile(ROOT / "research/config-study/tables/tbherostarmaptoskilllist.json", output / "OriginalHeroMaps.json")
    shutil.copyfile(ROOT / "research/config-study/tables/tbskillplay.json", output / "OriginalSkillPlays.json")
    reference = ROOT / "client/Library/ScriptAssemblies/Newtonsoft.Json.dll"
    if not reference.is_file():
        matches = list((ROOT / "client/Library/PackageCache").glob("com.unity.nuget.newtonsoft-json*/Runtime/Newtonsoft.Json.dll"))
        assert len(matches) == 1, "Resolve the current Unity compiler Newtonsoft reference explicitly"
        reference = matches[0]
    assert reference.is_file()
    project = '<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType>' \
        '<StartupObject>CompletionNumericProgram</StartupObject><TargetFramework>net10.0</TargetFramework>' \
        '<NoWarn>0649</NoWarn></PropertyGroup><ItemGroup><Reference Include="Newtonsoft.Json"><HintPath>' \
        + str(reference) + '</HintPath></Reference></ItemGroup></Project>'
    (output / "Review.csproj").write_text(project, encoding="utf-8")
    command = ["dotnet", "run", "--project", "Review.csproj"] if execute else ["dotnet", "build", "Review.csproj", "--nologo"]
    process = subprocess.run(command, cwd=output,
        capture_output=True, text=True, encoding="utf-8", errors="replace", timeout=180)
    results = output / "results.json"
    record = {"sourceFiles": source_rows, "tables": table_rows, "reference": str(reference),
        "referenceSha256": sha(reference), "testSource": str(prior), "testSourceSha256": sha(prior),
        "declaredToolAdaptation": "Only CompleteCombatant now requires the actual FightRuleSnapshot parameter; original semantic assertions unchanged.",
        "newSpeedFixture": str(HERE / "SpeedChecks.cs"), "newSpeedSha256": sha(HERE / "SpeedChecks.cs"),
        "closureFixture": str(HERE / "ClosureChecks.cs"), "closureSha256": sha(HERE / "ClosureChecks.cs"),
        "originalNumericInputs": [{"path": str(ROOT / f"research/config-study/tables/tb{name}.json"),
            "sha256": sha(ROOT / f"research/config-study/tables/tb{name}.json")}
            for name in ("heroskill", "heroskilleffect", "herostarmaptoskilllist", "skillplay")],
        "originalPlayProjection": "Only detached numeric inputs add source ID/animation/hit/damage/tail fields for unimported plays. Formal plays remain unchanged; no resource, native playback or production qualification claim.",
        "command": command, "cwd": str(output), "numericalRulesExecuted": execute,
        "exit": process.returncode, "stdout": process.stdout, "stderr": process.stderr,
        "cases": json.loads(results.read_bytes()) if results.is_file() else [],
        "sourceChanged": [row["source"] for row in source_rows if sha(row["source"]) != row["sha256"]],
        "unityCalled": False, "productWritten": False, "naturalClaimed": False}
    (output / "compile-run.json").write_text(json.dumps(record, ensure_ascii=False, indent=2), encoding="utf-8")
    return record
