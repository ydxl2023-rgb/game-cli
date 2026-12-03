"""Decode native result reward/loading geometry and retain padded source images."""
from pathlib import Path
import hashlib
import json

from PIL import Image

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[3]


def main():
    decoder = HERE / "decode_ui.py"
    scope = {"__file__": str(decoder)}
    source = decoder.read_text(encoding="utf-8")
    exec(source[:source.index('for package in ("common",')], scope)
    Reader = scope["Reader"]
    items = scope["ITEMS"]
    sources = []
    for package in ("common", "groupbattle", "loading"):
        path = ROOT / f"extracted-resources/assets/data/ui/atlas/{package}/{package}_fui.bytes"
        r = Reader(path.read_bytes())
        assert r.read("I") == 0x46475549
        version = r.read("I")
        assert not r.read("B")
        pid = r.string()
        name = r.string()
        r.pos += 20
        start = r.pos
        r.seek(start, 4)
        r.strings = [r.string() for _ in range(r.read("I"))]
        if r.seek(start, 5):
            for _ in range(r.read("I")):
                index = r.read("H")
                r.strings[index] = r.string(r.read("I"))
        items[pid] = {}
        r.seek(start, 1)
        for _ in range(r.read("H")):
            size = r.read("I")
            end = r.pos + size
            kind = r.read("B")
            row = dict(kind=kind, id=r.s(), name=r.s(), source=r.s(), file=r.s(), exported=bool(r.read("B")),
                       width=r.read("i"), height=r.read("i"), version=version, package=pid)
            if kind == 3:
                row["extension"] = r.read("B")
                count = r.read("I")
                row.update(raw=r.data[r.pos:r.pos + count], strings=r.strings)
            if kind == 0:
                row["scaleOption"] = r.read("B")
                if row["scaleOption"] == 1:
                    row["scale9Grid"] = [r.read("i") for _ in range(4)]
            items[pid][row["id"]] = row
            r.pos = end
        sources.append({"name": name, "path": path.relative_to(ROOT).as_posix(),
                        "sha256": hashlib.sha256(path.read_bytes()).hexdigest()})
    components = [scope["component"](row) for rows in items.values() for row in rows.values()
                  if row["kind"] == 3 and row["name"] in ("CommonItem", "GroupBattleOverviewPage", "LoadingPage")]
    for component in components:
        row = items[component["package"]][component["id"]]
        r = Reader(row["raw"])
        r.strings = row["strings"]
        r.seek(0, 2)
        for _ in range(r.read("h")):
            size = r.read("H")
            start = r.pos
            r.seek(start, 0)
            kind = r.read("B")
            r.s()
            r.s()
            r.s()
            name = r.s()
            if kind == 10 and r.seek(start, 5):
                for _ in range(4):
                    r.read("B")
                for _ in range(4):
                    r.read("h")
                r.read("B")
                render_order = r.read("B")
                apex = r.read("h")
                margin = dict(top=0, bottom=0, left=0, right=0)
                if r.read("B"):
                    margin = dict(zip(("top", "bottom", "left", "right"), [r.read("i") for _ in range(4)]))
                node = next(n for n in component["children"] if n["name"] == name)
                node["listInsets"] = dict(margin=margin, renderOrder=render_order, apexIndex=apex,
                                          overflow=r.read("B"))
            r.pos = start + size
    output = HERE / "result-native-assets"
    output.mkdir(exist_ok=True)
    assets = []
    for relative in ("Common/images/common_bg_24.png", "CommonIcon/big_whistle.png", "Common/images/common_bg_6.png",
                     "GroupBattle/Imgs/fight_line_1.png"):
        path = ROOT / "extracted-resources/fairygui" / relative
        meta = json.loads(path.with_suffix(".json").read_text(encoding="utf-8"))
        image_item = items.get(meta["package_id"], {}).get(meta["metadata"]["id"], {})
        sprite = meta["sprite"]
        assert meta["crop_orientation"] == "upright"
        with Image.open(path) as packed:
            image = Image.new("RGBA", tuple(sprite["original_size"]))
            image.alpha_composite(packed.convert("RGBA"), tuple(sprite["offset"]))
            image.save(output / path.name)
        assets.append({"name": path.stem, "source": path.relative_to(ROOT).as_posix(),
                       "sourceSha256": hashlib.sha256(path.read_bytes()).hexdigest(),
                       "uiUrl": meta["ui_url"], "size": sprite["original_size"], "offset": sprite["offset"],
                       "scaleOption": image_item.get("scaleOption", 0),
                       "scale9Grid": image_item.get("scale9Grid"),
                       "output": path.name,
                       "outputSha256": hashlib.sha256((output / path.name).read_bytes()).hexdigest()})
    record = {"packages": sources, "components": components, "assets": assets}
    (HERE / "result-native-source.json").write_text(json.dumps(record, ensure_ascii=False, indent=2), encoding="utf-8")
    for c in components:
        print(c["name"], c["width"], c["height"])
        if c["name"] == "LoadingPage":
            print(json.dumps(c, ensure_ascii=False))
        if c["name"] == "GroupBattleOverviewPage":
            print(json.dumps(next(n for n in c["children"] if n["name"] == "Rewards"), ensure_ascii=False))
    print(json.dumps(assets, ensure_ascii=False))


if __name__ == "__main__":
    main()
