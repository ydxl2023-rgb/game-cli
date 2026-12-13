"""Independent source-table and village transaction checks used by the hero batch."""
import json
from pathlib import Path
import re

ROOT = Path(__file__).resolve().parents[3]


def source(name):
    return json.loads((ROOT / f"research/config-study/tables/tb{name}.json").read_bytes())


def exported(name):
    return json.loads((ROOT / f"client/Assets/Data/Jsons/Excels/{name}Config.bytes").read_bytes())["data"]


heroes = {r["ID"]: r for r in source("hero")}
star_rows = {(r["StarGroup"], r["Star"]): r for r in source("herostar")}
learned = {r["ID"]: r["StarMapToSkillList"] for r in source("herostarmaptoskilllist")}
levels = {(r["LevelGroup"], r["Level"]): r for r in source("herolevel")}
types = {r["ID"]: r["AttributeType"]["value"] for r in source("attribute")}
addition = {r["ID"]["value"]: r["Addition"]["value"] for r in source("totalattribute")}


def cost(hero, previous):
    if not previous:
        return heroes[hero]["UnlockChip"]
    return star_rows[heroes[hero]["StarGroup"], previous]["CostValue"]


def verify_tables():
    stock = {row["Id"] for row in source("item")}
    growth, recruit, forge = map(exported, ("HeroGrowth", "RecruitHero", "BlacksmithHero"))
    stars, advances, abilities, maps = map(exported, ("HeroStar", "HeroLevel", "HeroAbility", "HeroSkillMap"))
    language, tasks = map(exported, ("Language", "Task"))
    stats = exported("HeroStat")
    definitions = {r["ID"]["value"]: r for r in source("totalattribute")}
    groups = source("global")[0]
    assert len(stats) == 48 and sum(bool(r["Icon"]) for r in stats.values()) == 4
    for section, key in enumerate(("HeroBaseAttrArray", "HeroAdditiveAttrArray", "HeroSpecialAttrArray")):
        for index, raw in enumerate(groups[key]):
            cfg = stats[str(raw["value"])]
            ref = definitions[raw["value"]]
            assert (cfg["Section"], cfg["Position"]) == (section, index)
            assert cfg["DataType"] == ref["DataType"]["value"]
            assert cfg["Addition"] == ref["Addition"]["value"]
            for target, original in (("Name", "Name"), ("Description", "Desc")):
                assert language.get(cfg[target], cfg[target]) == ref[original]
            if cfg["Icon"]:
                assert cfg["Icon"].endswith(ref["Icon"].split("/")[-1] + ".png")
                assert (ROOT / "client" / cfg["Icon"]).is_file()
    assert len(growth) == len(heroes) == len(recruit) == len(forge) == 57
    assert len(stars) == 96 and len(advances) == 3420 and len(abilities) == 570 and len(maps) == 1368
    assert {r["ID"] for r in recruit.values() if r["TaskID"] == 60219} == {139, 143, 127}
    for identity, hero in heroes.items():
        row = growth[str(identity)]
        for key in ("Sort", "ChipID", "GeneralFragment", "UnlockChip", "TranslateChip", "MaxLevel",
                    "LevelGroup", "InitStar", "MaxStar", "StarGroup"):
            assert row[key] == hero[key], (identity, key, row[key], hero[key])
        assert hero["ChipID"] in stock and hero["GeneralFragment"] in stock
        assert forge[str(identity)]["Trade"] == hero["TradeType"]["value"]
        for star in range(1, 25):
            assert maps[str(identity * 1000 + star)]["Skills"] == learned[identity][str(star)]
    for (group, star), row in star_rows.items():
        dst = stars[str(row["ID"])]
        assert (dst["StarGroup"], dst["Star"], dst["CostValue"]) == (group, star, row["CostValue"])
        attrs = {types[a["AttributeID"]]: a["AttributeValue"] for a in row["Attribute"]}
        for field, key in zip(("Attack", "Health", "Armor"), (4100, 4101, 4107)):
            assert dst[field] == attrs[addition[types[key]]]
    for row in levels.values():
        dst = advances[str(row["ID"])]
        assert all(dst[k] == row[k] for k in ("Level", "LevelGroup", "CostValue"))
        assert list(zip(dst["AttributeIDs"], dst["Values"])) == [
            (a["AttributeID"], a["AttributeValue"]) for a in row["Attribute"]]
    skill_defs = {row["ID"]: row for row in source("heroskill")}
    effects = {row["Id"]: row for row in source("heroskilleffect")}
    buffs = {row["ID"]: row for row in source("heroskillbuff")}
    fight, actions, states = map(exported, ("FightSkill", "FightSkillEffect", "FightBuff"))
    used = {key for series in learned.values() for keys in series.values() for key in keys}
    refs = set(used)
    for key in used:
        dst = abilities[str(key)]
        assert dst["Level"] == skill_defs[key]["Level"]
        assert language.get(dst["Name"], dst["Name"]) == skill_defs[key]["Name"], key
        assert language.get(dst["Description"], dst["Description"]).strip(), key
        refs.update(skill_defs[key]["Target"]["Ids"])
    direct = set()
    for key in refs:
        assert fight[str(key)]["EffectIDs"] == skill_defs[key]["Effects"]
        direct.update(skill_defs[key]["Effects"])
    queue = [effects[k] for k in direct]
    seen = set()
    for k in direct:
        assert actions[str(k)]["EffectType"] == effects[k]["EffectType"]["value"]
    while queue:
        data = queue.pop()["Effect"] or {}
        for key in [data.get(k) for k in ("BuffId", "ShieldId", "Id", "TargetBuffId", "AddBuffId")] + data.get("Ids", []):
            if isinstance(key, int) and key in buffs and key not in seen:
                assert states[str(key)]["EffectType"] == buffs[key]["EffectType"]["value"]
                seen.add(key)
                queue.append(buffs[key])
    relevant = []
    for task in source("task"):
        key = task["TaskID"]
        condition = task["FinishConditionType"]["value"]
        if 60000 <= key < 70000 and condition in (70, 73, 101, 114):
            dst = tasks[str(key)]
            assert dst["SourceConditionType"] == condition and dst["FinishValue"] == task["FinishValue"]
            assert dst["Param1"] == task["FinishConditionValues"].get("Param1", 0)
            relevant.append(key)
    assert len(relevant) == 15
    return dict(heroes=len(growth), stars=len(stars), levels=len(advances), maps=len(maps), attributes=len(stats),
                skills=len(used), referenced=len(refs), effects=len(direct), buffs=len(seen), tasks=relevant)


