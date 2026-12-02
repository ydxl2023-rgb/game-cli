"""Independent offline raw-font/atlas verification; no Unity or delivery writes."""
from pathlib import Path
import hashlib
import json
import struct
import subprocess
import sys

from PIL import Image

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[3]
OUTPUT = HERE / "independent-audit"
OUTPUT.mkdir(exist_ok=True)


def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


class Binary:
    def __init__(self, data, strings=None):
        self.data = data
        self.position = 0
        self.strings = strings

    def number(self, format):
        result = struct.unpack_from(">" + format, self.data, self.position)[0]
        self.position += struct.calcsize(">" + format)
        return result

    def utf8(self, size=None):
        count = self.number("H") if size is None else size
        result = self.data[self.position:self.position + count].decode("utf-8")
        self.position += count
        return result

    def string(self):
        index = self.number("H")
        return None if index == 65534 else "" if index == 65533 else self.strings[index]

    def block(self, start, index):
        old_position = self.position
        self.position = start
        count = self.number("B")
        short = self.number("B")
        assert index < count
        self.position += index * (2 if short else 4)
        offset = self.number("H" if short else "I")
        self.position = start + offset if offset else old_position
        return bool(offset)


source = json.loads((HERE / "source.json").read_text(encoding="utf8"))
packages = {}
for declared in source["packages"]:
    path = ROOT / declared["path"]
    assert sha(path) == declared["sha256"]
    packages[declared["name"]] = declared["sha256"]

common = Binary((ROOT / source["packages"][0]["path"]).read_bytes())
assert common.number("I") == 0x46475549
version = common.number("I")
assert common.number("B") == 0
assert common.utf8() == "g1d8o2bx"
assert common.utf8() == "Common"
common.position += 20
index_start = common.position
common.block(index_start, 4)
common.strings = [common.utf8() for _ in range(common.number("I"))]
if common.block(index_start, 5):
    for _ in range(common.number("I")):
        index = common.number("H")
        common.strings[index] = common.utf8(common.number("I"))
common.block(index_start, 1)
items = {}
for _ in range(common.number("H")):
    length = common.number("I")
    end = common.position + length
    item = {"kind": common.number("B"), "id": common.string(), "name": common.string(), "source": common.string(), "file": common.string(), "exported": common.number("B"), "width": common.number("i"), "height": common.number("i")}
    if item["kind"] == 5:
        count = common.number("I")
        item["raw"] = common.data[common.position:common.position + count]
    items[item["id"]] = item
    common.position = end

font = next(row for row in source["fonts"] if row["name"] == "BattleFont")
raw = items[font["id"]]["raw"]
assert raw == (HERE / font["raw"]).read_bytes()
assert hashlib.sha256(raw).hexdigest() == font["sha256"]
reader = Binary(raw, common.strings)
reader.block(0, 0)
flags = {key: bool(reader.number("B")) for key in ["ttf", "canTint", "resizable", "hasChannel"]}
metrics = {key: reader.number("i") for key in ["size", "defaultAdvance", "lineHeight"]}
for key, value in (flags | metrics).items():
    assert value == font[key]
reader.block(0, 1)
glyphs = []
count = reader.number("i")
assert count == len(font["glyphs"]) == 18
for declared in font["glyphs"]:
    length = reader.number("H")
    end = reader.position + length
    glyph = {"character": reader.number("H"), "image": reader.string()}
    glyph |= {key: reader.number("i") for key in ["bx", "by", "x", "y", "width", "height", "advance"]}
    glyph["channel"] = reader.number("B")
    for key, value in glyph.items():
        assert value == declared[key]
    image_item = items[glyph["image"]]
    assert [image_item["width"], image_item["height"]] == declared["originalSize"]
    glyph["originalSize"] = declared["originalSize"]
    glyphs.append(glyph)
    reader.position = end

