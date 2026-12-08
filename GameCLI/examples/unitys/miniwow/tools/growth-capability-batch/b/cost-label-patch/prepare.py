"""Prepare the narrow forge GoldLabel correction without writing the Unity project."""
from pathlib import Path
import difflib
import hashlib
import json
import shutil
import sys

folder = Path(__file__).resolve().parent
root = folder.parents[3]
sys.path.insert(0, str(root / "tools"))
sys.path.insert(0, str(folder.parent))
from fairy_catalog import Reader
from read_equipment_gears import package


def sha(data):
    return hashlib.sha256(data).hexdigest()


def replace_once(text, old, new):
    assert text.count(old) == 1, old[:120]
    return text.replace(old, new)


source = root / "extracted-resources/assets/data/ui/atlas/common/common_fui.bytes"
data = source.read_bytes()
reader = Reader(data)
assert reader.read("I") == 0x46475549
version = reader.read("I")
assert reader.read("B") == 0
reader.string()
reader.string()
reader.pos += 20
start = reader.pos
assert reader.seek(start, 4)
reader.strings = [reader.string() for _ in range(reader.read("I"))]
if reader.seek(start, 5):
    for _ in range(reader.read("I")):
        index = reader.read("H")
        length = reader.read("I")
        reader.strings[index] = reader.string(length)
reader.seek(start, 1)
raw = None
for _ in range(reader.read("H")):
    length = reader.read("I")
    end = reader.pos + length
    kind = reader.read("B")
    identity = reader.s()
    name = reader.s()
    reader.s()
    reader.s()
    reader.read("B")
    reader.pos += 8
    if kind == 3:
        reader.read("B")
        length = reader.read("I")
        if name == "GoldLabel":
            raw = data[reader.pos : reader.pos + length]
    reader.pos = end
assert raw is not None
component = Reader(raw)
component.strings = reader.strings
assert component.seek(0, 2)
color_gear = None
for _ in range(component.read("H")):
    length = component.read("H")
    begin = component.pos
    end = begin + length
    component.seek(begin, 0)
    component.read("B")
    component.s()
    component.s()
    component.s()
    name = component.s()
    if component.seek(begin, 2):
        for _ in range(component.read("h")):
            length = component.read("h")
            gear_end = component.pos + length
            kind = component.read("B")
            if name == "title" and kind == 4:
                controller = component.read("h")
                states = []
                for _ in range(component.read("h")):
                    page = component.s()
                    if page is not None:
                        states.append({"page": page, "color": [component.read("B") for _ in range(4)],
                                       "stroke": [component.read("B") for _ in range(4)]})
                default = None
                if component.read("B"):
                    default = {"color": [component.read("B") for _ in range(4)],
                               "stroke": [component.read("B") for _ in range(4)]}
                color_gear = {"controller": controller, "states": states, "default": default}
            component.pos = gear_end
    component.pos = end
assert color_gear == {"controller": 0, "states": [{"page": "0", "color": [253, 43, 43, 255],
    "stroke": [0, 0, 0, 255]}], "default": {"color": [255, 245, 228, 255], "stroke": [0, 0, 0, 255]}}
