"""Write exact source-row and resource integration requests for M, without importing assets."""
import hashlib
import json
from pathlib import Path

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[3]
evidence = json.loads((HERE / "source-and-target-evidence.json").read_text(encoding="utf-8"))
items = {row["Id"]: row for row in evidence["sourceItems"]}
request = {
    "authorizedScope": "User approved local issue-after-real-construction task10010; no MW058/commission expansion",
    "sheets": [
        {"file": "config/propBlacksmith.xlsx", "sheet": "BlacksmithSetting",
         "addColumns": [["ConstructionTaskID", "int"]], "updateByID": {"60002": {"ConstructionTaskID": 10010}},
         "preserve": {"RequiredTaskID": 60329}},
        {"file": "config/propHomeBuilding.xlsx", "sheet": "HomeBuildingItem",
         "appendRows": [{"ID": identity, "NameSource": items[identity]["Name"],
                         "DescriptionSource": items[identity]["Desc"], "NameTextID": "M_ALLOCATES_STABLE_ID",
                         "DescriptionTextID": "M_ALLOCATES_STABLE_ID", "IconSource": items[identity]["Icon"],
                         "IconPath": "Assets/Data/Widgets/Common/Icons/" + filename, "UseSeconds": 0}
                        for identity, filename in [(76002, "material_76002.png"), (81005, "big_exp.png")]]},
    ],
    "commonText": "M allocates both item name/description rows, edits source only, exports normally and preserves existing translation columns",
    "taskConfig": "Reuse existing exact row10010; no TaskChapter membership change",
    "economyBoundary": "81005 full100 stored by existing generic inventory transaction; no XP conversion or leader level progression",
    "forbidden": ["Invent 76002 shop offer/price", "Remove 76002 formula costs", "Drop 81005 reward", "Hand edit generated C# or Unity YAML"],
}
(HERE / "source-table-request-v1.json").write_text(json.dumps(request, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")

existing = json.loads((ROOT / "tools/multi-party-battle/RESOURCE-MAP-equipment.json").read_text(encoding="utf-8"))
prototype = next(row for row in existing if row.get("sourceId") == evidence["icons"][0]["source"]["source_id"])
resources = []
for icon in evidence["icons"]:
    meta = icon["source"]
    row = {key: prototype[key] for key in ["originalVersion", "manifestSha256", "bundle", "serializedFile", "packagePathId"]}
    row.update({"itemID": icon["itemId"], "source": icon["sourcePng"]["path"],
                "sourceAssetID": meta["id"], "sourceId": meta["source_id"],
                "parentAssetId": meta["parent_asset_id"], "packageId": meta["package_id"],
                "itemId": meta["metadata"]["id"], "sprite": meta["sprite"],
                "sha256": icon["sourcePng"]["sha256"],
                "destination": icon["targetPng"]["path"].removeprefix("client/"),
                "unityGuid": icon["targetGuid"],
                "action": "Reuse exact installed bytes/GUID" if icon["targetPng"]["exists"] else "Native sprite import by M, record GUID afterward",
                "unityGuidStatus": "verified existing meta" if icon["targetGuid"] else "pending native import; do not fabricate or copy another asset GUID",
                "nativeImport": {
                    "settingsReference": "Assets/Data/Widgets/Common/Icons/material_76002.png",
                    "textureType": "Sprite", "spriteImportMode": "Single", "spriteMeshType": "Tight",
                    "spritePivot": [0.5, 0.5], "spritePixelsPerUnit": 100,
                    "alphaSource": "FromInput", "alphaIsTransparency": True,
                    "sRGBTexture": True, "mipmapEnabled": False, "npotScale": "None",
                    "filterMode": "Bilinear", "wrapMode": "Clamp", "isReadable": False,
                    "maxTextureSize": 2048, "textureCompression": "Compressed", "compressionQuality": 50,
                    "platformOverrides": False,
                    "save": "Native AssetDatabase.ImportAsset/TextureImporter.SaveAndReimport; no YAML/meta writing",
                    "cropHandling": "Use verified upright packed PNG exactly, consistent with installed material76002; no invented padding or rescale"
                },
                "consumer": "HomeBuildingItem row + MiniwowStoryDetailsSetup.RefreshRewardItems + UIHomeOpening.PlayTaskRewards",
                "dependencies": "Standalone extracted PNG; no runtime FGUI package/atlas dependency after original verified crop"})
    resources.append(row)
(HERE / "resource-request-v1.json").write_text(json.dumps(resources, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
print(json.dumps({"sourceRows": len(request["sheets"]), "resourceRows": len(resources),
                  "version": resources[0]["originalVersion"], "81005Bundle": resources[1]["bundle"]["path"]}))
