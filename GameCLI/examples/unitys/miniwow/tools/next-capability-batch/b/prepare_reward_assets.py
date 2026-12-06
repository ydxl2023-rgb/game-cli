"""Stage source images and record native asset imports for M; never touch official assets."""
import hashlib
import json
from pathlib import Path
from PIL import Image, ImageChops

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
OUT = HERE / "assets"
OUT.mkdir(exist_ok=True)
request = json.loads((HERE / "source-table-request-b.json").read_text(encoding="utf-8"))
results = request["mergeRows"][0]["rows"]
sources = ROOT / "extracted-resources/fairygui"
imports = []


def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def source_image(path):
    meta = json.loads(path.with_suffix(".json").read_text(encoding="utf-8"))
    sprite = meta.get("sprite")
    image = Image.open(path).convert("RGBA")
    if sprite:
        native = Image.new("RGBA", tuple(sprite["original_size"]))
        native.alpha_composite(image, tuple(sprite["offset"]))
        image = native
    return image, meta


def stage(path, destination):
    image, meta = source_image(path)
    output = OUT / Path(destination).name
    image.save(output)
    imports.append({"source": path.relative_to(ROOT).as_posix(), "sourceSha256": sha(path),
        "sourceAssetID": meta["id"], "sourcePackageID": meta["package_id"],
        "sourceItemID": meta["metadata"]["id"], "output": output.relative_to(ROOT).as_posix(),
        "destination": destination, "sha256": sha(output), "nativeSize": image.size})
    return destination


for row in results:
    qualityName = Path(row["RewardQualityIconPath"]).name
    # Original NewHeroPage quality controller page2 uses GearIcon.default d23kbk34da.
    assert qualityName == "hero_quality_epic_native.png", qualityName
    quality = sources / "Hero/Imgs/card_3_0.png"
    stage(quality, row["RewardQualityIconPath"])
    for index, target in enumerate(row["RewardSkillIconPaths"]):
        source = next(sources.rglob(Path(target).name.removeprefix("Skill_")))
        destination = "Assets/Data/Widgets/Common/Icons/Skill_" + source.name
        row["RewardSkillIconPaths"][index] = stage(source, destination)

stage(sources / "CommonIcon/icon_samll_item_3120038.png",
      "Assets/Data/Widgets/Common/Icons/icon_samll_item_3120038.png")

head, meta = source_image(sources / "CharacterIcon/HeroHead/hero_head_20038.png")
mask, maskMeta = source_image(sources / "Common/images/hero_head_01.png")
head.putalpha(ImageChops.multiply(head.getchannel("A"), mask.getchannel("A")))
output = OUT / "hero_head_20038_native.png"
icon = Image.new("RGBA", (160, 160))
icon.alpha_composite(head, (-33, -34))
icon.save(output)
imports.append({"source": "extracted-resources/fairygui/CharacterIcon/HeroHead/hero_head_20038.png",
    "sourceAssetID": meta["id"], "sourceSha256": sha(sources / "CharacterIcon/HeroHead/hero_head_20038.png"),
    "maskAssetID": maskMeta["id"], "maskSha256": sha(sources / "Common/images/hero_head_01.png"),
    "output": output.relative_to(ROOT).as_posix(), "sha256": sha(output),
    "destination": "Assets/Data/Widgets/Common/Icons/hero_head_20038_native.png",
    "nativeLoaderOffset": [-33, -34], "nativeLoaderSize": [160, 160]})
bodyPath = stage(sources / "CharacterIcon/Hero/hero_20038.png",
                 "Assets/Data/Widgets/BattleEntry/Images/hero_20038_body.png")
body, _ = source_image(sources / "CharacterIcon/Hero/hero_20038.png")
halfPath = stage(sources / "CharacterIcon/HeroGallery/Illus_hero_20038.png",
                 "Assets/Data/Widgets/BattleEntry/Images/hero_20038_half.png")
modelFolder = ROOT / "extracted-resources/assets/data/spines/hero_20038"
nodes = json.loads((HERE / "hero138-resource-request.json").read_text(encoding="utf-8"))["nodes"]
meshTransform = json.loads((ROOT / nodes[1]["source"]).read_text(encoding="utf-8"))
meshObject = meshTransform["m_GameObject"]["m_PathID"]
renderers = [json.loads(path.read_text(encoding="utf-8"))
             for path in (modelFolder / "_subassets/MeshRenderer").glob("*.json")]
meshOrder = next(row["m_SortingOrder"] for row in renderers if row["m_GameObject"]["m_PathID"] == meshObject)
(HERE / "hero138-presentation-input.json").write_text(json.dumps({
    "id": 138, "model": "hero_20038", "head": "Assets/Data/Widgets/Common/Icons/hero_head_20038_native.png",
    "body": bodyPath, "bodySize": body.size, "half": halfPath,
    "sameQualityReference": 127, "frame": "Assets/Data/Widgets/BattleEntry/Images/hero_head_epic_frame_native.png",
    "skeletonPath": "Assets/Data/Scenes/FirstBattle/hero_20038/Skeleton.asset",
    "gatheringPartScale": 1, "text": [0, 1.4, 0], "buff": [0, .5, 0], "foot": [0, 0, 0],
    "meshPosition": [0, -.04500000178813934, 0], "meshScale": [1, 1, 1],
    "meshRotation": [0, 0, 0, 1], "source": "hero138-resource-request.json"
    , "meshOrder": meshOrder, "column": 2
}, indent=2), encoding="utf-8")
unique = {row["destination"]: row for row in imports}
(HERE / "reward-asset-imports.json").write_text(json.dumps(list(unique.values()), indent=2), encoding="utf-8")
(HERE / "source-table-request-b.json").write_text(json.dumps(request, ensure_ascii=False, indent=2), encoding="utf-8")
print(json.dumps({"imports": len(unique), "sourceOnly": True, "officialAssetsUnchanged": True}))
