"""Retain exact source shader-keyword and texture-sampler evidence for reused native effect import."""
import hashlib
import json
from pathlib import Path
import UnityPy

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
source = json.loads((HERE / "hero138-effects-source.json").read_text(encoding="utf-8"))
imports = json.loads((HERE / "hero138-effects-imports.json").read_text(encoding="utf-8"))
known = json.loads((ROOT / "tools/multi-party-battle/b/source-skill-shader-v10/index.json").read_text(encoding="utf-8"))
keywords = {tuple(sorted(row["keywords"])) for row in known["materials"]}
materials = []


def walk(node):
    if "material" in node:
        material = node["material"]
        key = tuple(sorted(material["m_ValidKeywords"]))
        assert key in keywords, (material["m_Name"], key)
        matches = [row for row in known["materials"] if tuple(sorted(row["keywords"])) == key]
        materials.append({"name": material["m_Name"], "keywords": key,
                          "alreadyPortedPrograms": sorted({value for row in matches for value in row["programs"]})})
    if "trail" in node:
        walk(node["trail"])
    for child in node.get("children", []):
        walk(child)


for effect in source:
    walk(effect)
bundle = next((ROOT / "research/downloaded-bundles").glob("assets_data_effects_textures_*.bundle"))
environment = UnityPy.load(str(bundle))
objects = {(obj.assets_file.name, str(obj.path_id)): obj for obj in environment.objects}
samplers = []
assetImports = []
for record in imports["assets"]:
    asset = HERE / "recovery/client" / record["destination"]
    assert hashlib.sha256(asset.read_bytes()).hexdigest() == record["sha256"]
    assetImports.append({**record, "source": asset.relative_to(ROOT).as_posix()})
    if record["type"] != "Texture2D":
        continue
    original = objects[(record["source_file"], record["path_id"])].read_typetree()
    samplers.append({"destination": record["destination"], "sourceCAB": record["source_file"],
                     "sourcePathID": record["path_id"], "settings": original["m_TextureSettings"]})
proof = {"shader": "Assets/Data/Widgets/BattleEntry/SourceBattleParticle.shader",
         "shaderSha256": hashlib.sha256((ROOT / "client/Assets/Data/Widgets/BattleEntry/SourceBattleParticle.shader").read_bytes()).hexdigest(),
         "originalShaderSha256": known["sourceSha256"], "materials": materials, "samplers": samplers,
         "imports": assetImports, "limitation": "Keyword/program reuse is static evidence; R still checks rendered particles and cleanup."}
(HERE / "hero138-effect-proof.json").write_text(json.dumps(proof, indent=2), encoding="utf-8")
print(json.dumps({"materials": len(materials), "samplers": len(samplers), "assetImports": len(assetImports)}))
