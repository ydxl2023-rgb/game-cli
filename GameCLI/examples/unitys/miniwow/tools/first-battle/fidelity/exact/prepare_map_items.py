"""Recover original map CommonItem/ItemTier inputs without touching Unity or the frozen candidate."""
from pathlib import Path
import hashlib
import json

from PIL import Image

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[3]
OUTPUT = HERE / "map-item-assets"


def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


decoder = HERE / "decode_ui.py"
scope = {"__file__": str(decoder)}
text = decoder.read_text(encoding="utf8")
exec(text[:text.index('for package in ("common",')], scope)
Reader = scope["Reader"]
items = scope["ITEMS"]
packages = []
for package in ("common", "level"):
    path = ROOT / f"extracted-resources/assets/data/ui/atlas/{package}/{package}_fui.bytes"
    reader = Reader(path.read_bytes())
    assert reader.read("I") == 0x46475549
    version = reader.read("I")
    assert not reader.read("B")
    identity = reader.string()
    name = reader.string()
    reader.pos += 20
    start = reader.pos
    reader.seek(start, 4)
    reader.strings = [reader.string() for _ in range(reader.read("I"))]
    if reader.seek(start, 5):
        for _ in range(reader.read("I")):
            index = reader.read("H")
            reader.strings[index] = reader.string(reader.read("I"))
    items[identity] = {}
    reader.seek(start, 1)
    for _ in range(reader.read("H")):
        size = reader.read("I")
        end = reader.pos + size
        kind = reader.read("B")
        row = dict(kind=kind, id=reader.s(), name=reader.s(), source=reader.s(), file=reader.s(),
                   exported=bool(reader.read("B")), width=reader.read("i"), height=reader.read("i"),
                   package=identity, version=version)
        if kind == 3:
            row["extension"] = reader.read("B")
            count = reader.read("I")
            row.update(raw=reader.data[reader.pos:reader.pos + count], strings=reader.strings)
        elif kind == 0:
            row["scaleOption"] = reader.read("B")
            if row["scaleOption"] == 1:
                row["scale9Grid"] = [reader.read("i") for _ in range(4)]
        items[identity][row["id"]] = row
        reader.pos = end
    packages.append({"path": path.relative_to(ROOT).as_posix(), "sha256": sha(path)})

components = [scope["component"](row) for package in items.values() for row in package.values()
              if row["kind"] == 3 and row["name"] in ("CommonItem", "ItemTier", "ExploreMapPage")]
page = next(component for component in components if component["name"] == "ExploreMapPage")
raw = items[page["package"]][page["id"]]
reader = Reader(raw["raw"])
reader.strings = raw["strings"]
reader.seek(0, 2)
for _ in range(reader.read("h")):
    size = reader.read("H")
    start = reader.pos
    reader.seek(start, 0)
    kind = reader.read("B")
    reader.s()
    reader.s()
    reader.s()
    name = reader.s()
    if kind == 10 and name == "RewardPreview" and reader.seek(start, 5):
        for _ in range(4):
            reader.read("B")
        for _ in range(4):
            reader.read("h")
        reader.read("B")
        render_order = reader.read("B")
        apex = reader.read("h")
        margin = dict(top=0, bottom=0, left=0, right=0)
        if reader.read("B"):
            margin = dict(zip(("top", "bottom", "left", "right"), [reader.read("i") for _ in range(4)]))
        node = next(child for child in page["children"] if child["name"] == name)
        node["listInsets"] = dict(margin=margin, renderOrder=render_order, apexIndex=apex,
                                  overflow=reader.read("B"))
    reader.pos = start + size

OUTPUT.mkdir(exist_ok=True)
tier = next(component for component in components if component["name"] == "ItemTier")
paths = {ROOT / "extracted-resources/fairygui/Common/images/common_bg_24.png"}
common_item = next(component for component in components if component["name"] == "CommonItem")
border = next(child for child in common_item["children"] if child["name"] == "border")
ordinary_url = next(gear for gear in border["gears"] if gear["kind"] == 7)["values"]["0"]
ordinary = items[ordinary_url[5:13]][ordinary_url[13:]]
paths.add(ROOT / "extracted-resources/fairygui/Common/images" / (ordinary["name"] + ".png"))
paths.add(ROOT / "extracted-resources/fairygui/Common/images/common_bg_6_8.png")
paths.add(ROOT / "extracted-resources/fairygui/Level/images/expl_bg_50.png")
for node in tier["children"]:
    if node["kind"] == 0:
        paths.add(ROOT / "extracted-resources/fairygui/Common/images" / (node["sourceName"] + ".png"))
source_items = json.loads((ROOT / "research/config-study/tables/tbitem.json").read_text(encoding="utf8"))
selected = [row for row in source_items if row["Id"] in (77001, 77011, 76001)]
for row in selected:
    candidates = list((ROOT / "extracted-resources/fairygui/CommonIcon").rglob(
        row["Icon"].split("/")[-1] + ".png"))
    if len(candidates) != 1:
        raise ValueError("Native preview item does not resolve to one original sprite")
    paths.add(candidates[0])
assets = []
for path in sorted(paths):
    meta = json.loads(path.with_suffix(".json").read_text(encoding="utf8"))
    assert meta["crop_orientation"] == "upright"
    sprite = meta["sprite"]
    image = Image.new("RGBA", tuple(sprite["original_size"]))
    with Image.open(path) as packed:
        image.alpha_composite(packed.convert("RGBA"), tuple(sprite["offset"]))
    image.save(OUTPUT / path.name)
    item = items.get(meta["package_id"], {}).get(meta["metadata"]["id"], {})
    assets.append({"source": path.relative_to(ROOT).as_posix(), "sourceSha256": sha(path),
                   "name": path.stem, "output": path.name, "size": sprite["original_size"],
                   "offset": sprite["offset"], "outputSha256": sha(OUTPUT / path.name),
                   "scaleOption": item.get("scaleOption", 0), "scale9Grid": item.get("scale9Grid")})
record = {"packages": packages, "components": components, "items": selected, "assets": assets,
          "ordinaryBorder": {"controller": "quality", "selectedIndex": 0, "pageId": "0",
                             "url": ordinary_url, "name": ordinary["name"]},
          "sourceMethod": "UICommonItem.Init / Show(int), UIExploreMapView.InitLevelMap",
          "unityModified": False, "gameStateModified": False}
(OUTPUT / "source.json").write_text(json.dumps(record, ensure_ascii=False, indent=2), encoding="utf8")
print(json.dumps({"components": [row["name"] for row in components], "assets": len(assets),
                  "nativeTier": tier, "preview": next(n for n in page["children"] if n["name"] == "RewardPreview")},
                 ensure_ascii=False))
