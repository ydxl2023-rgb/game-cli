"""Prepare exploration presentation inputs from the recovered source objects.

This script never writes Unity Assets. The native editor authoring step imports
the referenced original files and preserves existing asset GUIDs.
"""
from pathlib import Path
import hashlib
import importlib.util
import json
import sys
from PIL import Image

ROOT = Path(__file__).resolve().parents[3]
OUT = Path(__file__).resolve().parent
sys.path.insert(0, str(ROOT / "tools"))
from UnityPy.helpers.Tpk import get_typetree_node, UnityVersion
from UnityPy.helpers.TypeTreeHelper import read_typetree
from UnityPy.streams import EndianBinaryReader


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def main():
    manifest = ROOT / "extracted-resources/path-manifest.json"
    rows = json.loads(manifest.read_text(encoding="utf-8"))["files"]
    world_source = next(row["source"] for row in rows
                        if row["name"] == "WorldMap" and row["type"] == "GameObject")
    members = [row for row in rows if row["source"] == world_source]
    values = {row["name"]: json.loads((ROOT / row["restored_path"]).read_text(encoding="utf-8"))
              for row in members if row["restored_path"].endswith(".json")
              and row["type"] != "GameObject"}
    bundle = next(json.loads((ROOT / row["restored_path"]).read_text(encoding="utf-8"))
                  for row in members if row["type"] == "AssetBundle"
                  and row["restored_path"].endswith(".json"))
    pointers = {}
    sprites = []
    for row in members:
        if row["type"] != "Sprite" or not row["restored_path"].endswith(".bin"):
            continue
        payload = (ROOT / row["restored_path"]).read_bytes()
        data = read_typetree(get_typetree_node(213, UnityVersion.from_str("2022.3.61f1")),
                             EndianBinaryReader(payload, endian="<"), byte_size=len(payload))
        texture = data["m_RD"]["texture"]["m_PathID"]
        candidates = [entry["asset"]["m_PathID"] for path, entry in bundle["m_Container"]
                      if path == row["original_path"]]
        candidates.remove(texture)
        if len(candidates) != 1:
            raise ValueError("Ambiguous original sprite identity " + row["name"])
        identity = str(candidates[0])
        image = next(item for item in members if item["asset_id"] == row["asset_id"]
                     and item["restored_path"].endswith(".png"))
        sprite = dict(id=identity, name=row["name"], source=image["restored_path"],
                      sourceSha256=image["sha256"], pixelsPerUnit=data["m_PixelsToUnits"],
                      pivot=data["m_Pivot"], rect=data["m_Rect"],
                      rawSource=row["restored_path"], rawSha256=row["sha256"])
        sprites.append(sprite)
        pointers[identity] = sprite

    nodes = []
    for row in members:
        if row["type"] != "GameObject" or not row["restored_path"].endswith(".json"):
            continue
        raw = json.loads((ROOT / row["restored_path"]).read_text(encoding="utf-8"))
        transform = values[str(raw["m_Component"][0]["component"]["m_PathID"])]
        components = []
        for part in raw["m_Component"][1:]:
            key = str(part["component"]["m_PathID"])
            component_row = next((item for item in members if item["name"] == key
                                  and item["restored_path"].endswith(".json")), None)
            if component_row and component_row["type"] in ("SpriteRenderer", "Camera"):
                components.append(dict(type=component_row["type"], data=values[key]))
        nodes.append(dict(id=str(transform["m_GameObject"]["m_PathID"]),
                          transformId=str(raw["m_Component"][0]["component"]["m_PathID"]),
                          name=row["name"], active=raw["m_IsActive"], transform=transform,
                          components=components, source=row["restored_path"], sourceSha256=row["sha256"]))

    decoder_path = ROOT / "tools/first-battle/fidelity/exact/decode_ui.py"
    spec = importlib.util.spec_from_file_location("explore_original_ui", decoder_path)
    decoder = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(decoder)
    for name in ("common", "level", "building"):
        decoder.load_package(name)
    targets = {"ExploreBigMapPage", "BigMapAreaCom", "LockAreaCom", "CloudPage", "CommonButton2",
               "ExploreEventDetailCom", "ExploreMapPage", "ScenePanel", "SceneObj", "ModelObj", "ModelObjCom",
               "HpBar", "PowerBar", "ExpBar", "HeroLevel", "TipsBubble"}
    components = [decoder.component(row) for items in decoder.ITEMS.values() for row in items.values()
                  if row["kind"] == 3 and row["name"] in targets]
    original_area = next(row for items in decoder.ITEMS.values() for row in items.values()
                         if row["name"] == "BigMapAreaCom")
    label_reader = decoder.Reader(original_area["raw"])
    label_reader.strings = original_area["strings"]
    label_reader.seek(0, 2)
    for _ in range(label_reader.read("h")):
        size = label_reader.read("H")
        start = label_reader.pos
        label_reader.seek(start, 0)
        label_reader.read("B")
        for _ in range(3):
            label_reader.s()
        name = label_reader.s()
        if name == "TipsBubble":
            label_reader.seek(start, 6)
            if label_reader.read("B") != 11:
                raise ValueError("Original area bubble is no longer a GLabel")
            next(child for component in components if component["name"] == "BigMapAreaCom"
                 for child in component["children"] if child["name"] == name)["labelTitle"] = label_reader.s()
        label_reader.pos = start + size
    maps = []
    for area in json.loads((ROOT / "research/config-study/tables/tbbattlearea.json").read_text(encoding="utf-8")):
        name = area["AreaBattleMap"].split("/")[-1]
        source = next((row for row in rows if row["original_path"]
                      == "assets/data/ui/" + area["AreaBattleMap"].lower() + ".jpg"
                      and row["restored_path"].endswith(".png")), None)
        recovered = OUT / "recovery/extracted-resources/assets/data/ui/background" / (name + ".png")
        source_path = ROOT / source["restored_path"] if source else recovered
        maps.append(dict(areaId=area["ID"], source=source_path.relative_to(ROOT).as_posix(),
                         sourceSha256=digest(source_path) if source_path.exists() else None,
                         destination="Assets/Data/Widgets/Explore/Maps/" + name + ".png"))
    images = []
    image_out = OUT / "ui-assets"
    image_out.mkdir(exist_ok=True)
    for component in components:
        for node in component["children"]:
            if node["kind"] != 0:
                continue
            package = decoder.PACKAGES[node["package"]]["name"]
            metadata_path = next(path for path in (ROOT / "extracted-resources/fairygui" / package).rglob("*.json")
                                 if json.loads(path.read_text(encoding="utf-8")).get("ui_url")
                                 == "ui://" + node["package"] + node["source"])
            metadata = json.loads(metadata_path.read_text(encoding="utf-8"))
            image_path = metadata_path.with_suffix(".png")
            name = node["sourceName"] + ".png"
            target = image_out / name
            with Image.open(image_path) as image:
                padded = Image.new("RGBA", tuple(metadata["sprite"]["original_size"]))
                padded.alpha_composite(image.convert("RGBA"), tuple(metadata["sprite"]["offset"]))
                padded.save(target)
            images.append(dict(name=node["sourceName"], source=image_path.relative_to(ROOT).as_posix(),
                               sourceSha256=digest(image_path), uiUrl=metadata["ui_url"],
                               padded=target.relative_to(ROOT).as_posix(), paddedSha256=digest(target),
                               destination="Assets/Data/Widgets/Explore/Images/" + name))
    for name in ("expl_bg_77", "expl_bg_78"):
        path = ROOT / "extracted-resources/assets/data/ui/background" / (name + ".png")
        images.append(dict(name=name, source=path.relative_to(ROOT).as_posix(), sourceSha256=digest(path),
                           padded=path.relative_to(ROOT).as_posix(), paddedSha256=digest(path),
                           destination="Assets/Data/Widgets/Explore/Images/" + name + ".png"))
    result = dict(manifestSha256=digest(manifest), worldSource=world_source,
                  nodes=nodes, sprites=sprites, packages=decoder.PACKAGES,
                  components=components, maps=maps, images=images)
    (OUT / "source-inputs.json").write_text(json.dumps(result, ensure_ascii=False, indent=2), encoding="utf-8")
    print(json.dumps(dict(nodes=len(nodes), sprites=len(sprites), maps=len(maps),
                          components=[row["name"] for row in components],
                          outputSha256=digest(OUT / "source-inputs.json"))))


if __name__ == "__main__":
    main()
