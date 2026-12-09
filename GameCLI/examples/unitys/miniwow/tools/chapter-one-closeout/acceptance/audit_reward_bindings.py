"""Read-only authored reward coverage for actual chapter-one task rewards; no YAML writes."""
from pathlib import Path
import argparse
import hashlib
import json
import re
import struct

ROOT = Path(__file__).resolve().parents[3]
CLIENT = ROOT / "client"


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--output", type=Path, required=True)
    parser.add_argument("--item-table", default="HomeBuildingItemConfig")
    args = parser.parse_args()
    inputs = []

    def table(name):
        path = CLIENT / "Assets/Data/Jsons/Excels" / (name + ".bytes")
        inputs.append(path)
        return json.loads(path.read_text(encoding="utf-8-sig"))["data"]

    chapter = table("TaskChapterConfig")["1"]["TaskIDs"]
    tasks = table("TaskConfig")
    items = table(args.item_table)
    rewards = sorted({reward["Id"] for ident in chapter for reward in tasks[str(ident)]["Rewards"]})
    prefab = CLIENT / "Assets/Data/Widgets/Opening/UIHomeOpening.prefab"
    inputs.append(prefab)
    contents = prefab.read_text(encoding="utf-8")
    data = bytes.fromhex(re.search(r"^  rewardItemIds: ([0-9a-fA-F]+)$", contents, re.M)[1])
    ids = list(struct.unpack("<" + "i" * (len(data) // 4), data))
    block = re.search(r"^  rewardSprites:\n((?:  - [^\n]+\n)+)", contents, re.M)[1]
    sprites = [int(value) for value in re.findall(r"fileID: (-?\d+)", block)]
    rows = []
    for ident in rewards:
        index = ids.index(ident) if ident in ids else -1
        rows.append({"itemId": ident, "slot": index,
                     "spriteAssigned": index >= 0 and index < len(sprites) and sprites[index] != 0,
                     "captionDefinition": items.get(str(ident)),
                     "tasks": [task for task in chapter if any(reward["Id"] == ident for reward in tasks[str(task)]["Rewards"])]})
    result = {"passed": len(ids) == len(sprites) and all(row["spriteAssigned"] and row["captionDefinition"] for row in rows),
              "scope": "Explicit current rewardItemIds/rewardSprites and named item-table contract, read only. Re-review if the product changes its presentation mechanism.",
              "itemTable": args.item_table, "idCount": len(ids), "spriteCount": len(sprites), "requiredRewards": rows,
              "inputs": [{"path": str(path), "sha256": hashlib.sha256(path.read_bytes()).hexdigest()} for path in inputs]}
    args.output.write_text(json.dumps(result, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    print(json.dumps({"passed": result["passed"], "requiredRewardIds": rewards,
                      "missing": [row["itemId"] for row in rows if not row["spriteAssigned"] or not row["captionDefinition"]]}))


if __name__ == "__main__":
    main()
