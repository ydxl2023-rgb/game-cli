"""Extract original portal GLSL variants and their exact material keyword matches."""
from pathlib import Path
import hashlib
import json

import lz4.block
from UnityPy.export.ShaderConverter import ShaderProgram
from UnityPy.streams import EndianBinaryReader


ROOT = Path(__file__).resolve().parents[4]
SOURCE = ROOT / "extracted-resources/assets/data/shaders/fxshader.shader.json"
EFFECTS = ROOT / "tools/first-battle/fidelity/strict/effects.json"
OUTPUT = Path(__file__).with_name("source-portal-shader")


def main():
    source = json.loads(SOURCE.read_text(encoding="utf-8"))
    effect_data = json.loads(EFFECTS.read_text(encoding="utf-8"))
    portal = next(effect for effect in effect_data["effects"] if effect["name"] == "e_chuansongmen_1")
    ids = {material for node in portal["nodes"] for component in node["components"]
           for material in component.get("materials", []) if material}
    binary = lz4.block.decompress(bytes(source["compressedBlob"]),
                                  uncompressed_size=source["decompressedLengths"][0][0])
    program = ShaderProgram(EndianBinaryReader(binary, endian="<"), (2022, 3, 61, 1))
    OUTPUT.mkdir(exist_ok=True)
    materials = []
    selected = set()
    for material in effect_data["materials"]:
        if material["id"] not in ids:
            continue
        native = material["data"]
        keywords = native.get("m_ValidKeywords", [])
        matches = [index for index, subprogram in enumerate(program.m_SubPrograms)
                   if set(subprogram.m_Keywords) == set(keywords)
                   and bytes(subprogram.m_ProgramCode).startswith(b"#ifdef VERTEX")]
        selected.update(matches)
        materials.append({"id": material["id"], "name": native["m_Name"],
                          "keywords": keywords, "programs": matches,
                          "shader": native["m_Shader"], "source": native})
    for index in sorted(selected):
        (OUTPUT / f"program-{index}.glsl").write_bytes(bytes(program.m_SubPrograms[index].m_ProgramCode))
    parsed = source["m_ParsedForm"]
    (OUTPUT / "parsed-form.json").write_text(json.dumps(parsed, indent=2), encoding="utf-8")
    report = {"source": str(SOURCE.relative_to(ROOT)),
              "sourceSha256": hashlib.sha256(SOURCE.read_bytes()).hexdigest(),
              "effectsSha256": hashlib.sha256(EFFECTS.read_bytes()).hexdigest(),
              "shaderName": parsed["m_Name"], "platforms": source["platforms"],
              "decompressedBytes": len(binary), "totalPrograms": len(program.m_SubPrograms),
              "selectedPrograms": sorted(selected), "materials": materials}
    (OUTPUT / "index.json").write_text(json.dumps(report, indent=2), encoding="utf-8")
    print(json.dumps({"output": str(OUTPUT), "programs": sorted(selected),
                      "matchedMaterials": sum(bool(row["programs"]) for row in materials),
                      "unmatchedMaterials": [row["name"] for row in materials if not row["programs"]]}))


if __name__ == "__main__":
    main()