decoded = package(source, ["GoldLabel", "BuildingPanel"])
background = root / "extracted-resources/fairygui/Common/images/hub_bg_2.png"
coin = root / "extracted-resources/fairygui/CommonIcon/small_gold.png"
installed_coin = root / "client/Assets/Data/Widgets/Common/Icons/small_gold.png"
assert coin.read_bytes() == installed_coin.read_bytes()
assets = folder / "assets"
assets.mkdir(exist_ok=True)
shutil.copyfile(background, assets / "hub_bg_2.png")
evidence = {
    "source": str(source.relative_to(root)), "sha256": sha(data), "version": version,
    "component": "GoldLabel/ws012n", "componentSha256": sha(raw), "titleGearColor": color_gear,
    "semantics": "UIBuildingPanel.Refresh selects enough index 0 for insufficient and 1 for sufficient; page 0 uses FD2B2B, other page uses default FFF5E4.",
    "layout": decoded["components"],
    "background": {"source": str(background.relative_to(root)), "sha256": sha(background.read_bytes()),
        "destination": "Assets/Data/Widgets/Common/Icons/hub_bg_2.png", "dimensions": [37, 36],
        "sourceScale9Grid": [9, 0, 8, 36], "unityBorder": [9, 0, 20, 0]},
    "coin": {"source": str(coin.relative_to(root)), "sha256": sha(coin.read_bytes()),
        "existingDestination": "Assets/Data/Widgets/Common/Icons/small_gold.png",
        "originalSize": [48, 48], "offset": [0, 1], "packedSize": [48, 47],
        "hospitalImageNote": "Reuse the existing Image component structure, but replace its big_gold Sprite with this exact original small_gold Sprite."},
    "scope": "Forge new upgrade cost region only. No hospital, configuration, user save, Unity or VM definition writes."
}
(folder / "SOURCE-EVIDENCE.json").write_text(json.dumps(evidence, ensure_ascii=False, indent=2), encoding="utf-8")

editor_path = "client/Assets/Editor/MiniwowBuildingGrowthSetup.cs"
ui_path = "client/Assets/Scripts/Systems/Blacksmith/UI/UIBlacksmith.cs"
originals = {path: (root / path).read_text(encoding="utf-8-sig") for path in [editor_path, ui_path]}
editor = originals[editor_path]
editor = replace_once(editor,
    '    /// <summary>Inspects the current shared scene, actual recipe export and captured icon geometry before rebinding.</summary>',
    '''    /// <summary>Reapplies only the forge panel after a reviewed original cost-label correction.</summary>
    /// <param name="expectedForgeHash">Current forge hash obtained from PreviewUi.</param>
    /// <returns>The current formal-binding targets and persisted prefab hashes.</returns>
    public static string ApplyForgeCost(string expectedForgeHash)
    {
        MiniwowAndroidBuildSetup.RequireIdentity();
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Forge cost authoring requires exclusive edit mode.");
        if (Hash(forgePath) != expectedForgeHash)
            throw new InvalidOperationException("The forge changed after its cost-label preview.");

        BindForgePanel();
        AssetDatabase.SaveAssets();

        return PreviewUi();
    }

    /// <summary>Inspects the current shared scene, actual recipe export and captured icon geometry before rebinding.</summary>''')
editor = replace_once(editor,
    '''            var cost = EnsureText("UpgradeCost", available, title);
            Place(cost.rectTransform, 604.5f, 13.5f, 213, 72);
            cost.fontSize = 36;
            cost.alignment = TextAnchor.MiddleCenter;
            cost.color = new Color32(246, 218, 167, 255);
            var hospital = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Data/Widgets/Hospital/UIHomeHospital.prefab");''',
    '''            var hospital = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Data/Widgets/Hospital/UIHomeHospital.prefab");
            BindForgeCost(available, title, hospital);''')
