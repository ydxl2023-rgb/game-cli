"""Independently check captured forge/trade deltas; this is not a UI or work-order verdict."""
import argparse
import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]


def load(path):
    return json.loads(Path(path).read_text(encoding="utf-8-sig"))


def saved(value):
    return value.get("save", value.get("village", value))


def rows(name):
    data = load(ROOT / "client/Assets/Data/Jsons/Excels" / (name + "Config.bytes"))
    values = data.get("data", data.get("list", data.get("values")))
    if isinstance(values, dict):
        return list(values.values())
    assert isinstance(values, list), "Inspect the actual exported configuration schema before checking."
    return values


def wallet(state, hero):
    if hero == state["heroId"]:
        return state["heroGold"]
    assert hero in state["recruit"]["heroes"], "Trade recipient must be genuinely owned."
    return state["heroGoldById"][str(hero)]


def equipment(state):
    forge = state["blacksmith"]
    result = list(forge["shelf"]) + list(forge["equipped"].values())
    ids = [item["id"] for item in result]
    assert len(ids) == len(set(ids)), "Equipment instance duplicated across owners or shelf."
    return {item["id"]: item["recipeId"] for item in result}


def verify(before, after, operation, recipe_id, hero, quantity):
    if operation == "rejected":
        assert before == after, "Rejected/cancelled operation mutated durable state."
        return
    recipe = next(row for row in rows("BlacksmithRecipe") if row["ID"] == recipe_id)
    previous = before["blacksmith"]
    current = after["blacksmith"]
    old_equipment = equipment(before)
    new_equipment = equipment(after)
    if operation == "forge":
        costs = {str(row["ItemID"]): row["Amount"] * quantity for row in rows("BlacksmithCost")
                 if row["RecipeID"] == recipe_id}
        assert costs, "Missing source costs must not silently permit free forging."
        for key in set(before["items"]) | set(after["items"]) | set(costs):
            assert after["items"].get(key, 0) == before["items"].get(key, 0) - costs.get(key, 0), key
        created = set(new_equipment) - set(old_equipment)
        assert len(created) == quantity and all(new_equipment[key] == recipe_id for key in created)
        assert all(new_equipment[key] == value for key, value in old_equipment.items())
        assert current["equipped"] == previous["equipped"]
        assert current["forged"].get(str(recipe_id), 0) == previous["forged"].get(str(recipe_id), 0) + quantity
        assert current["sold"] == previous["sold"] and current["revenue"] == previous["revenue"]
        assert before["heroGold"] == after["heroGold"]
        assert before.get("heroGoldById", {}) == after.get("heroGoldById", {})
    elif operation == "trade":
        assert before["items"] == after["items"], "Trade must use recipient wallet, not player inventory."
        assert old_equipment == new_equipment, "Trading lost, duplicated, or recreated an instance."
        received = current["equipped"][str(hero)]
        assert received["recipeId"] == recipe_id
        assert received in previous["shelf"] and received not in current["shelf"]
        prior = previous["equipped"].get(str(hero))
        if prior:
            assert prior in current["shelf"], "Replaced instance must follow documented current return-to-shelf policy."
        for owner, item in previous["equipped"].items():
            if owner != str(hero):
                assert current["equipped"][owner] == item, "Trade affected another hero."
        assert wallet(after, hero) == wallet(before, hero) - recipe["Price"]
        for owner in {before["heroId"]} | set(before["recruit"]["heroes"]):
            if owner != hero:
                assert wallet(before, owner) == wallet(after, owner), "Trade charged another hero."
        assert current["revenue"] == previous["revenue"] + recipe["Price"]
        assert current["sold"].get(str(recipe_id), 0) == previous["sold"].get(str(recipe_id), 0) + 1
        assert current["forged"] == previous["forged"]


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--before", type=Path, required=True)
    parser.add_argument("--after", type=Path, required=True)
    parser.add_argument("--operation", choices=["forge", "trade", "rejected"], required=True)
    parser.add_argument("--recipe", type=int, default=110001)
    parser.add_argument("--hero", type=int, default=125)
    parser.add_argument("--quantity", type=int, default=1)
    arguments = parser.parse_args()
    assert arguments.quantity > 0
    verify(saved(load(arguments.before)), saved(load(arguments.after)), arguments.operation,
           arguments.recipe, arguments.hero, arguments.quantity)
    print(json.dumps({"assertionsPassed": True, "operation": arguments.operation,
                      "scope": "captured economy only; candidate provenance, UI and full case verdict separate"}))
