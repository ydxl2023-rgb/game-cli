"""Retain the exact unlit UberShader programs selected by the original map material."""
from pathlib import Path
import hashlib
import json
import lz4.block
from UnityPy.export.ShaderConverter import ShaderProgram
from UnityPy.streams import EndianBinaryReader

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[3]
SOURCE = ROOT / "extracted-resources/assets/data/shaders/uberlit.shader.json"
source = json.loads(SOURCE.read_text(encoding="utf8"))
effects = json.loads((HERE.parent / "strict/effects.json").read_text(encoding="utf8"))
material = next(item for item in effects["materials"] if item["id"] == "1053061750263196806")
binary = lz4.block.decompress(bytes(source["compressedBlob"]),
                              uncompressed_size=source["decompressedLengths"][0][0])
program = ShaderProgram(EndianBinaryReader(binary, endian="<"), (2022, 3, 61, 1))
keywords = set(material["data"]["m_ValidKeywords"])
selected = [i for i, part in enumerate(program.m_SubPrograms)
            if set(part.m_Keywords) == keywords | {"DIRECTIONAL"}
            and bytes(part.m_ProgramCode).startswith(b"#ifdef VERTEX")]
output = HERE / "source-map-shader"
output.mkdir(exist_ok=True)
for index in selected:
    (output / f"program-{index}.glsl").write_bytes(bytes(program.m_SubPrograms[index].m_ProgramCode))
(output / "parsed-form.json").write_text(json.dumps(source["m_ParsedForm"], indent=2), encoding="utf8")
(output / "index.json").write_text(json.dumps(dict(
    source=str(SOURCE.relative_to(ROOT)), sourceSha256=hashlib.sha256(SOURCE.read_bytes()).hexdigest(),
    decompressedBytes=len(binary), totalPrograms=len(program.m_SubPrograms), shader=source["m_ParsedForm"]["m_Name"],
    selectedPrograms=selected, material=material), indent=2), encoding="utf8")
print(json.dumps(dict(selected=selected, keywords=sorted(keywords))))
