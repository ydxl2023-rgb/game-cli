"""Extract the exact original hero Ghost program and material inputs without Unity writes."""
from pathlib import Path
import hashlib
import json
import lz4.block
from UnityPy.export.ShaderConverter import ShaderProgram
from UnityPy.streams import EndianBinaryReader

ROOT = Path(__file__).resolve().parents[3]
HERE = Path(__file__).resolve().parent
SHADER = ROOT / "extracted-resources/assets/plugins/spine/runtime/spine-unity/shaders/spine-skeleton.shader.json"
MATERIAL = ROOT / "extracted-resources/assets/data/spines/hero_20025/hero_20025_material.mat.json"


def main():
    source = json.loads(SHADER.read_text(encoding="utf8"))
    material = json.loads(MATERIAL.read_text(encoding="utf8"))
    normal = source["m_ParsedForm"]["m_SubShaders"][0]["m_Passes"][0]
    indices = [row["m_BlobIndex"] for group in normal["progVertex"]["m_PlayerSubPrograms"] for row in group]
    assert indices == [1], indices
    binary = lz4.block.decompress(bytes(source["compressedBlob"]), uncompressed_size=source["decompressedLengths"][0][0])
    programs = ShaderProgram(EndianBinaryReader(binary, endian="<"), (2022, 3, 61, 1))
    program = programs.m_SubPrograms[indices[0]]
    code = bytes(program.m_ProgramCode)
    assert program.m_Keywords == [] and code.startswith(b"#ifdef VERTEX") and b"_GhostColor" in code
    folder = HERE / "source-ghost"
    folder.mkdir(exist_ok=True)
    (folder / "program-1.glsl").write_bytes(code)
    result = {
        "source": SHADER.relative_to(ROOT).as_posix(),
        "sourceSha256": hashlib.sha256(SHADER.read_bytes()).hexdigest(),
        "material": MATERIAL.relative_to(ROOT).as_posix(),
        "materialSha256": hashlib.sha256(MATERIAL.read_bytes()).hexdigest(),
        "materialShader": material["m_Shader"],
        "materialProperties": material["m_SavedProperties"],
        "shaderName": source["m_ParsedForm"]["m_Name"],
        "platforms": source["platforms"], "programCount": len(programs.m_SubPrograms),
        "normalBlobIndex": indices[0], "programSha256": hashlib.sha256(code).hexdigest(),
        "originalNormalState": normal["m_State"],
        "originalProperties": source["m_ParsedForm"]["m_PropInfo"],
        "target": "Assets/Scripts/Systems/Graveyard/Rendering/SourceSanctuarySkeleton.shader",
        "targetMechanism": "Exact original Normal arithmetic and raw vertex color; existing Spine Caster retained. Per-renderer _Ghost; private Spine material override handles; no source/shared material mutation.",
        "deadResult": "Original GhostColor=(1,1,1,1) yields luminance gray at unchanged alpha; this is not an invented translucent tint."
    }
    (folder / "index.json").write_text(json.dumps(result, ensure_ascii=False, indent=2), encoding="utf8")
    print(json.dumps({"program": indices[0], "programSha256": result["programSha256"], "bytes": len(code)}))


if __name__ == "__main__":
    main()
