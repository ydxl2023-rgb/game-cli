"""Compile the isolated candidate against installed Unity references, without touching the Editor."""
from pathlib import Path
import hashlib
import json
import re
import xml.etree.ElementTree as ET

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
OUT = HERE / "compile-check"
OUT.mkdir(exist_ok=True)
sources = {}
for folder in ["Scripts", "Editor"]:
    for path in (ROOT / "client/Assets" / folder).rglob("*.cs"):
        sources[path.relative_to(ROOT).as_posix()] = path
for row in json.loads((HERE / "patch-manifest.json").read_text()):
    sources[row["path"]] = HERE / "candidate" / row["path"]
for name, target in [("UIHeroReward.cs", "client/Assets/Scripts/Systems/Recruit/UI/UIHeroReward.cs"),
                     ("VMHeroReward.cs", "client/Assets/Scripts/Systems/Recruit/VM/VMHeroReward.cs"),
                     ("MiniwowHeroRewardSetup.cs", "client/Assets/Editor/MiniwowHeroRewardSetup.cs")]:
    sources[target] = HERE / name
relative = "client/Assets/Scripts/Config/client/RecruitResultConfig.cs"
content = sources[relative].read_text(encoding="utf-8-sig")
request = json.loads((HERE / "source-table-request-b.json").read_text(encoding="utf-8"))
fields = ""
for field in request["addColumns"][0]["fields"]:
    name = field["name"]
    if re.search(r"public\s+\S+\s+" + name + r"\s*\{", content):
        continue
    kind = field["type"].replace("List<", "System.Collections.Generic.List<")
    fields += "        [JsonProperty] public " + kind + " " + name + " { get; private set; }\n"
position = content.index("        public static implicit operator")
target = OUT / "RecruitResultConfig.cs"
target.write_text(content[:position] + fields + content[position:], encoding="utf-8")
sources[relative] = target
aliases = "\n".join("        public const int " + row["ID"] + " = " + str(row["NumID"]) + ";"
                    for row in request["lang"] if row["ID"] in [
                        "TEXT_HERO_REWARD_SKILL_LEVEL", "TEXT_HERO_REWARD_SKILL_LOCKED"])
target = OUT / "CandidateTextAliases.cs"
target.write_text("namespace Config { public sealed partial class Excel {\n" + aliases + "\n} }", encoding="utf-8")
sources["candidate/ConfigAliases.cs"] = target
references = {}
for project in ["Assembly-CSharp.csproj", "Assembly-CSharp-Editor.csproj"]:
    tree = ET.parse(ROOT / "client" / project)
    for row in tree.getroot().iter("Reference"):
        hint = row.find("HintPath")
        if hint is None:
            continue
        path = Path(hint.text)
        if not path.is_absolute():
            path = ROOT / "client" / path
        if path.exists() and not path.name.startswith(("System.", "Microsoft.")) and path.name not in [
                "mscorlib.dll", "netstandard.dll", "Assembly-CSharp.dll", "Assembly-CSharp-Editor.dll"]:
            references[path.name] = path
for path in (ROOT / "client/Library/ScriptAssemblies").glob("*.dll"):
    if path.name not in ["Assembly-CSharp.dll", "Assembly-CSharp-Editor.dll"]:
        references[path.name] = path
registry = Path("C:/Users/Admin/.nuget/packages/microsoft.win32.registry/4.5.0/ref/netstandard2.0/Microsoft.Win32.Registry.dll")
if registry.exists():
    references[registry.name] = registry
document = ET.Element("Project", Sdk="Microsoft.NET.Sdk")
properties = ET.SubElement(document, "PropertyGroup")
for name, value in {"TargetFramework": "netstandard2.1", "EnableDefaultCompileItems": "false",
                    "DefineConstants": "UNITY_EDITOR;UNITY_2022_3;USE_OLD_TEXT", "AllowUnsafeBlocks": "true",
                    "LangVersion": "9", "NoWarn": "0436;0649;0169"}.items():
    ET.SubElement(properties, name).text = value
items = ET.SubElement(document, "ItemGroup")
for path in sources.values():
    ET.SubElement(items, "Compile", Include=path.as_posix())
for name, path in references.items():
    reference = ET.SubElement(items, "Reference", Include=name)
    ET.SubElement(reference, "HintPath").text = path.as_posix()
ET.SubElement(items, "Analyzer", Include=(ROOT / "client/Assets/WidgetGenerator.dll").as_posix())
ET.ElementTree(document).write(OUT / "OfflineUnity.csproj", encoding="utf-8", xml_declaration=True)
(OUT / "inputs.json").write_text(json.dumps({key: {"path": str(path),
    "sha256": hashlib.sha256(path.read_bytes()).hexdigest()} for key, path in sources.items()}, indent=2), encoding="utf-8")
print(json.dumps({"sources": len(sources), "references": len(references), "project": str(OUT / "OfflineUnity.csproj")}))