editor = replace_once(editor,
    '    /// <summary>Binds the original completed-upgrade entrance and framework-owned formula list.</summary>',
    '''    /// <summary>Restores the original GoldLabel children while retaining its existing text binding.</summary>
    /// <param name="available">Forge-only cost and upgrade control region.</param>
    /// <param name="style">Existing original heading used only for the page font.</param>
    /// <param name="hospital">Existing native source for the shared cost Image component.</param>
    private static void BindForgeCost(RectTransform available, Text style, GameObject hospital)
    {
        const string backgroundPath = "Assets/Data/Widgets/Common/Icons/hub_bg_2.png";
        AssetDatabase.ImportAsset(backgroundPath, ImportAssetOptions.ForceUpdate);
        var importer = (TextureImporter)AssetImporter.GetAtPath(backgroundPath);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.mipmapEnabled = false;
        importer.alphaIsTransparency = true;
        importer.spriteBorder = new Vector4(9, 0, 20, 0);
        importer.SaveAndReimport();
        var label = EnsureRect("UpgradeGold", available);
        Place(label, 604.5f, 13.5f, 213, 72);
        var previous = available.Find("UpgradeCost");
        if (previous)
            previous.SetParent(label, false);

        var cost = EnsureText("UpgradeCost", label, style);
        Place(cost.rectTransform, 81, 10.5f, 129, 54);
        cost.fontSize = 33;
        cost.alignment = TextAnchor.MiddleLeft;
        cost.color = Color.white;
        var source = hospital.transform.Find("Header/UpgradeAvailable/RevenueIcon").GetComponent<Image>();
        var backgroundRect = EnsureRect("UpgradeGoldBackground", label);
        var background = backgroundRect.GetComponent<Image>();
        if (!background)
            background = backgroundRect.gameObject.AddComponent<Image>();

        background.sprite = RequiredSprite(backgroundPath);
        background.type = Image.Type.Sliced;
        background.pixelsPerUnitMultiplier = 2f / 3f;
        background.raycastTarget = false;
        Place(backgroundRect, 36, 10.5f, 177, 54);
        backgroundRect.SetAsFirstSibling();
        cost.transform.SetSiblingIndex(1);
        var icon = label.GetComponentsInChildren<Image>(true)
            .SingleOrDefault(image => image.name == "UpgradeGoldIcon");
        if (!icon)
            icon = UnityEngine.Object.Instantiate(source, label, false);

        icon.name = "UpgradeGoldIcon";
        icon.sprite = RequiredSprite("Assets/Data/Widgets/Common/Icons/small_gold.png");
        icon.raycastTarget = false;
        icon.rectTransform.localScale = Vector3.one;
        Place(icon.rectTransform, 0, 1.5f, 72, 70.5f);
        icon.transform.SetAsLastSibling();
    }

    /// <summary>Binds the original completed-upgrade entrance and framework-owned formula list.</summary>''')
ui = originals[ui_path]
ui = replace_once(ui,
    '''        upgradeGlow.gameObject.SetActive(vm.UpgradeAvailable
            && Config.Excel.homeBuildingCostConfig.Values.Where(row => row.LevelID == nextLevelId)
                .All(row => village.Count(row.ItemID) >= row.Amount));
        vm.UpgradeCost = string.Join(" / ", Config.Excel.homeBuildingCostConfig.Values
            .Where(row => row.LevelID == nextLevelId).OrderBy(row => row.ID).Select(row => row.Amount.ToString()));''',
    '''        var costs = Config.Excel.homeBuildingCostConfig.Values.Where(row => row.LevelID == nextLevelId)
            .OrderBy(row => row.ID).ToArray();
        bool enough = costs.All(row => village.Count(row.ItemID) >= row.Amount);
        upgradeGlow.gameObject.SetActive(vm.UpgradeAvailable && enough);
        string cost = string.Join(" / ", costs.Select(row => row.Amount.ToString()));
        vm.UpgradeCost = enough ? "<color=#FFF5E4>" + cost + "</color>"
            : "<color=#FD2B2B>" + cost + "</color>";''')
changes = {editor_path: editor, ui_path: ui}
manifest = []
patch = []
for path, text in changes.items():
    out = folder / "candidate" / path
    out.parent.mkdir(parents=True, exist_ok=True)
    out.write_text(text, encoding="utf-8", newline="\n")
    manifest.append({"path": path, "baseSha256": sha((root / path).read_bytes()), "candidateSha256": sha(out.read_bytes())})
    git_path = "GameCLI/examples/unitys/miniwow/" + path
    patch.extend(difflib.unified_diff(originals[path].splitlines(keepends=True), text.splitlines(keepends=True),
                                    fromfile="a/" + git_path, tofile="b/" + git_path))
(folder / "cost-label.patch").write_text("".join(patch), encoding="utf-8", newline="\n")
(folder / "manifest.json").write_text(json.dumps({"files": manifest, "patchSha256": sha((folder / "cost-label.patch").read_bytes())}, indent=2), encoding="utf-8")
print(json.dumps({"output": str(folder), "files": manifest, "sourceColorGear": color_gear}))
