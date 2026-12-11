"""Map every required area/discovery/catalog bitmap to its original FGUI identity."""
from pathlib import Path
import hashlib
import json
import sys
from PIL import Image, ImageChops

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
TABLES = ROOT / "research/config-study/tables"
EXPORT = ROOT / "client/Assets/Data/Jsons/Excels"
OUTPUT = HERE / "supplement-assets"
OUTPUT.mkdir(exist_ok=True)
sys.path.insert(0, str(ROOT / "tools"))
from fairy_catalog import parse


def load(path):
    return json.loads(path.read_text(encoding="utf-8"))


def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


metadata = {}
for path in (ROOT / "extracted-resources/fairygui").rglob("*.json"):
    row = load(path)
    if row.get("ui_url") and row.get("sprite") and path.with_suffix(".png").exists():
        metadata["ui://" + row["package_name"] + "/" + row["name"]] = (path, row)

package_path = HERE / "recovery/extracted-resources/assets/data/ui/atlas/mapicon/mapicon_fui.bytes"
package = parse(package_path)
items = {item["id"]: item for item in package["items"]}
mapicon = OUTPUT / "mapicon-original"
mapicon.mkdir(exist_ok=True)
for sprite in package["sprites"]:
    item = items[sprite["item_id"]]
    atlas_item = items[sprite["atlas_id"]]
    atlas = package_path.parent / ("mapicon_" + Path(atlas_item["file"]).stem + ".png")
    if sprite["rotated"]:
        raise ValueError("MapIcon packed rotation requires its actual declared conversion")
    with Image.open(atlas) as image:
        x, y, width, height = sprite["rect"]
        crop = image.crop((x, y, x + width, y + height))
        crop.save(mapicon / (item["name"] + ".png"))
    row = dict(package_name=package["name"], name=item["name"], sprite=sprite,
               ui_url="ui://" + package["package_id"] + item["id"],
               originalPackage=package_path.relative_to(ROOT).as_posix(), packageSha256=sha(package_path),
               originalAtlas=atlas.relative_to(ROOT).as_posix(), atlasSha256=sha(atlas),
               metadata=item)
    path = mapicon / (item["name"] + ".json")
    path.write_text(json.dumps(row, ensure_ascii=False, indent=2), encoding="utf-8")
    metadata["ui://" + package["name"] + "/" + item["name"]] = (path, row)

required = {}
for table, source_field, target_table in [("tbbattlearea", "AreaIcon", "ExploreArea"),
                                           ("tbbattlestage", "Icon", "ExploreStage"),
                                           ("tbadventurerandomevent", "Icon", "ExploreRandomEvent")]:
    targets = load(EXPORT / (target_table + "Config.bytes"))["data"]
    for row in load(TABLES / (table + ".json")):
        required[targets[str(row["ID"])]["IconPath"]] = row[source_field]

catalog = load(ROOT / "client/Library/GameCLI/ExploreSystem/configuration/catalog-proposal01/catalog-plan.json")
for row in catalog["newCatalogItems"]:
    required[row["icon"]] = row["source"]["Icon"]
    required[row["smallIcon"]] = row["source"]["SmallIcon"]

for index in range(5):
    required["Assets/Data/Widgets/Explore/Images/expl_icon_42_" + str(index + 1) + ".png"] = (
        "ui://Level/expl_icon_42_" + str(index + 1))

assets = []
for destination, original in sorted(required.items()):
    path, row = metadata[original]
    image_path = path.with_suffix(".png")
    target = OUTPUT / (str(len(assets)).zfill(3) + "_" + Path(destination).name)
    with Image.open(image_path) as image:
        padded = Image.new("RGBA", tuple(row["sprite"]["original_size"]))
        padded.alpha_composite(image.convert("RGBA"), tuple(row["sprite"]["offset"]))
        padded.save(target)
    current = ROOT / "client" / destination
    assets.append(dict(original=original, uiUrl=row["ui_url"], source=image_path.relative_to(ROOT).as_posix(),
                       sourceSha256=sha(image_path), sourceMetadata=path.relative_to(ROOT).as_posix(),
                       sourceMetadataSha256=sha(path), padded=target.relative_to(ROOT).as_posix(),
                       paddedSha256=sha(target), destination=destination, reuse=current.exists(),
                       currentSha256=sha(current) if current.exists() else None))

