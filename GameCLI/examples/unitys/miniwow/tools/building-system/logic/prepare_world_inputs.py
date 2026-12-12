"""Recover two original building graphs for the existing native scene authoring tools."""

import argparse
import hashlib
import json
from pathlib import Path

import UnityPy
from UnityPy.helpers.MeshHelper import MeshHandler


def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def read(path):
    return json.loads(path.read_text(encoding="utf-8-sig"))


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--reference-product", required=True, type=Path)
    parser.add_argument("--bundles", required=True, type=Path)
    parser.add_argument("--out", type=Path, default=Path(__file__).parent / "world-models")
    args = parser.parse_args()
    args.out.mkdir(parents=True, exist_ok=True)
    bundle_paths = sorted(args.bundles.glob("*building*.bundle"))
    environment = UnityPy.load(*[str(path) for path in bundle_paths])
    receipts = []
    mesh_rows = {}
    material_rows = {}
    existing = args.reference_product / "client/Assets/Data/Scenes/Home/Recovered"

    def key(pointer):
        obj = pointer.deref()
        return hashlib.sha256((obj.assets_file.name + ":" + str(obj.path_id)).encode()).hexdigest()[:20]

    def receipt(pointer, kind):
        obj = pointer.deref()
        row = {"id": key(pointer), "type": kind, "serializedFile": obj.assets_file.name,
               "pathId": str(obj.path_id), "sourceObjectSha256": hashlib.sha256(obj.get_raw_data()).hexdigest()}
        receipts.append(row)
        return row

    def mesh(pointer):
        identity = key(pointer)
        if identity in mesh_rows:
            return identity
        obj = pointer.deref()
        data = obj.read()
        handler = MeshHandler(data)
        handler.process()

        def flatten(values, count):
            return [float(value) for vector in values for value in vector[:count]] if values is not None else []

        raw = {"name": data.m_Name, "vertices": flatten(handler.m_Vertices, 3),
               "normals": flatten(handler.m_Normals, 3), "uv": flatten(handler.m_UV0, 2),
               "uv2": flatten(handler.m_UV1, 2), "colors": flatten(handler.m_Colors, 4),
               "submeshes": [[int(value) for triangle in submesh for value in triangle]
                             for submesh in handler.get_triangles()]}
        path = args.out / (identity + ".mesh.json")
        path.write_text(json.dumps(raw, separators=(",", ":")), encoding="utf-8")
        mesh_rows[identity] = {"id": identity, "name": data.m_Name, "file": path.name,
                               "existingNativePath": "Assets/Data/Scenes/Home/Recovered/" + identity + ".asset",
                               "sha256": sha(path)}
        receipt(pointer, "Mesh")
        return identity

    def material(pointer):
        identity = key(pointer)
        if identity not in material_rows:
            path = existing / (identity + ".mat")
            if not path.exists():
                raise FileNotFoundError("The original shared scene material must be recovered explicitly: " + str(path))
            material_rows[identity] = {"id": identity, "name": pointer.read().m_Name,
                                       "nativePath": "Assets/Data/Scenes/Home/Recovered/" + path.name,
                                       "nativeSha256": sha(path)}
            receipt(pointer, "Material")
        return identity

    models = []
    for building_id, model_path in [(60003, "AccessoriesStore/AccessoriesStore"), (60016, "tailor/tailor")]:
        location = "assets/data/models/building/" + model_path.lower() + ".prefab"
        pointer = environment.container[location]
        root = pointer.read()
        nodes = []

        def visit(transform_pointer, parent):
            transform = transform_pointer.read()
            game_object = transform.m_GameObject.read()
            data = transform_pointer.read_typetree()
            node = {"id": key(transform_pointer), "name": game_object.m_Name, "parent": parent,
                    "active": game_object.m_IsActive, "layer": game_object.m_Layer,
                    "position": data["m_LocalPosition"], "rotation": data["m_LocalRotation"],
                    "scale": data["m_LocalScale"]}
            components = {item.component.type.name: item.component for item in game_object.m_Component}
            if "MeshFilter" in components:
                node["mesh"] = mesh(components["MeshFilter"].read().m_Mesh)
            if "MeshRenderer" in components:
                renderer = components["MeshRenderer"].read()
                node["materials"] = [material(value) for value in renderer.m_Materials]
                node["rendererEnabled"] = renderer.m_Enabled
            node["omittedComponents"] = [kind for kind in components
                                         if kind not in {"Transform", "MeshFilter", "MeshRenderer"}]
            nodes.append(node)
            for child in transform.m_Children:
                visit(child, node["id"])

        visit(root.m_Component[0].component, "0")
        path = args.out / (str(building_id) + ".json")
        path.write_text(json.dumps({"nodes": nodes}, indent=2), encoding="utf-8")
        models.append({"buildingId": building_id, "modelPath": model_path, "sourcePrefab": location,
                       "file": path.name, "sha256": sha(path), "nodeCount": len(nodes),
                       "sourceIdentity": receipt(pointer, "GameObject")})
    scene_path = args.reference_product / "tools/main-scene/scene.json"
    scene = read(scene_path)["nodes"]
    buildings_root = next(row["id"] for row in scene if row["name"] == "BuildingRoot")
    entrances = []
    manifest = read(args.reference_product / "extracted-resources/path-manifest.json")["files"]
    collider_paths = [args.reference_product / row["restored_path"] for row in manifest
                      if row["type"] == "BoxCollider" and row["restored_path"].endswith(".json")]
    colliders = [(path, read(path)) for path in collider_paths if path.exists()]
    for building_id, npc in [(60003, "NPC_diningcar_2"), (60016, "NPC_tailor")]:
        building = next(row for row in scene if row["parent"] == buildings_root
                        and row["name"].endswith("_" + str(building_id)))
        collider = next(row for row in scene if row["parent"] == building["id"] and row["name"] == "Collider")
        path, raw = next((path, raw) for path, raw in colliders
                         if str(raw["m_GameObject"]["m_PathID"]) == collider["sourceGameObjectId"])
        entrances.append({"buildingId": building_id, "building": building["name"], "npc": npc,
                          "sourceCollider": str(path), "sourceColliderSha256": sha(path),
                          "center": raw["m_Center"], "size": raw["m_Size"]})
    source_buildings = read(args.reference_product / "research/config-study/tables/tbbuilding.json")
    for entrance in entrances:
        entrance["npcName"] = next(row["NPCName"] for row in source_buildings
                                  if row["ID"] == entrance["buildingId"])
    effects = [{"buildingId": row["ID"], "effect": row["Effect"], "transform": row["EffectTrans"]}
               for row in source_buildings if row["ID"] in {60002, 60003, 60016, 60017, 60018}]
    report = {"mechanism": "Existing MiniwowMainSceneSetup.ImportAssets + MiniwowAuctionSetup.InstallModel",
              "sourceSceneSha256": sha(scene_path),
              "bundles": [{"path": str(path), "sha256": sha(path)} for path in bundle_paths],
              "models": models, "meshes": list(mesh_rows.values()), "materials": list(material_rows.values()),
              "textures": [], "sourceObjects": receipts, "entrances": entrances, "upgradeEffects": effects}
    path = args.out / "manifest.json"
    path.write_text(json.dumps(report, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    print(json.dumps({"models": len(models), "meshes": len(mesh_rows), "sharedMaterials": len(material_rows),
                      "entrances": len(entrances), "manifest": str(path), "sha256": sha(path)}))


if __name__ == "__main__":
    main()
