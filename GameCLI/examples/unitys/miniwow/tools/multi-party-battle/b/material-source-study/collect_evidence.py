"""Capture read-only task 10010 adaptation evidence without changing product assets."""
import hashlib
import json
import re
from pathlib import Path

import openpyxl

ROOT = Path(__file__).resolve().parents[4]
OUT = Path(__file__).resolve().parent


def read_json(relative):
    return json.loads((ROOT / relative).read_text(encoding="utf-8-sig"))


def digest(relative):
    path = ROOT / relative
    return {"path": relative, "exists": path.exists(),
            "sha256": hashlib.sha256(path.read_bytes()).hexdigest() if path.exists() else None}


def source_rows(filename, key, identities):
    return [row for row in read_json("research/config-study/tables/" + filename)
            if row.get(key) in identities]


def workbook_rows(filename, sheet, identities):
    book = openpyxl.load_workbook(ROOT / "config" / filename, read_only=True, data_only=True)
    rows = list(book[sheet].values)
    selected = [list(row) for row in rows[3:] if row[0] in identities]
    book.close()
    return {"file": "config/" + filename, "sheet": sheet,
            "headers": list(rows[1]), "rows": selected}


shops = read_json("research/config-study/tables/tbshop.json")
paths = [
    "research/config-study/tables/tbtask.json", "research/config-study/tables/tbitem.json",
    "research/config-study/tables/tbshop.json", "research/config-study/tables/tbheroequip.json",
    "research/code-study/managed/decompiled/HotUpdate/Zombie/TaskProxy.cs",
    "research/code-study/managed/decompiled/HotUpdate/Zombie/UIForgeView.cs",
    "research/code-study/managed/decompiled/HotUpdate/Zombie/ForgeProxy.cs",
    "research/code-study/managed/decompiled/HotUpdate/Zombie/UITradeMarketView.cs",
    "research/code-study/managed/decompiled/HotUpdate/Zombie/ShopProxy.cs",
    "research/code-study/managed/decompiled/HotUpdate/Zombie/UIShopBuyView.cs",
    "client/Assets/Scripts/Systems/Task/TaskCollectionEntity.cs",
    "client/Assets/Scripts/Systems/Task/TaskEntity.cs",
    "client/Assets/Scripts/Systems/Task/TaskSystem.cs",
    "client/Assets/Scripts/Systems/Task/TaskEvents.cs",
    "client/Assets/Scripts/Systems/Home/HomeVillageEntity.cs",
    "client/Assets/Scripts/Systems/Home/HomeVillageRuntime.cs",
    "client/Assets/Scripts/Systems/Home/HomeSystem.cs",
    "client/Assets/Scripts/Systems/Home/UI/UIHomeOpening.Rewards.cs",
    "client/Assets/Scripts/Systems/Blacksmith/BlacksmithSystem.cs",
    "client/Assets/Scripts/Systems/Blacksmith/BlacksmithEntity.cs",
    "client/Assets/Editor/MiniwowStoryDetailsSetup.cs",
    "client/LocalPackages/com.oathx.core/Runtime/XPluginManager.cs",
    "config/propBlacksmith.xlsx", "config/propHomeBuilding.xlsx", "config/propTask.xlsx",
    "config/propCommonText.xlsx", "client/Assets/Data/Widgets/Opening/UIHomeOpening.prefab",
]
items = read_json("client/Assets/Data/Jsons/Excels/HomeBuildingItemConfig.bytes")["data"]
tasks = read_json("client/Assets/Data/Jsons/Excels/TaskConfig.bytes")["data"]
chapters = read_json("client/Assets/Data/Jsons/Excels/TaskChapterConfig.bytes")["data"]
icons = []
for item, relative, target in [
    (76002, "extracted-resources/fairygui/CommonIcon/material/material_76002", "material_76002"),
    (81005, "extracted-resources/fairygui/CommonIcon/big_exp", "big_exp"),
]:
    meta = read_json(relative + ".json")
    destination = "client/Assets/Data/Widgets/Common/Icons/" + target + ".png"
    target_meta = ROOT / (destination + ".meta")
    guid = re.search(r"^guid: (.+)$", target_meta.read_text(), re.M).group(1) if target_meta.exists() else None
    icons.append({"itemId": item, "source": meta, "sourcePng": digest(relative + ".png"),
                  "targetPng": digest(destination), "targetGuid": guid})

evidence = {
    "scope": "Read-only proposal; no implementation or Unity execution",
    "sourceTask": source_rows("tbtask.json", "TaskID", {10010}),
    "sourceItems": source_rows("tbitem.json", "Id", {76001, 76002, 81005}),
    "sourceForgeRecipes": source_rows("tbheroequip.json", "ID", set(range(110001, 110006))),
    "sourceShop": {"rowCount": len(shops), "rowsWith76002Anywhere":
                   [row for row in shops if "76002" in json.dumps(row)]},
    "targetTask": tasks["10010"],
    "targetChapter3": chapters["3"],
    "targetChapterMembership10010": [key for key, row in chapters.items() if 10010 in row["TaskIDs"]],
    "targetDisplayRows": {str(key): items.get(str(key)) for key in [76002, 81005]},
    "workbooks": [
        workbook_rows("propBlacksmith.xlsx", "BlacksmithSetting", {60002}),
        workbook_rows("propHomeBuilding.xlsx", "HomeBuildingItem", {76002, 81005}),
        workbook_rows("propTask.xlsx", "Task", {10010, 60325, 60329}),
    ],
    "icons": icons,
    "hashes": [digest(path) for path in paths],
}
(OUT / "source-and-target-evidence.json").write_text(json.dumps(evidence, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
print(json.dumps({"output": str(OUT / "source-and-target-evidence.json"),
                  "recipes": len(evidence["sourceForgeRecipes"]),
                  "shopRows76002": len(evidence["sourceShop"]["rowsWith76002Anywhere"]),
                  "displayRows": evidence["targetDisplayRows"],
                  "icons": [{"id": icon["itemId"], "installed": icon["targetPng"]["exists"]} for icon in icons]}, ensure_ascii=False))
