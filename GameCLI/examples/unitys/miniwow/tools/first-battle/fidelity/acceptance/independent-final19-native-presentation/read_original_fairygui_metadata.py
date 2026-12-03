"""Inspect retained v31 type contracts. Metadata contains no native method bodies."""
from pathlib import Path
import hashlib
import json
import struct

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[4]
source = ROOT / "extracted-resources/webdata/Il2CppData/Metadata/global-metadata.dat"
data = source.read_bytes()
assert struct.unpack_from("<II", data) == (0xFAB11BAF, 31)
header = struct.unpack_from("<62i", data, 8)
tables = {index // 2: (header[index], header[index + 1]) for index in range(0, 62, 2)}
string_base, string_size = tables[2]
type_base, type_size = tables[19]
image_base, image_size = tables[20]
field_base, field_size = tables[11]
method_base, method_size = tables[5]
assert type_size % 88 == 0 and image_size % 40 == 0 and method_size % 36 == 0 and field_size % 12 == 0

def text(index):
    assert 0 <= index < string_size
    start = string_base + index
    return data[start:data.index(b"\0", start)].decode("utf8")

images = []
for index in range(image_size // 40):
    row = struct.unpack_from("<10i", data, image_base + index * 40)
    images.append({"name": text(row[0]), "typeStart": row[2], "typeCount": row[3]})
names = {"StageCamera", "GoWrapper", "GComponent", "GObject", "GProgressBar"}
types = []
for index in range(type_size // 88):
    row = struct.unpack_from("<16i8H2I", data, type_base + index * 88)
    name = text(row[0])
    if text(row[1]) != "FairyGUI" or name not in names:
        continue
    image = next(image for image in images if image["typeStart"] <= index < image["typeStart"] + image["typeCount"])
    fields, methods = [], []
    for offset in range(row[18]):
        field = struct.unpack_from("<3i", data, field_base + (row[8] + offset) * 12)
        fields.append({"name": text(field[0]), "typeIndex": field[1], "token": hex(field[2])})
    for offset in range(row[16]):
        method = struct.unpack_from("<7i4H", data, method_base + (row[9] + offset) * 36)
        methods.append({"name": text(method[0]), "parameterCount": method[-1], "token": hex(method[6])})
    types.append({"index": index, "namespace": text(row[1]), "name": name, "assembly": image["name"],
                  "fields": fields, "methods": methods})
assert {item["name"] for item in types} == names
result = {"scope": "Original v31 IL2CPP metadata contracts only, no method bodies",
          "sha256": hashlib.sha256(data).hexdigest(), "types": types}
output = HERE / "original-fairygui-type-contracts-reproduced.json"
output.write_text(json.dumps(result, indent=2), encoding="utf8")
previous = json.loads((HERE / "original-fairygui-type-contracts.json").read_text(encoding="utf8"))
assert result == previous
print(json.dumps({"output": str(output), "matchesPriorExtraction": True, "types": len(types)}))
