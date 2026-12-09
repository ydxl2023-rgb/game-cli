"""Read original serialized objects only; no Unity editor or project mutation."""
from pathlib import Path
import hashlib
import json
import struct
import sys

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[4]
sys.path.insert(0, str(ROOT / "research/python-libs"))
import UnityPy

source = ROOT / "extracted-resources/webdata/data.unity3d"
environment = UnityPy.load(str(source))
objects = list(environment.objects)
rows = []
for obj in objects:
    if obj.type.name != "GameObject":
        continue
    tree = obj.read_typetree()
    if tree.get("m_Name") != "Stage Camera":
        continue
    row = {"gameObjectFile": obj.assets_file.name, "gameObjectPathId": obj.path_id, "gameObject": tree, "components": []}
    for entry in tree["m_Component"]:
        pointer = entry["component"]
        assert pointer["m_FileID"] == 0
        component = obj.assets_file.objects[pointer["m_PathID"]]
        item = {"pathId": component.path_id, "type": component.type.name}
        if component.type.name != "MonoBehaviour":
            item["tree"] = component.read_typetree()
        else:
            raw = component.get_raw_data()
            item["rawHex"] = raw.hex()
            item["sha256"] = hashlib.sha256(raw).hexdigest()
            file_id, path_id = struct.unpack_from("<iq", raw, 16)
            external = str(obj.assets_file.externals[file_id - 1].path)
            item["scriptPPtr"] = {"fileId": file_id, "pathId": path_id, "external": external}
            item["scripts"] = [{"file": other.assets_file.name, "pathId": other.path_id, "tree": other.read_typetree()}
                               for other in objects if other.type.name == "MonoScript" and other.path_id == path_id
                               and Path(other.assets_file.name).name == Path(external).name]
            assert len(item["scripts"]) == 1
        row["components"].append(item)
    rows.append(row)
assert len(rows) == 1
result = {"scope": "Original serialized objects and resolved script; no native method bodies recovered.",
          "source": str(source.relative_to(ROOT)), "sourceSha256": hashlib.sha256(source.read_bytes()).hexdigest(),
          "unityPyVersion": UnityPy.__version__, "rows": rows}
output = HERE / "original-stage-camera-objects-reproduced.json"
output.write_text(json.dumps(result, indent=2), encoding="utf8")
print(json.dumps({"output": str(output), "rows": len(rows)}))
