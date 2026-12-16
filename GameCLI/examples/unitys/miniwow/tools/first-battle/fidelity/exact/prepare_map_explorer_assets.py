"""Prepare original explorer component images without modifying Unity or game state."""

from pathlib import Path
import hashlib
import json
import sys

from PIL import Image, ImageDraw


HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[3]
FGUI = ROOT / "extracted-resources/fairygui"
OUTPUT = HERE / "map-explorer-assets"
sys.path.insert(0, str(ROOT / "tools"))
from fairy_catalog import Reader


def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def movie_clips(path=None):
    """Read only original package data using UIPackage's documented MovieClip layout."""
    path = path or ROOT / "extracted-resources/assets/data/ui/atlas/level/level_fui.bytes"
    reader = Reader(path.read_bytes())
    if reader.read("I") != 0x46475549:
        raise ValueError("Not a native FGUI package")
    version = reader.read("I")
    if reader.read("B"):
        raise ValueError("Compressed packages require their actual reader")
    package = reader.string()
    reader.string()
    reader.pos += 20
    start = reader.pos
    reader.seek(start, 4)
    reader.strings = [reader.string() for _ in range(reader.read("I"))]
    if reader.seek(start, 5):
        for _ in range(reader.read("I")):
            index = reader.read("H")
            reader.strings[index] = reader.string(reader.read("I"))
    reader.seek(start, 1)
    result = {}
    for _ in range(reader.read("H")):
        length = reader.read("I")
        end = reader.pos + length
        kind = reader.read("B")
        identity = reader.s()
        name = reader.s()
        reader.s()
        reader.s()
        reader.read("B")
        width = reader.read("i")
        height = reader.read("i")
        if kind == 1:
            reader.read("B")
            size = reader.read("I")
            buffer = Reader(reader.data[reader.pos:reader.pos + size])
            buffer.strings = reader.strings
            buffer.seek(0, 0)
            interval = buffer.read("i")
            swing = bool(buffer.read("B"))
            repeat_delay = buffer.read("i")
            buffer.seek(0, 1)
            frames = []
            for frame_index in range(buffer.read("h")):
                frame_size = buffer.read("H")
                frame_end = buffer.pos + frame_size
                rect = [buffer.read("i") for _ in range(4)]
                add_delay = buffer.read("i")
                sprite_id = buffer.s()
                frames.append({"index": frame_index, "rect": rect, "addDelayMs": add_delay,
                               "spriteId": sprite_id})
                if buffer.pos > frame_end:
                    raise ValueError("MovieClip frame extent exceeded")
                buffer.pos = frame_end
            result[identity] = {"name": name, "package": package, "packageVersion": version,
                                "source": path.relative_to(ROOT).as_posix(), "sourceSha256": sha(path),
                                "width": width, "height": height, "intervalMs": interval,
                                "swing": swing, "repeatDelayMs": repeat_delay, "frames": frames}
        reader.pos = end
    return result


