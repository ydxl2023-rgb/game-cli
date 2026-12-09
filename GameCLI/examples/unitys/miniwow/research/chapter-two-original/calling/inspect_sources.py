"""Research-only native Calling prefab/dependency inventory; never writes client or invokes Unity."""
from pathlib import Path
from collections import Counter, deque
import hashlib
import json
import re
import sys

ROOT = Path(__file__).resolve().parents[3]
HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(ROOT / "research/python-libs"))
import UnityPy
from UnityPy.classes import PPtr


def dump(name, value):
    path = HERE / name
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(json.dumps(value, ensure_ascii=False, indent=2, default=lambda value: list(value) if isinstance(value, bytes) else str(value))+"\n", encoding="utf-8")
    return str(path.relative_to(ROOT))


def pointer_references(value, prefix=""):
    if isinstance(value, dict):
        if "m_FileID" in value and "m_PathID" in value:
            if value["m_PathID"]:
                yield prefix, value
        else:
            for key, item in value.items():
                yield from pointer_references(item, prefix+"/"+key)
    elif isinstance(value, (list, tuple)):
        for index, item in enumerate(value):
            yield from pointer_references(item, prefix+"/"+str(index))


def main():
    downloads = json.loads((HERE / "bundle-downloads.json").read_text(encoding="utf-8"))
    bundles = [ROOT / row["path"] for row in downloads]
    for name in ("materials", "models", "textures"):
        bundles.append(next((ROOT / "research/downloaded-bundles").glob("assets_data_effects_"+name+"_*.bundle")))
    bundles.append(next((ROOT / "research/downloaded-bundles").glob("unityshaders_*.bundle")))
    environment = UnityPy.load(*map(str, bundles))
    roots = []
    pending = deque()
    nodes = []
    particles = []

    def walk(transform_pointer, parent=""):
        transform = transform_pointer.read()
        game_object = transform.m_GameObject.read()
        path = parent+"/"+game_object.m_Name
        node = {"path": path, "name": game_object.m_Name, "gameObjectPathId": str(transform.m_GameObject.path_id),
                "transformPathId": str(transform_pointer.path_id), "serializedFile": transform_pointer.assetsfile.name,
                "active": game_object.m_IsActive, "components": [], "transform": transform_pointer.read_typetree()}
        for reference in game_object.m_Component:
            component = reference.component
            raw = component.read_typetree()
            node["components"].append({"type": component.type.name, "pathId": str(component.path_id)})
            if component.type.name in ("ParticleSystem", "ParticleSystemRenderer"):
                node[component.type.name] = raw
            if component.type.name == "ParticleSystem":
                particles.append({"node": path, "pathId": str(component.path_id), "serializedFile": component.assetsfile.name,
                    "duration": raw.get("lengthInSec"), "loop": raw.get("looping"), "prewarm": raw.get("prewarm"),
                    "playOnAwake": raw.get("playOnAwake"), "startDelay": raw.get("startDelay"),
                    "startLifetime": raw.get("InitialModule", {}).get("startLifetime"),
                    "timeScale": raw.get("simulationSpeed"), "scalingMode": raw.get("scalingMode")})
        nodes.append(node)
        for child in transform.m_Children:
            walk(child, path)

    for source in downloads:
        location = "assets/data/effects/prefabs/"+source["effect"]+".prefab"
        pointer = next(pointer for name, pointer in environment.container.items() if name == location and pointer.type.name == "GameObject")
        root = {"name": source["effect"], "container": location, "rootType": pointer.type.name,
                "rootPathId": str(pointer.path_id), "serializedFile": pointer.assetsfile.name,
                "bundle": source["path"], "externalFiles": [item.path for item in pointer.assetsfile.externals]}
        roots.append(root)
        pending.append(pointer.deref())
        walk(pointer.read().m_Component[0].component)

    resources = []
    edges = []
    builtins = []
    missing = []
    seen = set()
    while pending:
        obj = pending.popleft()
        key = (obj.assets_file.name, obj.path_id)
        if key in seen:
            continue
        seen.add(key)
        raw = obj.read_typetree()
        record = {"type": obj.type.name, "pathId": str(obj.path_id), "serializedFile": obj.assets_file.name,
                  "name": raw.get("m_Name"), "rawSha256": hashlib.sha256(obj.get_raw_data()).hexdigest()}
        if obj.type.name in ("Material", "Texture2D", "Mesh", "Shader"):
            safe = re.sub(r"[^\w.-]", "_", record["name"] or obj.type.name)
            base = "dependencies/"+obj.type.name+"_"+safe+"_"+str(obj.path_id)
            record["nativeData"] = dump(base+".json", raw) if obj.type.name != "Shader" else None
            if obj.type.name == "Texture2D":
                output = HERE / (base+".png")
                obj.read().image.save(output)
                record["png"] = str(output.relative_to(ROOT))
                record["dimensions"] = [raw.get("m_Width"), raw.get("m_Height")]
            elif obj.type.name == "Mesh":
                output = HERE / (base+".obj")
                output.write_text(obj.read().export(), encoding="utf-8")
                record["obj"] = str(output.relative_to(ROOT))
                channels = raw.get("m_VertexData", {}).get("m_Channels", [])
                record["vertexChannels"] = channels
        resources.append(record)
        for field, reference in pointer_references(raw):
            file_id = reference["m_FileID"]
            external = obj.assets_file.externals[file_id-1].path if file_id else obj.assets_file.name
            edge = {"owner": [obj.assets_file.name, str(obj.path_id)], "field": field,
                    "external": external, "pathId": str(reference["m_PathID"])}
            if "unity default resources" in external.lower() or "unity_builtin_extra" in external.lower():
                builtins.append(edge)
                continue
            try:
                target = PPtr(m_FileID=file_id, m_PathID=reference["m_PathID"], assetsfile=obj.assets_file).deref()
                edge["resolvedType"] = target.type.name
                edge["resolvedFile"] = target.assets_file.name
                pending.append(target)
                edges.append(edge)
            except Exception as error:
                edge["error"] = repr(error)
                missing.append(edge)
    output = {"scope": "Research only; native source structure and dependency closure, no client changes or runtime claim",
              "bundles": [{"path": str(path.relative_to(ROOT)), "sha256": hashlib.sha256(path.read_bytes()).hexdigest()} for path in bundles],
              "roots": roots, "nodes": nodes, "particles": particles, "resources": resources,
              "references": edges, "builtins": builtins, "unresolved": missing,
              "counts": {"nodes": len(nodes), "particles": len(particles), "resourceTypes": dict(Counter(item["type"] for item in resources)), "unresolved": len(missing)}}
    dump("effect-inventory.json", output)
    print(json.dumps(output["counts"]))


if __name__ == "__main__":
    main()
