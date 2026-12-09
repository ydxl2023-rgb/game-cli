"""Read actual container GameObjects by CAB/PathID; do not trust colliding export filenames."""
from pathlib import Path
import hashlib
import json
import sys

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
sys.path.insert(0, str(ROOT / "research/python-libs"))
import UnityPy


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def main():
    recovery = ROOT / "client/Library/GameCLI/MultiPartyBattle/recovery/research/downloaded-bundles"
    sources = [
        (127, "hero_20027", ROOT / "research/downloaded-bundles/assets_data_spines_hero_20027_60fba9186546b70e65c64fd0a98c5b00.bundle"),
        (139, "hero_20039", ROOT / "research/downloaded-bundles/assets_data_spines_hero_20039_9d81f54741db2f607f4e2cf2196c5299.bundle"),
        (143, "hero_20043", ROOT / "research/downloaded-bundles/assets_data_spines_hero_20043_64a74f239d60bc2090956f0608e32715.bundle"),
        (30009, "moster_2_yuren", recovery / "assets_data_spines_moster_2_yuren_2329c931ac82f16b2b2cc2ba64267a7a.bundle"),
        (30014, "moster_6_chailangren", recovery / "assets_data_spines_moster_6_chailangren_8cc689bee5646b9609b9a70b932b9ab6.bundle"),
    ]
    rows = []
    for identity, model, path in sources:
        environment = UnityPy.load(str(path))
        original = "assets/data/spines/" + model + "/" + model + ".prefab"
        # UnityPy's convenience container dictionary collapses duplicate prefab/mesh names.
        # Keep the serialized AssetBundle container pairs and select the declared GameObject type.
        declared = []
        for bundle in environment.objects:
            if bundle.type.name != "AssetBundle":
                continue
            for location, entry in bundle.read_typetree()["m_Container"]:
                if location == original:
                    candidate = bundle.assets_file.objects[entry["asset"]["m_PathID"]]
                    if candidate.type.name == "GameObject":
                        declared.append(candidate)
        if len(declared) != 1:
            raise ValueError((model, "Ambiguous actual GameObject container", len(declared)))
        obj = declared[0]
        cab = obj.assets_file
        objects = cab.objects
        game_object = obj.read_typetree()
        transform_id = next(row["component"]["m_PathID"] for row in game_object["m_Component"]
                            if objects[row["component"]["m_PathID"]].type.name == "Transform")
        nodes = []

        def walk(current_id, parent):
            transform = objects[current_id].read_typetree()
            object_id = transform["m_GameObject"]["m_PathID"]
            current = objects[object_id].read_typetree()
            label = parent + "/" + current["m_Name"]
            renderers = [objects[item["component"]["m_PathID"]] for item in current["m_Component"]
                         if objects[item["component"]["m_PathID"]].type.name == "MeshRenderer"]
            nodes.append(dict(path=label, name=current["m_Name"], transformPathId=str(current_id),
                              rendererOrders=[renderer.read_typetree()["m_SortingOrder"] for renderer in renderers],
                              gameObjectPathId=str(object_id), position=transform["m_LocalPosition"],
                              scale=transform["m_LocalScale"], rotation=transform["m_LocalRotation"],
                              serializedTransformSha256=hashlib.sha256(objects[current_id].get_raw_data()).hexdigest()))
            for child in transform["m_Children"]:
                walk(child["m_PathID"], label)

        walk(transform_id, "")
        rows.append(dict(modelId=identity, model=model, bundle=str(path.relative_to(ROOT)),
                         bundleSha256=digest(path), container=original, cab=cab.name,
                         gameObjectPathId=str(obj.path_id), nodes=nodes, originalPartMesh=nodes[1]))

    original_records = json.loads((ROOT / "tools/first-battle/fidelity/actor-layout-source/source-layout.json")
                                  .read_text(encoding="utf-8"))["models"]
    for identity, existing in [(30008, 30001), (30010, 30003), (30013, 30006), (50002, 50001)]:
        row = dict(next(row for row in original_records if row["modelId"] == existing))
        row["aliasFromModelId"] = existing
        row["modelId"] = identity
        row["aliasEvidence"] = "tbmonster same exact Model path; reuse the existing source-identified Unity object"
        rows.append(row)
    (HERE / "native-model-layout.json").write_text(json.dumps(dict(models=rows), indent=2), encoding="utf-8")
    bounds = {row["model"]: row for row in json.loads((HERE / "native-bounds.json")
                                                    .read_text(encoding="utf-8"))["models"]}
    request_path = HERE / "source-table-request-060.json"
    request = json.loads(request_path.read_text(encoding="utf-8"))
    for row in request["sheets"][1]["mergeRows"]:
        matched = next((item for item in rows if item["modelId"] == row["ID"]), None)
        if matched:
            row["DisplayHeight"] = bounds[matched["model"]]["bounds"][3] * matched["originalPartMesh"]["scale"]["y"]
    if not any(row["ID"] == 101001 for row in request["sheets"][0]["mergeRows"]):
        request["sheets"][0]["mergeRows"].append(dict(ID=101001, MaxRounds=100))
    request_path.write_text(json.dumps(request, ensure_ascii=False, indent=2), encoding="utf-8")
    print(json.dumps(dict(models=len(rows), output=str(HERE / "native-model-layout.json"))))


if __name__ == "__main__":
    main()
