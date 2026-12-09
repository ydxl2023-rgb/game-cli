"""Compile current actual main sources with only the isolated HUD delta overlaid; no Unity execution."""
from pathlib import Path
import hashlib
import json
import xml.etree.ElementTree as ET

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[3]
WORK = Path("D:/sv_client/miniwow-mw-b/GameCLI/examples/unitys/miniwow")
OUT = HERE / "compile"
OUT.mkdir(exist_ok=True)
base = ET.parse(ROOT / "tools/multi-party-battle/b/compile-check-rewards-v14/RewardsCheck.csproj")
project = base.getroot()
for group in project.findall("ItemGroup"):
    for item in list(group):
        if item.tag == "Compile" or item.tag == "Reference" and item.attrib.get("Include") in ["Assembly-CSharp", "Assembly-CSharp-Editor"]:
            group.remove(item)
sources = {}
for folder in ["Scripts", "Editor"]:
    for path in (ROOT / "client/Assets" / folder).rglob("*.cs"):
        sources[path.relative_to(ROOT).as_posix()] = path
overlays = ["Assets/Scripts/Systems/BattleEntry/BattlePassageView.cs",
            "Assets/Scripts/Systems/BattleEntry/BattleLaneView.cs",
            "Assets/Scripts/Systems/BattleEntry/BattleMemberHud.cs",
            "Assets/Scripts/Systems/BattleEntry/BattleMemberMask.cs",
            "Assets/Editor/MiniwowBattleMemberHudSetup.cs"]
for relative in overlays:
    sources["client/" + relative] = WORK / "client" / relative
group = ET.SubElement(project, "ItemGroup")
for path in sources.values():
    ET.SubElement(group, "Compile", {"Include": path.as_posix()})
base.write(OUT / "MemberHudCheck.csproj", encoding="utf-8", xml_declaration=False)
(OUT / "inputs.json").write_text(json.dumps({relative: {"path": str(path), "sha256": hashlib.sha256(path.read_bytes()).hexdigest()}
                                             for relative, path in sources.items()}, indent=2), encoding="utf-8")
print(json.dumps({"sources": len(sources), "isolatedOverlays": len(overlays)}))