def explore_income(before, after):
    old, new = before["explore"], after["explore"]
    gained = {}
    pending = set(new["eventReceipts"]) - set(old["eventReceipts"])
    if pending:
        events = exported("ExploreDispatchEvent")
        counts = dict(old["counts"])
        for hero, dispatch in old["dispatches"].items():
            receipt = dispatch["dispatchId"] + ":" + str(dispatch["sequence"])
            if receipt not in pending:
                continue
            pending.remove(receipt)
            event = events[str(dispatch["eventId"])]
            kind = str(event["EventType"])
            counts[kind] = counts.get(kind, 0) + 1
            if event["RewardItemID"] and event["RewardAmount"]:
                item = str(event["RewardItemID"])
                gained[item] = gained.get(item, 0) + event["RewardAmount"]
        assert not pending and counts == new["counts"], (pending, counts)
    return gained


def verify_upgrade(before, after, hero, previous, general=False):
    identity = str(hero)
    cfg = heroes[hero]
    target = previous + 1 if previous else cfg["InitStar"]
    key = f"{hero}:{previous}"
    first = str(cfg["ChipID"])
    other = str(cfg["GeneralFragment"])
    required = cost(hero, previous)
    pieces = min(required, before["items"].get(first, 0))
    supplement = required - pieces
    assert not supplement or (previous and general)
    assert key not in before["heroReceipts"]
    receipt = {"star": target, "dedicated": pieces, "general": supplement}
    assert after["heroReceipts"] == {**before["heroReceipts"], key: receipt}
    assert after["growth"][identity]["star"] == target
    gained = explore_income(before, after)
    for item in set(before["items"]) | set(after["items"]) | set(gained):
        spent = pieces if item == first else supplement if item == other else 0
        assert before["items"].get(item, 0) + gained.get(item, 0) - after["items"].get(item, 0) == spent, item
    if previous:
        assert before["growth"][identity]["star"] == previous
        for field in ("heroGold", "heroGoldById", "healthPoints", "recruit", "blacksmith", "lastFight"):
            assert before[field] == after[field], field
    else:
        assert hero not in before["recruit"]["heroes"] and after["recruit"]["heroes"].count(hero) == 1
        assert set(after["recruit"]["heroes"]) == set(before["recruit"]["heroes"]) | {hero}
    return receipt


def verify_member(saved, report, hero):
    key = str(hero)
    progress = saved["growth"][key]
    cfg = heroes[hero]
    line = levels[cfg["LevelGroup"], progress["level"]]
    bonus = star_rows[cfg["StarGroup"], progress["star"]]
    base = {a["AttributeID"]: a["AttributeValue"] for a in line["Attribute"]}
    rates = {types[a["AttributeID"]]: a["AttributeValue"] for a in bonus["Attribute"]}
    equipment = saved["blacksmith"]["equipped"].get(key)
    recipe = exported("BlacksmithRecipe")[str(equipment["recipeId"])] if equipment else {}
    member, = [person for lane in report["formation"] for person in lane["members"] if person["ownedHeroId"] == hero]
    assert member["star"] == progress["star"] and member["level"] == progress["level"]
    assert member["skillIds"] == learned[hero][str(progress["star"])]
    rule = exported("FightRule")[str(report["stageId"])]
    for name, source_id in zip(("Health", "Attack", "Armor"), (4101, 4100, 4107)):
        value = int((base[source_id] + recipe.get(name, 0)) * (1 + rates[addition[types[source_id]]] / 10000))
        denom = rule[name + "Input"]
        numer = rule[name + "Output"]
        if name == "Health":
            assert member["maxHealth"] == (value * numer + denom - 1) // denom
            assert member["health"] == (saved["healthPoints"][key] * numer + denom - 1) // denom
        else:
            assert member[name.lower()] == max(int(name == "Attack"), value * numer // denom)
    return member


if __name__ == "__main__":
    print(json.dumps(verify_tables()))
