"""Resolve recovered effect type trees, object identities and native dependencies."""
from collections import defaultdict
from pathlib import Path
import json
import shutil

ROOT = Path(__file__).resolve().parents[4]
OUT = Path(__file__).resolve().parent
ROWS = json.loads((ROOT / "extracted-resources/path-manifest.json").read_text(encoding="utf8"))["files"]
GROUPS = defaultdict(list)
for row in ROWS:
    GROUPS[row["asset_id"]].append(row)
JSON_ROWS = [row for row in ROWS if row["restored_path"].endswith(".json")]
DATA = {row["asset_id"]: json.loads((ROOT / row["restored_path"]).read_text(encoding="utf8"))
        for row in JSON_ROWS if row["type"] in {
            "AssetBundle", "GameObject", "Transform", "ParticleSystem", "ParticleSystemRenderer",
            "MeshFilter", "MeshRenderer", "Material"}}
PATHS = {row["original_path"]: row for row in ROWS if row["original_path"]}
for row in ROWS:
    if row["original_path"] and row["restored_path"].endswith((".obj", ".png")):
        PATHS[row["original_path"]] = row
POINTERS = {}
for row in JSON_ROWS:
    if row["type"] == "AssetBundle":
        for path, entry in DATA[row["asset_id"]]["m_Container"]:
            if path in PATHS:
                POINTERS[str(entry["asset"]["m_PathID"])] = PATHS[path]
    if row["name"].lstrip("-").isdigit():
        POINTERS[row["name"]] = row

TRANSFORMS = {row["name"]: DATA[row["asset_id"]] for row in JSON_ROWS if row["type"] == "Transform"}
for row in JSON_ROWS:
    if row["type"] != "GameObject":
        continue
    value = DATA[row["asset_id"]]
    for part in value["m_Component"]:
        transform = TRANSFORMS.get(str(part["component"]["m_PathID"]))
        if transform:
            POINTERS[str(transform["m_GameObject"]["m_PathID"])] = row
            break

# FBX meshes are linked by the recovered MeshFilter and its owning object name.
for row in JSON_ROWS:
    if row["type"] != "MeshFilter":
        continue
    value = DATA[row["asset_id"]]
    owner = POINTERS.get(str(value["m_GameObject"]["m_PathID"]))
    if not owner:
        continue
    candidates = [item for item in ROWS if item["type"] == "Mesh" and item["source"] == row["source"]
                  and item["name"] == owner["name"] and item["restored_path"].endswith(".obj")]
    if len(candidates) == 1:
        POINTERS[str(value["m_Mesh"]["m_PathID"])] = candidates[0]

DEST = ROOT / "client/Assets/Data/Scenes/FirstBattle/Effects"
DEST.mkdir(exist_ok=True)
effects = []
materials = {}
textures = {}
meshes = {}
missing = []

def dependency(pointer, kind, owner_name=None):
    key = str(pointer["m_PathID"])
    if key == "0":
        return None
    if kind == "Mesh" and key == "10209":
        return "builtin:Plane"
    row = POINTERS.get(key)
    if row and kind == "Mesh" and row["type"] != "Mesh":
        matches = [item for item in ROWS if item["type"] == "Mesh" and item["source"] == row["source"]
                   and item["name"] == row["name"].removesuffix("Avatar")
                   and item["restored_path"].endswith(".obj")]
        row = matches[0] if len(matches) == 1 else row
    if kind == "Mesh" and row and owner_name:
        matches = [item for item in ROWS if item["type"] == "Mesh"
                   and item["original_path"] == row["original_path"]
                   and item["name"] == owner_name and item["restored_path"].endswith(".obj")]
        if len(matches) == 1:
            row = matches[0]
    if not row:
        missing.append(dict(type=kind, pathId=key))
        return None
    if kind == "Material":
        if key not in materials:
            raw = DATA[row["asset_id"]]
            materials[key] = dict(id=key, name=row["name"], data=raw, textures={})
            for name, value in raw["m_SavedProperties"]["m_TexEnvs"]:
                ref = value["m_Texture"]
                if ref["m_PathID"]:
                    materials[key]["textures"][name] = dependency(ref, "Texture2D")
    elif kind in ("Texture2D", "Mesh"):
        suffix = ".png" if kind == "Texture2D" else ".obj"
        payloads = [item for item in GROUPS[row["asset_id"]] if item["restored_path"].endswith(suffix)]
        if not payloads:
            missing.append(dict(type=kind, pathId=key, name=row["name"]))
            return None
        payload = payloads[0]
        name = row["name"] + "_" + row["asset_id"][:12] + suffix
        shutil.copyfile(ROOT / payload["restored_path"], DEST / name)
        target = textures if kind == "Texture2D" else meshes
        target[key] = dict(id=key, path="Assets/Data/Scenes/FirstBattle/Effects/" + name,
                           source=payload["restored_path"], sha256=payload["sha256"])
    return key

for effect in ("ef_yx_1_attack", "ef_yx_1_attack_hit", "ef_jijie_yuanquan_1", "e_chuansongmen_1", "ef_guai_dead", "explore_map_0"):
    root = next(row for row in JSON_ROWS if row["type"] == "GameObject" and row["name"] == effect)
    members = [row for row in JSON_ROWS if row["source"] == root["source"]]
    local_materials = [row for row in members if row["type"] == "Material"]
    nodes = []
    root_raw = DATA[root["asset_id"]]
    root_transform = str(root_raw["m_Component"][0]["component"]["m_PathID"])
    allowed = set()
    def include(transform_id):
        allowed.add(transform_id)
        for child in TRANSFORMS[transform_id]["m_Children"]:
            include(str(child["m_PathID"]))
    include(root_transform)
    for row in members:
        if row["type"] != "GameObject":
            continue
        raw = DATA[row["asset_id"]]
        transform_id = str(raw["m_Component"][0]["component"]["m_PathID"])
        if transform_id not in allowed:
            continue
        tr = TRANSFORMS[transform_id]
        node = dict(id=str(tr["m_GameObject"]["m_PathID"]), name=row["name"], transform=tr,
                    transformId=transform_id, active=raw["m_IsActive"], components=[])
        for part in raw["m_Component"][1:]:
            part_id = str(part["component"]["m_PathID"])
            item = POINTERS.get(part_id)
            if not item or item["type"] not in ("ParticleSystem", "ParticleSystemRenderer", "MeshFilter", "MeshRenderer"):
                continue
            content = DATA[item["asset_id"]]
            component = dict(id=part_id, type=item["type"], data=content)
            if "m_Materials" in content:
                for reference in content["m_Materials"]:
                    if str(reference["m_PathID"]) not in POINTERS and reference["m_PathID"] and len(local_materials) == 1:
                        POINTERS[str(reference["m_PathID"])] = local_materials[0]
                component["materials"] = [dependency(ptr, "Material") for ptr in content["m_Materials"]]
            if "m_Mesh" in content:
                component["mesh"] = dependency(content["m_Mesh"], "Mesh", row["name"] if item["type"] == "MeshFilter" else None)
            node["components"].append(component)
        nodes.append(node)
    effects.append(dict(name=effect, source=root["source"], nodes=nodes))

data = dict(effects=effects, materials=list(materials.values()), textures=list(textures.values()),
            meshes=list(meshes.values()), missing=missing)
(OUT / "effects.json").write_text(json.dumps(data, ensure_ascii=False, indent=2), encoding="utf8")
print(json.dumps(dict(effects=len(effects), materials=len(materials), textures=len(textures), meshes=len(meshes),
                      missing=missing), ensure_ascii=False))