atlas = json.loads((HERE / "atlas.json").read_text(encoding="utf8"))
assert atlas["sourceSha256"] == sha(HERE / "source.json")
assert atlas["atlasSha256"] == sha(HERE / atlas["atlas"])
packed = Image.open(HERE / atlas["atlas"]).convert("RGBA")
atlas_checks = []
for glyph in atlas["glyphs"]:
    original_path = ROOT / glyph["image"]
    metadata_path = ROOT / glyph["metadata"]
    assert sha(original_path) == glyph["imageSha256"]
    assert sha(metadata_path) == glyph["metadataSha256"]
    metadata = json.loads(metadata_path.read_text(encoding="utf8"))
    original = Image.open(original_path).convert("RGBA")
    x, y, width, height = glyph["atlasRectTopLeft"]
    assert original.size == (width, height)
    assert packed.crop((x, y, x + width, y + height)).tobytes() == original.tobytes()
    raw_glyph = next(item for item in glyphs if item["character"] == glyph["character"])
    assert metadata["metadata"]["id"] == raw_glyph["image"]
    assert glyph["advance"] == (raw_glyph["advance"] or metrics["defaultAdvance"] or raw_glyph["x"] + raw_glyph["originalSize"][0])
    assert glyph["x"] == raw_glyph["x"] + metadata["sprite"]["offset"][0]
    assert glyph["y"] == raw_glyph["y"] + metadata["sprite"]["offset"][1]
    assert glyph["lineHeight"] == max(metrics["size"], raw_glyph["originalSize"][1] if raw_glyph["y"] < 0 else raw_glyph["y"] + raw_glyph["originalSize"][1])
    atlas_checks.append({"character": glyph["character"], "exactRgba": True, "advance": glyph["advance"], "lineHeight": glyph["lineHeight"]})

layout_checks = []
for text, size, spacing, expected in [("-888", 30, -4, [84, 34]), ("-88888", 32, -3, [139, 36]), ("-5", 30, -4, [46, 34]), ("+12", 30, -4, [65, 34])]:
    advances = [round(next(g["advance"] for g in atlas["glyphs"] if g["character"] == ord(char)) * size / 36) for char in text]
    width = sum(advances) + (len(text) - 1) * spacing + 4
    height = round(36 * size / 36) + 4
    assert [width, height] == expected
    layout_checks.append({"text": text, "size": size, "letterSpacing": spacing, "roundedAdvances": advances, "measuredSize": [width, height]})

transitions = {}
for component in source["components"]:
    for transition in component["transitions"]:
        if not transition["items"]:
            continue
        transitions[component["name"] + "/" + transition["name"]] = max(item["time"] + item.get("duration", 0) for item in transition["items"])

report = {"status": "offline-input/source-mechanism review only; no Unity rendering or animation acceptance", "packageHashesVerified": packages, "packageVersion": version, "rawFontBytes": len(raw), "fontFlags": flags, "fontMetrics": metrics, "independentlyDecodedGlyphs": glyphs, "atlasSha256": sha(HERE / atlas["atlas"]), "atlasGlyphChecks": atlas_checks, "layoutChecks": layout_checks, "transitionDurationsFromDecodedSource": transitions}
(OUTPUT / "source-input-verification.json").write_text(json.dumps(report, indent=2, ensure_ascii=False) + "\n", encoding="utf8")

repo = ROOT.parents[3]
drift = subprocess.run([sys.executable, "GameCLI/skills/oathx/references/development/index_sources.py"], cwd=repo, text=True, capture_output=True, encoding="utf8")
(OUTPUT / "development-drift.json").write_text(drift.stdout, encoding="utf8")
(OUTPUT / "development-drift-stderr.txt").write_text(drift.stderr, encoding="utf8")
print(json.dumps({"fontGlyphs": len(glyphs), "atlasExactCrops": len(atlas_checks), "layoutChecks": layout_checks, "driftExit": drift.returncode, "driftState": json.loads(drift.stdout).get("status")}, ensure_ascii=True, indent=2))