heroes = {row["ID"]: row for row in load(TABLES / "tbhero.json")}
dispatch = load(EXPORT / "ExploreDispatchHeroConfig.bytes")["data"]
prior = {125: "Assets/Data/Widgets/Battle/Images/hero_head_20025_native.png",
         129: "Assets/Data/Widgets/Battle/Images/hero_head_20029_native.png",
         133: "Assets/Data/Widgets/Battle/Images/hero_head_20033_native.png",
         138: "Assets/Data/Widgets/Common/Icons/hero_head_20038_native.png"}
roster = []
mask_path = ROOT / "extracted-resources/fairygui/Common/images/hero_head_01.png"
mask_meta = load(mask_path.with_suffix(".json"))["sprite"]
with Image.open(mask_path) as cropped:
    mask = Image.new("RGBA", tuple(mask_meta["original_size"]))
    mask.alpha_composite(cropped.convert("RGBA"), tuple(mask_meta["offset"]))
for identity in map(int, dispatch):
    hero = heroes[identity]
    original = hero["HeadIcon"]
    path, metadata_row = metadata[original]
    source = path.with_suffix(".png")
    with Image.open(source) as cropped:
        head = Image.new("RGBA", tuple(metadata_row["sprite"]["original_size"]))
        head.alpha_composite(cropped.convert("RGBA"), tuple(metadata_row["sprite"]["offset"]))
    raw = OUTPUT / ("RawHead" + str(identity) + ".png")
    head.save(raw)
    raw_destination = "Assets/Data/Widgets/Common/Icons/RawHead" + str(identity) + ".png"
    assets.append(dict(original=original, uiUrl=metadata_row["ui_url"],
                       source=source.relative_to(ROOT).as_posix(), sourceSha256=sha(source),
                       padded=raw.relative_to(ROOT).as_posix(), paddedSha256=sha(raw),
                       destination=raw_destination, reuse=(ROOT / "client" / raw_destination).exists()))
    footer = prior.get(identity)
    if footer is None:
        # Same original HeroHead mask and source geometry as the accepted first-battle footer authoring.
        head.putalpha(ImageChops.multiply(head.getchannel("A"), mask.getchannel("A")))
        composed = Image.new("RGBA", (160, 160))
        composed.alpha_composite(head, (-33, -34))
        image = OUTPUT / ("FooterHead" + str(identity) + ".png")
        composed.save(image)
        footer = "Assets/Data/Widgets/Common/Icons/ExploreHead" + str(identity) + ".png"
        assets.append(dict(original=original, uiUrl=metadata_row["ui_url"],
                           source=source.relative_to(ROOT).as_posix(), sourceSha256=sha(source),
                           padded=image.relative_to(ROOT).as_posix(), paddedSha256=sha(image),
                           maskSource=mask_path.relative_to(ROOT).as_posix(), maskSha256=sha(mask_path),
                           destination=footer, reuse=(ROOT / "client" / footer).exists()))
    quality = hero["HeroQuality"]["value"]
    roster.append(dict(heroId=identity, rawPath=raw_destination, footerPath=footer, quality=quality,
                       framePath="Assets/Data/Widgets/Battle/Images/hero_head_"
                       + ("epic_" if quality == 2 else "") + "frame_native.png"))

result = dict(assets=assets, roster=roster, discoveryIconPaths=sorted({row["IconPath"] for row in
    load(EXPORT / "ExploreRandomEventConfig.bytes")["data"].values()}),
    qualityMarkers=["Assets/Data/Widgets/Explore/Images/expl_icon_42_" + str(i + 1) + ".png" for i in range(5)])
(HERE / "supplement-inputs.json").write_text(json.dumps(result, ensure_ascii=False, indent=2), encoding="utf-8")
print(json.dumps(dict(assets=len(assets), importNew=sum(not row["reuse"] for row in assets),
                      discoveryIcons=len(result["discoveryIconPaths"]))))
