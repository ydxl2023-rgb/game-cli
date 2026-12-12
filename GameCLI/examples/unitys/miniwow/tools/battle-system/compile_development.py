"""Compile an offline diagnostic snapshot against the unique installed Unity assemblies.

Config additions exist only under client/Library. This does not import, export, generate product code,
open Unity, or replace A's formal compile and independent runtime acceptance.
"""
from pathlib import Path
import hashlib
import json
import re
import subprocess
import xml.etree.ElementTree as ET
from xml.sax.saxutils import escape

PRODUCT = Path(__file__).resolve().parents[2]
MAIN = Path("D:/sv_client/game-cli/GameCLI/examples/unitys/miniwow")
OUT = PRODUCT / "client/Library/GameCLI/BattleSystem/development/compile"


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    sources = {path.relative_to(PRODUCT).as_posix(): path
               for folder in ("Scripts", "Editor")
               for path in (PRODUCT / "client/Assets" / folder).rglob("*.cs")}
    sheets = {}
    aliases = {}
    for filename in ("battle-source-plan.json", "settlement-source-delta.json", "projectile-source-delta.json"):
        plan = json.loads((PRODUCT / "tools/battle-system/config" / filename).read_text(encoding="utf-8"))
        for sheet in plan["sheets"]:
            if sheet["sheet"] == "CommonText":
                aliases.update({row["ID"]: row["NumID"] for row in sheet["rows"]})
            fields = sheets.setdefault(sheet["sheet"], {})
            fields.update(dict(sheet["fields"]))
    extra = "using System.Collections.Generic; using Newtonsoft.Json; namespace Config {\n"
    excel = []
    for name, fields in sheets.items():
        if name == "CommonText":
            continue
        relative = "client/Assets/Scripts/Config/client/" + name + "Config.cs"
        fields = list(fields.items())
        if relative in sources:
            text = sources[relative].read_text(encoding="utf-8-sig")
            members = ""
            for field, kind in fields:
                if not re.search(r"public\s+[\w<>]+\s+" + re.escape(field) + r"\s*\{", text):
                    members += "[JsonProperty] public " + kind + " " + field + " { get; private set; }\n"
            if members:
                marker = re.search(r"public class " + re.escape(name) + r"\s*\{", text)
                text = text[:marker.end()] + "\n" + members + text[marker.end():]
                path = OUT / (name + "Config.cs")
                path.write_text(text, encoding="utf-8")
                sources[relative] = path
        else:
            extra += "public class " + name + " {\n"
            for field, kind in fields:
                extra += "[JsonProperty] public " + kind + " " + field + " { get; private set; }\n"
            extra += "}\n"
            excel.append("public static readonly IReadOnlyDictionary<int," + name + "> "
                         + name[0].lower() + name[1:] + "Config;\n")
    extra += "public partial class Excel {\n" + "".join(excel) + "}\n}\n"
    alias_source = sources["client/Assets/Scripts/Config/client/CommonTextConfig.cs"].read_text(encoding="utf-8-sig")
    constants = ''.join("public const int " + alias + " = " + str(value) + ";\n"
                        for alias, value in aliases.items() if not re.search(r'\b' + re.escape(alias) + r'\b', alias_source))
    extra += "namespace Config { public partial class Excel {\n" + constants + "} }\n"
    schema = OUT / "DiagnosticSchema.cs"
    schema.write_text(extra, encoding="utf-8")
    sources["diagnostic/DiagnosticSchema.cs"] = schema
    relative = "client/Assets/Scripts/Config/common/Excel.cs"
    text = sources[relative].read_text(encoding="utf-8-sig")
    text = re.sub(r"public (static )?class Excel", r"public \1partial class Excel", text)
    path = OUT / "Excel.cs"
    path.write_text(text, encoding="utf-8")
    sources[relative] = path
    evidence = {}
    frozen = {}
    for name, source in sources.items():
        payload = source.read_bytes()
        path = OUT / "snapshot" / name
        path.parent.mkdir(parents=True, exist_ok=True)
        path.write_bytes(payload)
        frozen[name] = path
        evidence[name] = {"sourcePath": str(source), "compilePath": str(path),
                          "sha256": hashlib.sha256(payload).hexdigest()}
    sources = frozen
    references = {}
    for name in ("Assembly-CSharp.csproj", "Assembly-CSharp-Editor.csproj"):
        for reference in ET.parse(MAIN / "client" / name).getroot().iter("Reference"):
            hint = reference.find("HintPath")
            if hint is None:
                continue
            path = Path(hint.text)
            if not path.is_absolute():
                path = MAIN / "client" / path
            if path.exists() and not path.name.startswith(("System.", "Microsoft.")) \
                    and path.name not in ("mscorlib.dll", "netstandard.dll"):
                references[path.name] = path
    for path in (MAIN / "client/Library/ScriptAssemblies").glob("*.dll"):
        if path.name not in ("Assembly-CSharp.dll", "Assembly-CSharp-Editor.dll"):
            references[path.name] = path
    registry = Path("C:/Users/Admin/.nuget/packages/microsoft.win32.registry/4.5.0/ref/netstandard2.0/Microsoft.Win32.Registry.dll")
    if registry.exists():
        references[registry.name] = registry
    project = ('<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><TargetFramework>netstandard2.1</TargetFramework>'
               '<EnableDefaultCompileItems>false</EnableDefaultCompileItems>'
               '<DefineConstants>UNITY_EDITOR;UNITY_2022_3;USE_OLD_TEXT</DefineConstants>'
               '<AllowUnsafeBlocks>true</AllowUnsafeBlocks><LangVersion>9</LangVersion>'
               '<NoWarn>0436;0649;0169</NoWarn></PropertyGroup><ItemGroup>')
    for path in sources.values():
        project += '<Compile Include="' + escape(path.as_posix()) + '" />'
    for name, path in references.items():
        project += '<Reference Include="' + escape(name) + '"><HintPath>' + escape(path.as_posix()) + '</HintPath></Reference>'
    project += '<Analyzer Include="' + escape((MAIN / 'client/Assets/WidgetGenerator.dll').as_posix()) + '" />'
    project += '</ItemGroup></Project>'
    target = OUT / "OfflineDevelopment.csproj"
    target.write_text(project, encoding="utf-8")
    (OUT / "input-manifest.json").write_text(json.dumps(evidence, indent=2), encoding="utf-8")
    result = subprocess.run(["dotnet", "build", str(target), "--nologo"], capture_output=True, encoding="utf-8")
    (OUT / "build.log").write_text(result.stdout + result.stderr, encoding="utf-8")
    print(json.dumps({"exitCode": result.returncode, "sources": len(sources), "references": len(references),
                      "output": str(OUT)}))
    if result.returncode:
        print(result.stdout[-12000:] + result.stderr[-2000:])
    raise SystemExit(result.returncode)


if __name__ == "__main__":
    main()
