"""Independently reconcile one natural first-chapter route against its captured start and exported product tables."""
from pathlib import Path
import argparse
import hashlib
import json


ROOT = Path(__file__).resolve().parents[3]
TABLES = ROOT / "client/Assets/Data/Jsons/Excels"
ORDER = [60001, 60002, 60003, 60004, 60101, 60102, 60103, 60104, 60105,
         60106, 60112, 60113, 60114, 60107, 60108, 60109, 60110, 60111]


def audit(initial, final):
    sources = {}
    errors = []
    ledger = []

    def table(name):
        path = TABLES / (name + ".bytes")
        sources[name] = hashlib.sha256(path.read_bytes()).hexdigest()
        return json.loads(path.read_text(encoding="utf-8-sig"))["data"]

    def require(condition, message):
        if not condition:
            errors.append(message)

    expected = {str(key): value for key, value in initial["save"]["items"].items()}

    def change(item, amount, reason):
        key = str(item)
        expected[key] = expected.get(key, 0) + amount
        ledger.append({"item": item, "delta": amount, "reason": reason})

    tasks = table("TaskConfig")
    require(not initial["save"]["receipts"] and not initial["save"]["passedStages"], "Initial player was not fresh.")
    for task_id in ORDER:
        for reward in tasks[str(task_id)]["Rewards"]:
            change(reward["Id"], reward["Num"], "task reward " + str(task_id))
    costs = table("HomeBuildingCostConfig")
    for cost in costs.values():
        if cost["LevelID"] in (60018001, 60017001):
            change(cost["ItemID"], -cost["Amount"], "first construction " + str(cost["LevelID"]))
    offers = table("ShopGoodsConfig")
    for offer_id in (6001, 6006):
        offer = offers[str(offer_id)]
        change(offer["CurrencyID"], -offer["Price"], "one purchase " + str(offer_id))
        change(offer["ItemID"], offer["Amount"], "one purchased pack " + str(offer_id))
    village_setting = table("VillageSettingConfig")["1"]
    change(village_setting["MaterialID"], -village_setting["MaterialCost"], "one medicine batch")
    medicine = sorted((row for row in table("HomeBuildingGoodsConfig").values() if row["LevelID"] == 60018001),
                      key=lambda row: row["Order"])[0]
    change(medicine["ProductID"], village_setting["OutputCount"], "one medicine batch")
    change(medicine["ProductID"], -1, "one paid treatment")
    inn = table("HomeInnSettingConfig")["60017"]
    food = sorted((row for row in table("HomeBuildingGoodsConfig").values() if row["LevelID"] == 60017001),
                  key=lambda row: row["Order"])[0]
    change(food["MaterialID"], -inn["MaterialCount"], "one food batch")
    change(food["ProductID"], inn["OutputCount"], "one food batch")
    change(food["ProductID"], -1, "one paid meal")
    horn = table("RecruitStepConfig")["60112"]
    change(horn["CostItemID"], -horn["CostCount"], "one paid introductory horn movie")
    battle = table("FightRuleConfig")["101001"]
    change(battle["RewardItemID"], battle["RewardAmount"], "one first-clear reward")
    actual = {str(key): value for key, value in final["save"]["items"].items()}
    for key in sorted(set(expected) | set(actual), key=int):
        require(expected.get(key, 0) == actual.get(key, 0),
                f"Item {key}: expected {expected.get(key, 0)}, actual {actual.get(key, 0)}")
    levels = table("HomeBuildingLevelConfig")
    hospital_price = round(medicine["ServiceBasePrice"] * (1 + levels["60018001"]["PricePercent"] / 100))
    inn_price = round(food["ServiceBasePrice"] * (1 + levels["60017001"]["PricePercent"] / 100))
    save = final["save"]
    require(save["heroGold"] == village_setting["HeroGold"] - hospital_price - inn_price, "Hero service payments do not reconcile.")
    require(save["hospitalRevenue"] == hospital_price, "Hospital income must remain uncollected at this boundary.")
    require(save["innRevenue"] == inn_price, "Inn income does not match one service payment.")
    require(save["buildings"].get("60018") == 1 and save["buildings"].get("60017") == 1, "First-level building ownership mismatch.")
    require(save["heroId"] == 125 and set(save["recruit"]["heroes"]) == {129, 133}, "Free hero ownership mismatch.")
    require(save["recruit"]["pendingHorn"] == 0, "Paid horn operation remains pending.")
    require(save["crafts"] == 1 and save["innCrafts"] == 1 and save["innMeals"] == 1, "Production/service counter mismatch.")
    require(all(save["shopPurchases"].get(str(offer_id)) == 1 for offer_id in (6001, 6006)), "Purchase counters must each remain one.")
    claimed = {row["id"] for row in final["tasks"] if row["status"] == "Claimed"}
    require(set(ORDER) <= claimed, "The eighteen task receipts are not all claimed.")
    economic_tasks = {task_id for task_id in ORDER if tasks[str(task_id)]["Rewards"] or tasks[str(task_id)]["QuestValue"] != 0}
    require(economic_tasks <= set(save["receipts"]), "Economic task receipts are missing.")
    require(final["chapter"] == 2 and final["tracked"] == 60212, "Natural chapter boundary missing.")
    require(101001 in save["passedStages"] and len(save["fightReceipts"]) == 1, "Expected exactly one naturally completed first-stage attempt.")
    report = save["lastFight"]
    require(report["won"] and report["formatVersion"] == 4, "Current natural victory report is missing.")
    health = [lane["encounters"][-1]["rounds"][-1]["actions"][-1]["heroHp"] for lane in report["formation"]]
    require(health == [65, 58, 44], "Natural first-stage v2 health baseline changed: " + str(health))
    return {"passed": not errors, "errors": errors, "ledger": ledger, "expectedItems": expected,
            "actualItems": actual, "sourceTableSha256": sources,
            "scope": "one natural route, exported-table ledger; original server formulas and source XLSX fidelity are separate checks"}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--initial", type=Path, required=True)
    parser.add_argument("--final", type=Path, required=True)
    parser.add_argument("--output", type=Path, required=True)
    args = parser.parse_args()
    result = audit(json.loads(args.initial.read_text()), json.loads(args.final.read_text()))
    with args.output.open("x", encoding="utf-8") as stream:
        json.dump(result, stream, indent=2)
    print(json.dumps({"passed": result["passed"], "errors": result["errors"]}))
    if not result["passed"]:
        raise SystemExit(1)


if __name__ == "__main__":
    main()