def main():
    component = next(row for row in json.loads(
        (HERE / "map-profile-source.json").read_text(encoding="utf-8"))
        if row["name"] == "ExploreHeroCom")
    packages = {"p760cg09": "Level", "g1d8o2bx": "Common", "p5rgfp2d": "CommonIcon"}
    professions = {"o6gobk349v": "zhiye_01", "o6gobk349u": "zhiye_06",
                   "o6gobk349x": "zhiye_03", "o6gobk349y": "zhiye_04",
                   "o6gobk349z": "zhiye_05"}
    OUTPUT.mkdir(exist_ok=True)
    assets = []
    clips = []
    native_clips = movie_clips()
    for node in component["children"]:
        if node["kind"] == 1:
            path = FGUI / "Level/Anim" / (node["sourceName"] + ".json")
            metadata = json.loads(path.read_text(encoding="utf-8"))
            if metadata["metadata"]["id"] != node["source"]:
                raise ValueError("Movie clip identity differs from original component")
            clip = native_clips[node["source"]]
            folder = OUTPUT / clip["name"]
            folder.mkdir(exist_ok=True)
            for frame in clip["frames"]:
                native = Image.new("RGBA", (clip["width"], clip["height"]))
                if frame["spriteId"] is not None:
                    source = FGUI / "Level" / (frame["spriteId"] + ".png")
                    sprite_meta = json.loads(source.with_suffix(".json").read_text(encoding="utf-8"))
                    if sprite_meta["ui_url"] != "ui://" + node["package"] + frame["spriteId"]:
                        raise ValueError("MovieClip sprite identity mismatch")
                    if sprite_meta["crop_orientation"] != "upright":
                        raise ValueError("MovieClip requires verified packed rotation conversion")
                    with Image.open(source) as packed:
                        if packed.size != tuple(frame["rect"][2:]):
                            raise ValueError("MovieClip frame dimensions differ from native crop")
                        native.alpha_composite(packed.convert("RGBA"), tuple(frame["rect"][:2]))
                    frame["source"] = source.relative_to(ROOT).as_posix()
                    frame["sourceSha256"] = sha(source)
                destination = folder / (str(frame["index"]).zfill(3) + ".png")
                native.save(destination)
                frame["output"] = destination.relative_to(OUTPUT).as_posix()
                frame["outputSha256"] = sha(destination)
            clips.append({"node": node, "metadata": path.relative_to(ROOT).as_posix(),
                          "metadataSha256": sha(path), "native": clip,
                          "status": "native frames/timing prepared; no Unity playback acceptance"})
            continue
        if node["kind"] != 0:
            continue
        package = packages[node["package"]]
        name = node.get("sourceName") or professions[node["source"]]
        path = FGUI / package / ("" if package == "CommonIcon" else "images") / (name + ".png")
        metadata_path = path.with_suffix(".json")
        metadata = json.loads(metadata_path.read_text(encoding="utf-8"))
        url = "ui://" + node["package"] + node["source"]
        if metadata["ui_url"] != url:
            raise ValueError("Sprite identity differs from original component: " + str(path))
        sprite = metadata["sprite"]
        if metadata.get("crop_orientation") != "upright":
            raise ValueError("Unverified source orientation: " + str(path))
        with Image.open(path) as source:
            native = Image.new("RGBA", tuple(sprite["original_size"]))
            native.alpha_composite(source.convert("RGBA"), tuple(sprite["offset"]))
        destination = OUTPUT / (node["name"] + "_" + name + ".png")
        native.save(destination)
        assets.append({"node": node, "source": path.relative_to(ROOT).as_posix(),
                       "uiUrl": url, "sourceSha256": sha(path),
                       "sourceMetadataSha256": sha(metadata_path),
                       "size": sprite["original_size"], "offset": sprite["offset"],
                       "output": destination.name, "outputSha256": sha(destination)})
    action_power = next(n for n in component["children"] if n["name"] == "ActionPower")
    segment = FGUI / "Level/images/expl_bg_42.png"
    segment_meta = json.loads(segment.with_suffix(".json").read_text(encoding="utf-8"))
    if segment_meta["ui_url"] != action_power["template"]:
        raise ValueError("Action-power list item differs from original template")
    destination = OUTPUT / "action_power_segment.png"
    with Image.open(segment) as packed:
        native = Image.new("RGBA", tuple(segment_meta["sprite"]["original_size"]))
        native.alpha_composite(packed.convert("RGBA"), tuple(segment_meta["sprite"]["offset"]))
        native.save(destination)
    action_power["nativeItem"] = {"source": segment.relative_to(ROOT).as_posix(),
                                  "sourceSha256": sha(segment), "output": destination.name,
                                  "outputSha256": sha(destination)}
    record = {"sourceComponent": component["package"] + component["id"],
              "width": component["width"], "height": component["height"],
              "controllers": component["controllers"], "assets": assets, "clips": clips,
              "actionPower": action_power,
              "unityModified": False, "gameStateModified": False,
              "status": "preparation only; not an implemented or accepted runtime component"}
    (OUTPUT / "sources.json").write_text(json.dumps(record, ensure_ascii=False, indent=2), encoding="utf-8")
    sheet = Image.new("RGB", (4 * 220, ((len(assets) + 3) // 4) * 190), "#444444")
    draw = ImageDraw.Draw(sheet)
    for index, row in enumerate(assets):
        with Image.open(OUTPUT / row["output"]) as icon:
            x = index % 4 * 220
            y = index // 4 * 190
            sheet.paste(icon, (x + (220 - icon.width) // 2, y + 10), icon)
            draw.text((x + 5, y + 160), row["output"], fill="white")
    sheet.save(OUTPUT / "contact.png")
    print(json.dumps({"images": len(assets), "movieClips": len(clips),
                      "nativeFrames": sum(len(c["native"]["frames"]) for c in clips),
                      "output": str(OUTPUT), "unityModified": False}))


if __name__ == "__main__":
    main()
