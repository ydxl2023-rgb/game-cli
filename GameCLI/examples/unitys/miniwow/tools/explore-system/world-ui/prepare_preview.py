"""Prepare exact original area-preview components and image inputs without Unity writes."""
from pathlib import Path
import argparse
import hashlib
import json
from PIL import Image


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--project", type=Path, default=Path(__file__).resolve().parents[3])
    parser.add_argument("--output", type=Path, default=Path(__file__).resolve().parent)
    args = parser.parse_args()
    root, output = args.project.resolve(), args.output.resolve()
    decoder = root / "tools/first-battle/fidelity/exact/decode_ui.py"
    source = decoder.read_text(encoding="utf8").replace('        ITEMS[pid][row["id"]] = row', '''        if kind == 0:
            row["scaleOption"] = r.read("B")
            if row["scaleOption"] == 1:
                row["scale9Grid"] = [r.read("i") for _ in range(4)]
        ITEMS[pid][row["id"]] = row''')
    ns = {"__file__": str(decoder), "__name__": "explore_preview_source"}
    exec(compile(source, str(decoder), "exec"), ns)
    for name in ("common", "level"):
        ns["load_package"](name)
    names = {"ExploreRewardPreviewPage", "CommonItem", "ItemTier", "CommonItemBubble", "BlurBlackBG"}
    components = [ns["component"](row) for rows in ns["ITEMS"].values() for row in rows.values()
                  if row["kind"] == 3 and row["name"] in names]
    if len(components) != len(names):
        raise ValueError("Original preview component identity changed")
    urls = set()
    for component in components:
        for node in component["children"]:
            if node["kind"] == 0:
                urls.add("ui://" + node["package"] + node["source"])
    assets = []
    bitmap_dir = output / "preview-assets"
    bitmap_dir.mkdir(parents=True, exist_ok=True)
    for url in sorted(urls):
        item = ns["ITEMS"][url[5:13]][url[13:]]
        package = ns["PACKAGES"][item["package"]]["name"]
        path = root / "extracted-resources/fairygui" / package / item["source"].strip("/")
        path = path / (item["name"] + ".png")
        metadata = json.loads(path.with_suffix(".json").read_text(encoding="utf8"))
        if metadata["crop_orientation"] != "upright":
            raise ValueError("Unreviewed original image rotation " + str(path))
        with Image.open(path) as packed:
            image = Image.new("RGBA", tuple(metadata["sprite"]["original_size"]))
            image.alpha_composite(packed.convert("RGBA"), tuple(metadata["sprite"]["offset"]))
            image.save(bitmap_dir / path.name)
        padded = bitmap_dir / path.name
        assets.append(dict(name=item["name"], url=url, source=path.relative_to(root).as_posix(),
                           sourceSha256=digest(path), padded="preview-assets/" + path.name,
                           paddedSha256=digest(padded), size=metadata["sprite"]["original_size"],
                           scaleOption=item.get("scaleOption", 0), scale9Grid=item.get("scale9Grid"),
                           destination="Assets/Data/Widgets/Explore/Preview/Images/" + path.name,
                           candidates=[p.relative_to(root / "client").as_posix()
                                       for p in sorted((root / "client/Assets/Data/Widgets").rglob(path.name))
                                       if digest(p) == digest(padded)]))
    record = dict(packages=ns["PACKAGES"], decoderSha256=digest(decoder), components=components,
                  assets=assets, mechanism="Original complete RewardPreview list and CommonItem.Show(id)")
    destination = output / "preview-inputs.json"
    destination.write_text(json.dumps(record, ensure_ascii=False, indent=2), encoding="utf8")
    print(json.dumps(dict(components=len(components), images=len(assets), sha256=digest(destination))))


if __name__ == "__main__":
    main()
