"""Add only the independently found missing 60329 reward display item to frozen v1 requests."""
import copy
import hashlib
import json
import re
from pathlib import Path

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[3]


def read(relative):
    return json.loads((ROOT / relative).read_text(encoding="utf-8-sig"))


def sha(path):
    return hashlib.sha256((ROOT / path).read_bytes()).hexdigest()


source_item = next(row for row in read("research/config-study/tables/tbitem.json") if row["Id"] == 83008)
meta = read("extracted-resources/fairygui/CommonIcon/big_horn.json")
current = "Assets/Data/Widgets/BattleEntry/Images/big_horn.png"
target = current
guid = re.search(r"^guid: (.+)$", (ROOT / "client" / (current + ".meta")).read_text(), re.M).group(1)
request = json.loads((HERE / "source-table-request-v1.json").read_text(encoding="utf-8"))
request["defect"] = "D-INTEGRATION-02: current HomeBuildingItem and reward binding omit 60329 reward83008"
request["sheets"][1]["appendRows"].append({
    "ID": 83008, "NameSource": source_item["Name"], "DescriptionSource": source_item["Desc"],
    "NameTextID": "M_ALLOCATES_STABLE_ID", "DescriptionTextID": "M_ALLOCATES_STABLE_ID",
    "IconSource": source_item["Icon"], "IconPath": target, "UseSeconds": 0,
})
(HERE / "source-table-request-v2.json").write_text(json.dumps(request, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")

resources = json.loads((HERE / "resource-request-v1.json").read_text(encoding="utf-8"))
resource = copy.deepcopy(resources[1])
resource.update({
    "itemID": 83008, "source": "extracted-resources/fairygui/CommonIcon/big_horn.png",
    "sourceAssetID": meta["id"], "sourceId": meta["source_id"], "parentAssetId": meta["parent_asset_id"],
    "packageId": meta["package_id"], "itemId": meta["metadata"]["id"], "sprite": meta["sprite"],
    "sha256": sha("extracted-resources/fairygui/CommonIcon/big_horn.png"),
    "currentUnityPath": current, "currentUnitySha256": sha("client/" + current),
    "destination": target, "unityGuid": guid, "unityGuidStatus": "verified existing meta; reuse without moving",
    "action": "Reuse existing exact Sprite/GUID/path by M instruction; do not move or duplicate/import a second PNG",
    "referenceEffect": "Existing prefab references and producer path remain unchanged; only add item display row and refresh reward bindings",
    "consumer": "Task60329 -> HomeBuildingItem83008 -> UIHomeOpening reward ID/sprite binding; existing BattleEntry horn sprite keeps same GUID",
})
resource["nativeImport"]["save"] = "No import or move needed; reuse existing Sprite and unchanged importer/meta"
resources.append(resource)
(HERE / "resource-request-v2.json").write_text(json.dumps(resources, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")

display = read("client/Assets/Data/Jsons/Excels/HomeBuildingItemConfig.bytes")["data"]
prefab = (ROOT / "client/Assets/Data/Widgets/Home/UIHomeOpening.prefab").read_text(encoding="utf-8-sig")
packed = re.search(r"^  rewardItemIds: ([0-9a-f]+)$", prefab, re.M).group(1)
raw_ids = bytes.fromhex(packed)
ids = [int.from_bytes(raw_ids[index:index + 4], "little") for index in range(0, len(raw_ids), 4)]
sprite_text = prefab.split("  rewardSprites:\n", 1)[1].split("  recruitButton:", 1)[0]
sprites = re.findall(r"- \{fileID: (\d+)(?:, guid: ([0-9a-f]+), type: 3)?\}", sprite_text)
audit = []
for task_id in [60329, 10010]:
    task = read("client/Assets/Data/Jsons/Excels/TaskConfig.bytes")["data"][str(task_id)]
    for reward in task["Rewards"]:
        identity = reward["Id"]
        slot = ids.index(identity) if identity in ids else -1
        audit.append({"taskID": task_id, "reward": reward, "displayRow": display.get(str(identity)),
                      "rewardSlot": slot, "boundSprite": sprites[slot] if slot >= 0 else None})
report = {"defect": "D-INTEGRATION-02", "sourceItem83008": source_item,
          "currentBindingsAudit": audit, "sourceAndInstalled83008BytesIdentical": resource["sha256"] == resource["currentUnitySha256"],
          "mainAssetsChanged": False, "unityExecuted": False,
          "repair": "Append exactly missing76002/81005/83008 display rows, import only missing81005, reuse existing83008 path/GUID, native RefreshRewardItems then R verification"}
(HERE / "reward-consumer-audit-v2.json").write_text(json.dumps(report, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
print(json.dumps({"items": [row["itemID"] for row in resources], "83008Guid": guid,
                  "83008ExactReuse": report["sourceAndInstalled83008BytesIdentical"],
                  "rewardBindings": [{"task": row["taskID"], "item": row["reward"]["Id"], "slot": row["rewardSlot"]} for row in audit]}))
