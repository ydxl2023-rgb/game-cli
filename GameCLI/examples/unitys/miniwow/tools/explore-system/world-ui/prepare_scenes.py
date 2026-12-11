"""Resolve the original exploration room meshes/materials without Unity asset writes."""
from pathlib import Path
import hashlib
import json
import UnityPy

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
CACHE = HERE / "recovery/research/downloaded-bundles"
OUT = HERE / "scene-assets"
OUT.mkdir(exist_ok=True)
bundles = [next(CACHE.glob("assets_data_models_room_" + suffix + "*.bundle"))
           for suffix in ("1", "material_", "mesh_", "textures_")]
bundles += [next(CACHE.glob("assets_data_models_explore" + suffix + "*.bundle"))
            for suffix in ("_material_", "_mesh_", "_textures_")]
bundles += [next(path for path in CACHE.glob("assets_data_models_explore_*.bundle")
                 if not any(word in path.name for word in ("_material_", "_mesh_", "_textures_")))]
environment = UnityPy.load(*map(str, bundles))
imports = {}
materials = {}


def resource(pointer, kind):
    identity = pointer.deref().assets_file.name + ":" + str(pointer.path_id)
    if identity in imports:
        return imports[identity]
    raw = pointer.read()
    extension = ".png" if kind == "Texture2D" else ".obj"
    name = raw.m_Name + "_" + str(pointer.path_id) + extension
    path = OUT / name
    if kind == "Texture2D":
        raw.image.save(path)
    else:
        path.write_text(raw.export(), encoding="utf-8")
    row = dict(source=path.relative_to(ROOT).as_posix(), sha256=hashlib.sha256(path.read_bytes()).hexdigest(),
               name=name, kind=kind, identity=identity,
               destination="Assets/Data/Widgets/Explore/Scenes/Dependencies/" + name)
    imports[identity] = row
    return row


def material(pointer):
    identity = pointer.deref().assets_file.name + ":" + str(pointer.path_id)
    if identity not in materials:
        raw = pointer.read()
        textures = {name: resource(value.m_Texture, "Texture2D")
                    for name, value in raw.m_SavedProperties.m_TexEnvs if value.m_Texture.path_id}
        materials[identity] = dict(id=identity, name=raw.m_Name, raw=pointer.read_typetree(), textures=textures)
    return identity


def collect(pointer):
    transform = pointer.read()
    game_object = transform.m_GameObject.read()
    result = dict(name=game_object.m_Name, active=game_object.m_IsActive,
                  transform=pointer.read_typetree(), children=[], components=[])
    for part in game_object.m_Component[1:]:
        component = part.component
        if component.type.name == "MeshFilter":
            mesh = component.read().m_Mesh
            result["mesh"] = "builtin:Plane" if mesh.path_id == 10209 else resource(mesh, "Mesh")
        elif component.type.name == "MeshRenderer":
            renderer = component.read()
            result["renderer"] = component.read_typetree()
            result["materials"] = [material(value) for value in renderer.m_Materials]
    result["children"] = [collect(child) for child in transform.m_Children]
    return result


scenes = []
locations = ["assets/data/models/room/explore_map_" + str(index) + ".prefab" for index in range(13)]
locations += ["assets/data/models/explore/water.prefab"]
for location in locations:
    candidates = []
    for obj in environment.objects:
        if obj.type.name == "AssetBundle":
            for path, value in obj.read_typetree()["m_Container"]:
                if path == location:
                    candidate = obj.assets_file.objects[value["asset"]["m_PathID"]]
                    if candidate.type.name == "GameObject":
                        candidates.append(candidate)
    if len(candidates) != 1:
        raise ValueError("Expected original scene root " + location)
    original = candidates[0]
    scene = collect(original.read().m_Component[0].component)
    scene["sourceIdentity"] = dict(container=location, pathId=str(original.path_id),
                                   file=original.assets_file.name,
                                   sha256=hashlib.sha256(original.get_raw_data()).hexdigest())
    scenes.append(scene)
result = dict(scenes=scenes, materials=list(materials.values()), imports=list(imports.values()))
(HERE / "scene-inputs.json").write_text(json.dumps(result, ensure_ascii=False, indent=2), encoding="utf-8")
print(json.dumps(dict(scenes=len(scenes), materials=len(materials), imports=len(imports))))
