"""Prepare source-derived ShopHeroDeal input; only M installs it through UnityCLI."""
from pathlib import Path
import hashlib
import json
from PIL import Image

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
OUT = HERE / "ui-input"


def node(name, kind, x, y, width, height, children=None):
    return dict(id=name, name=name, element=kind,
                rect=dict(x=x, y=y, width=width, height=height), children=children or [])


def text(name, x, y, width, height, size=30, value=""):
    result = node(name, "Text", x, y, width, height)
    result["text"] = dict(content=value, fontSize=size, alignment="left", color="#3E2C1E")
    return result


def main():
    OUT.mkdir(exist_ok=True)
    source = json.loads((HERE / "original-forge-hero-ui.json").read_text(encoding="utf-8"))
    component = next(row for row in source["components"] if row["name"] == "ShopHeroDeal")
    identities = json.loads((HERE / "hero-ui-resource-identities.json").read_text())
    assets = []
    imports = []

    def native_asset(relative, name, targets):
        path = ROOT / "extracted-resources/fairygui" / relative
        meta = json.loads(path.with_suffix(".json").read_text(encoding="utf-8"))
        native = Image.new("RGBA", tuple(meta["sprite"]["original_size"]))
        with Image.open(path) as packed:
            native.alpha_composite(packed.convert("RGBA"), tuple(meta["sprite"]["offset"]))
        output = OUT / (name + ".png")
        native.save(output)
        destination = "Assets/Data/Widgets/Blacksmith/Images/" + name + ".png"
        if targets:
            assets.append(dict(id=name, file=str(output.resolve()), path=destination, usedBy=targets))
        imports.append(dict(source=str(path.relative_to(ROOT)), sourceAssetID=meta["id"],
                            packageId=meta["package_id"], itemId=meta["metadata"]["id"],
                            sourceSha256=hashlib.sha256(path.read_bytes()).hexdigest(),
                            output=str(output.relative_to(ROOT)),
                            sha256=hashlib.sha256(output.read_bytes()).hexdigest(),
                            destination=destination, uses=targets))

    def asset(name, targets):
        row = next(row for row in identities if row["name"] == name and row["image"])
        path = ROOT / row["image"]
        destination = "Assets/Data/Widgets/Blacksmith/Images/" + name + ".png"
        assets.append(dict(id=name, file=str(path.resolve()), path=destination, usedBy=targets))
        imports.append(dict(source=str(path.relative_to(ROOT)), sourceAssetID=row["id"],
                            packageId=row["package_id"], itemId=row["item_id"],
                            sha256=hashlib.sha256(path.read_bytes()).hexdigest(),
                            destination=destination, uses=targets))

    scale = 1.5
    # Coordinates are ShopHeroDeal kzmr1s (653x161), preserving the original vertical buyer row.
    children = [
        node("Card", "Image", 0, 7.5, 979.5, 229.5),
        node("HeadFrame", "Image", 4.5, 0, 192, 192),
        node("HeadMask", "Image", -35.1, -40.8, 271.2, 271.2,
             [node("Head", "Image", -35.1, -40.8, 271.2, 271.2)]),
        node("TradeIcon", "Image", 15.3, 3.6, 60, 58.8),
        node("LevelShield", "Image", 118.5, 104.4, 84, 84,
             [text("Level", 124.5, 123.6, 72, 43.2, 31)]),
        node("FirstStarVisible", "Container", 15.3, 142.8, 48, 48,
             [node("FirstStar", "Image", 15.3, 142.8, 48, 48)]),
        node("SecondStarVisible", "Container", 63.3, 142.8, 48, 48,
             [node("SecondStar", "Image", 63.3, 142.8, 48, 48)]),
        node("ThirdStarVisible", "Container", 111.3, 142.8, 48, 48,
             [node("ThirdStar", "Image", 111.3, 142.8, 48, 48)]),
        text("NameText", 195, 22.5, 241.5, 54),
        node("PowerIcon", "Image", 438, 30, 43.5, 43.5),
        text("Power", 484.5, 22.5, 231, 54),
        node("GoldIcon", "Image", 721.5, 28.5, 43.5, 43.5),
        text("HeroGold", 768, 22.5, 211.5, 54),
        node("EquipmentPanel", "Image", 238.5, 81, 516, 129),
        node("EquipmentVisible", "Container", 439.5, 88.5, 120, 120,
             [node("EquipmentFrame", "Image", 441.75, 90, 115.5, 117.75),
              node("Equipment", "Image", 441.75, 88.5, 115.5, 121.5),
              text("EquipmentTier", 438, 87.75, 51.75, 31.5, 18),
              node("EquipmentSmile", "Image", 510, 147, 63, 63),
              node("EquipmentStar", "Image", 484.5, 169.5, 30, 30)]),
        node("EmptyWeaponVisible", "Container", 439.5, 88.5, 120, 120,
             [node("EmptyWeapon", "Image", 439.5, 89.25, 119.25, 118.5)]),
        node("DealClick", "Button", 774, 112.5, 174, 91.5,
             [text("DealLabel", 820.5, 124.5, 81, 52.5, 37, "交易")]),
        node("EquipmentTitle", "Image", 238.5, 81, 133.5, 42),
        text("EquipmentLabel", 246, 81, 114, 39, 27, "当前装备"),
    ]
    next(child for child in children if child["name"] == "LevelShield")["children"][0]["text"]["alignment"] = "center"
    next(child for child in children if child["name"] == "EquipmentLabel")["text"].update(
        alignment="center", color="#F0DDB8")
    row = dict(schemaVersion="1", uiName="UIBlacksmithHero",
               referenceResolution=dict(width=980, height=242),
               nodes=[node("UIBlacksmithHero", "Container", 0, 0, 979.5, 241.5, children)])
    for name, targets in [("common_bg_11", ["Card"]), ("common_bg_6", ["EquipmentPanel"]),
                          ("common_button_5_0", ["DealClick"]), ("common_icon_19", ["PowerIcon"]),
                          ("small_gold", ["GoldIcon"]), ("shop_title_8", ["EquipmentTitle"])]:
        asset(name, targets)
    native_asset("Common/images/hero_head_01.png", "hero_head_01", ["HeadMask"])
    native_asset("CommonIcon/yxpz_icon_1.png", "yxpz_icon_1", ["LevelShield"])
    native_asset("Common/images/common_icon_10_3.png", "common_icon_10_3",
                 ["FirstStar", "SecondStar", "ThirdStar"])
    native_asset("Common/images/common_icon_10.png", "common_icon_10", ["EquipmentStar"])
    native_asset("Common/images/common_bg_21.png", "common_bg_21_native", ["EquipmentFrame"])
    asset("shop_icon_8", ["EquipmentSmile"])
    for name in ["common_bg_4_0", "common_bg_4_1", "common_bg_25_4", "common_bg_25_6",
                 "common_bg_25_7", "common_bg_25_8", "common_bg_25_9"]:
        native_asset("Common/images/" + name + ".png", name, [])
    for name in ["zhiye_01", "zhiye_06", "zhiye_03", "zhiye_04", "zhiye_05"]:
        native_asset("CommonIcon/" + name + ".png", name, [])
    (OUT / "UIBlacksmithHero.json").write_text(json.dumps(row, ensure_ascii=False, indent=2), encoding="utf-8")
    (OUT / "UIBlacksmithHero.materials.json").write_text(json.dumps(
        dict(schemaVersion="1", uiName="UIBlacksmithHero", assets=assets), indent=2), encoding="utf-8")

    native_asset("CharacterIcon/NPC/hero_1.png", "ForgeNpc", [])
    page = json.loads((ROOT / "tools/blacksmith-ui/UIBlacksmith.json").read_text(encoding="utf-8"))
    recommendation = next(row for row in page["nodes"][0]["children"] if row["name"] == "Recommendation")
    static_texts = json.loads((HERE / "source-commontext-request-062-ui.json").read_text(encoding="utf-8"))
    static_labels = {row["Name"]: row["Context"] for row in static_texts}
    # ShopRecommendCom status=2 retains its background, NPC loader, name and n46 message.
    # Native loader: (-44,-52),350x300,scale=.9,center/bottom,Fill=None; padded icon400x350.
    recommendation["children"] = [
        node("RecommendationNpc", "Image", -103.5, 577, 540, 472.5),
        text("RecommendationName", 301.5, 754, 246, 66, 48, static_labels["TEXT_BLACKSMITH_NPC_NAME"]),
        text("RecommendationMessage", 322.5, 833.5, 702, 120, 30, static_labels["TEXT_BLACKSMITH_NO_RECOMMENDATION"]),
    ]
    hero = next(row for row in page["nodes"][0]["children"] if row["name"] == "HeroVisible")
    # The first row retains the already installed source ShopHeroCom position; the viewport stretches.
    hero["children"] = [node("Heroes", "Container", 49.5, 1055.5, 979.5, 680,
                            [node("HeroesViewport", "Container", 49.5, 1055.5, 979.5, 680,
                                  [node("HeroesContent", "Container", 49.5, 1055.5, 979.5, 680)])])]
    (OUT / "UIBlacksmith.json").write_text(json.dumps(page, ensure_ascii=False, indent=2), encoding="utf-8")
    materials = json.loads((ROOT / "tools/blacksmith-ui/UIBlacksmith.materials.json").read_text(encoding="utf-8"))
    for entry in materials["assets"]:
        entry["file"] = str((ROOT / "tools/blacksmith-ui" / entry["file"]).resolve())
        entry["usedBy"] = [name for name in entry["usedBy"] if name != "HeroCard"]
    materials["assets"] = [entry for entry in materials["assets"] if entry["usedBy"]]
    materials["assets"].append(dict(id="ForgeNpc", file=str((OUT / "ForgeNpc.png").resolve()),
        path="Assets/Data/Widgets/Blacksmith/Images/ForgeNpc.png", usedBy=["RecommendationNpc"]))
    (OUT / "UIBlacksmith.materials.json").write_text(json.dumps(materials, indent=2), encoding="utf-8")

    heroes = {row["ID"]: row for row in json.loads(
        (ROOT / "research/config-study/tables/tbhero.json").read_text(encoding="utf-8"))}
    for identity in (125, 127, 129, 133, 139, 143):
        name = heroes[identity]["HeadIcon"].split("/")[-1]
        packed_path = ROOT / "extracted-resources/fairygui/CharacterIcon/HeroHead" / (name + ".png")
        meta = json.loads(packed_path.with_suffix(".json").read_text(encoding="utf-8"))
        if meta["crop_orientation"] != "upright":
            raise ValueError("Native portrait orientation is not verified")
        native = Image.new("RGBA", tuple(meta["sprite"]["original_size"]))
        with Image.open(packed_path) as packed:
            native.alpha_composite(packed.convert("RGBA"), tuple(meta["sprite"]["offset"]))
        output = OUT / ("RawHead" + str(identity) + ".png")
        native.save(output)
        imports.append(dict(source=str(packed_path.relative_to(ROOT)), sourceAssetID=meta["id"],
                            packageId=meta["package_id"], itemId=meta["metadata"]["id"],
                            sourceSha256=hashlib.sha256(packed_path.read_bytes()).hexdigest(),
                            output=str(output.relative_to(ROOT)),
                            sha256=hashlib.sha256(output.read_bytes()).hexdigest(),
                            destination="Assets/Data/Widgets/Common/Icons/RawHead" + str(identity) + ".png",
                            uses=["UIBlacksmithHero/Head"]))
    (OUT / "imports.json").write_text(json.dumps(imports, indent=2), encoding="utf-8")
    (OUT / "SOURCE.json").write_text(json.dumps(dict(
        package=source["package"], packageId=source["packageId"], version=source["version"],
        source=source["source"], sha256=source["sha256"],
        componentId=component["id"], componentSize=[component["width"], component["height"]], scale=scale,
        nativeBinding="HeadMask requires UnityEngine.UI.Mask with showMaskGraphic=false; retain source alpha mask. "
                      "Dynamic HeadFrame/TradeIcon/EmptyWeapon use the exact source controller selection in "
                      "BlacksmithHero config. Native HeroLevel style0 and initialStar1 use original assets. "
                      "EmptyWeaponVisible must use alpha0.5 as UIShopHeroCom.Refresh specifies. "
                      "Heroes is vertical ScrollRect, cell979.5x241.5, template inactive, no four-column grid.",
        limits="Base source relations restored into authored row; current candidate requires real UI review. "
               "No unsupported strengthening/affix/level upgrades or fake controller sample values."),
        indent=2), encoding="utf-8")


if __name__ == "__main__":
    main()
