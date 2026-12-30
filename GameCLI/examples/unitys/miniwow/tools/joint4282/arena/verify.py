"""Compare original arena data with the installed runtime tables and generated classes."""
import csv
import hashlib
import json
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
sys.path.insert(0, str(ROOT / "tools/arena-system/config"))
import arena

data, texts = arena.tables(False)
assets = ROOT / "client/Assets"
tables = assets / "Data/Jsons/Excels"


class Installed:
    """Map the exporter checker directly to its two installed destinations."""

    def __truediv__(self, directory):
        return {"json": tables, "csharp/client": assets/"Scripts/Config/client"}[directory]


arena.check(data, texts, Installed())
for name in (*data, "Task", "TaskGuide", "Language", "TaskRewardDisplay", "CommonText"):
    print(name, hashlib.sha256((tables/(name+"Config.bytes")).read_bytes()).hexdigest(),
          len(data.get(name, [])) or "link")
installed = json.loads((tables/"TaskConfig.bytes").read_bytes())["data"]
with (HERE/"tasks.csv").open("w", encoding="utf8", newline="") as stream:
    writer = csv.writer(stream, lineterminator="\n")
    writer.writerow(["id","condition","sourceType","runtimeType","target","jump","rewards"])
    for row in arena.source("task"):
        condition = row["FinishConditionType"]
        if condition["value"] not in (80, 126):
            continue
        key = row["TaskID"]
        task = installed[str(key)]
        rewards = [(x["Id"], x["Num"]) for x in row["Reward"]]
        arena.require(task["SourceConditionType"] == condition["value"] and
                      task["FinishValue"] == row["FinishValue"] and
                      task["GuideID"] == row["JumpType"] and
                      rewards == [(x["Id"], x["Num"]) for x in task["Rewards"]], key)
        writer.writerow([key, condition["name"], condition["value"], task["TaskConditionType"],
                         row["FinishValue"], row["JumpType"], " ".join(f"{i}x{n}" for i,n in rewards)])
with (HERE/"periods.csv").open("w", encoding="utf8", newline="") as stream:
    writer = csv.writer(stream, lineterminator="\n")
    writer.writerow(["id","repeat","min","max","70042","81001"])
    for row in data["ArenaRankReward"]:
        rewards = dict(zip(row["ItemIDs"],row["Amounts"]))
        writer.writerow([row["ID"], row["RepeatType"], row["Min"], row["Max"],
                         rewards[70042], rewards.get(81001,0)])
print("PASS 8 arena tables, installed classes and assets, 10 guide steps, task links")
