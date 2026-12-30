"""用实际导出表进行成长试算。只写调用者指定的报告，不读写玩家数据库。"""
import argparse
import json
from collections import Counter
from pathlib import Path

HERE = Path(__file__).resolve().parent
TABLES = HERE.parents[1] / "client/Assets/Data/Jsons/Excels"
WEIGHTS = ("Stamina", "Strength", "Agility", "Wit", "Spirit", "Hp", "Mp",
           "Attack", "Defense", "HpRecover", "MpRecover", "HitRate", "DodgeRate",
           "BlockRate", "CriticalRate", "CriticalStrikeRate", "Damage")


def read_table(name):
    return json.loads((TABLES / (name + "Config.bytes")).read_bytes())["data"]


def ceil_div(n, d):
    return (n + d - 1) // d


def gear_goal(stats, anchors, multiplier):
    for (low, start), (high, end) in zip(anchors, anchors[1:]):
        if low <= stats["Level"] <= high:
            rate = start * (high - low) + (end - start) * (stats["Level"] - low)
            return ceil_div((stats["Attack"] + stats["Defense"]) * rate * multiplier,
                            (high - low) * 1000 * 1000)
    raise ValueError("装备曲线缺少等级 " + str(stats["Level"]))


def hero_rows(rules, const, tasks, heroes, payroll):
    names = {}
    for task in tasks.values():
        if task["Condition"] != "ReceiveFreeHero":
            continue
        data = json.loads(task["Parameters"])
        if data.get("specialization"):
            names[data["heroConfigId"]] = data["job"] + "·" + data["specialization"]
    assert len(names) >= 21 and names.keys() <= heroes.keys()
    names[10001] = "村长"
    attrs = read_table("Attr")
    weights = {key: int(const[str(10006 + i)]["Value"]) for i, key in enumerate(WEIGHTS)}
    assert weights["Attack"] == weights["Defense"] == 72
    for key, hero in sorted(heroes.items()):
        cap = rules["capacity"]
        previous = 0
        assert hero["AttrFactor"] == 0
        for level in range(1, 101):
            stats = attrs[str(hero["Attr"] + level)]
            assert stats["Level"] == level
            stats["Damage"] = sum(stats[x] for x in ("Light", "Fire", "Ice", "Dark"))
            total = sum(stats[x] * weight for x, weight in weights.items())
            base = (total + weights["Attack"] // 2) // weights["Attack"]
            need = gear_goal(stats, rules["gearPermilleByLevel"],
                             rules["specializationPermille"].get(str(key), 1000))
            assert base + need >= previous, (key, level)
            previous = base + need
            yield dict(configurationId=key, role=names.get(key, "旧模板"), level=level,
                       capacity=cap["base"] + (level - 1) * cap["perLevel"],
                       salary=0 if key == 10001 else payroll["salary"] + (level - 1) * rules["salaryRaise"],
                       base=base, gear=need, target=base + need)


def load_menu(rule, products):
    lookup = {p["id"]: p for p in products["foods"]}
    prices = {str(p["id"]): p["price"] for p in products["materials"]}
    row = rule.copy()
    if "product" in row:
        dish = lookup[row["product"]]
        row.update(name=dish["name"], satiety=dish["satiety"],
                   ingredients={str(c["id"]): c["number"] for c in dish["costs"]})
    row["cost"] = sum(prices[key] * count for key, count in row["ingredients"].items()) + row.get("processing", 0)
    return row


def rescale(units, old_cap, new_cap):
    return (units * new_cap + old_cap // 2) // old_cap


def wants_meal(units, cap, threshold):
    return units * 100 < cap * 60 * threshold


def consume(units, remainder, minutes, speed, cap):
    drop, remainder = divmod(remainder + minutes * speed * cap, 100)
    return max(0, units - drop), remainder


def simulate(hero, food, products, payroll, sample):
    """Stocked canteen, one approval opportunity a day, no travel delay."""
    cap = hero["capacity"]
    units = rescale(products["initial"] * 60, 100, cap)
    remainder = 0
    wallet = payroll["startingGold"]
    paid = receipts = expenses = meals = starving = missed = 0
    rounds = sample["days"]
    for _ in range(rounds):
        paid += hero["salary"]
        wallet += hero["salary"]
        for minute in range(24 * 60):
            fighting = minute // 60 in sample["combatHours"]
            speed = products["perHour"] + (products["extraCombat"] if fighting else 0)
            units, remainder = consume(units, remainder, 1, speed, cap)
            if not fighting and wants_meal(units, cap, payroll["mealBelow"]):
                if wallet >= food["fee"]:
                    units = min(cap * 60, units + food["satiety"] * 60)
                    meals += 1
                    wallet -= food["fee"]
                    receipts += food["fee"]
                    if (meals - 1) % food.get("yield", 1) == 0:
                        expenses += food["cost"]
                else:
                    missed += 1
            if units * 100 <= cap * 60 * products["starve"]:
                starving += 1
    delta_treasury = receipts - paid - expenses
    assert delta_treasury + wallet - payroll["startingGold"] == -expenses
    return dict(meals=meals, paid=paid, receipts=receipts, wallet=wallet,
                expenses=expenses, treasury=delta_treasury, starving=starving, missed=missed)


def shortage(required, stock, reserved=0, incoming=0):
    return max(0, required - max(0, stock - reserved) - incoming)


def outfit_example(sample, const, hero):
    items = read_table("Item")
    bonuses = {}
    for gift in json.loads(const["90010"]["Value"]):
        item = items[str(gift[0])]
        if not item["PartType"] or gift[1] <= 0:
            continue
        if item["ProfessionType"] and hero["ProfessionType"] not in item["ProfessionType"]:
            continue
        assert not item["IgnoreParts"]
        part = item["PartType"]
        bonuses[part] = max(gift[1], bonuses.get(part, 0))
    weapon = items[str(sample["weapon"])]
    assert hero["ProfessionType"] in weapon["ProfessionType"]
    assert weapon["PartType"] not in bonuses and not set(weapon["IgnoreParts"]) & bonuses.keys()
    return sum(bonuses.values())


def chapter(tasks):
    stash = Counter()
    stages = set()
    for entry in tasks.values():
        if "levelChapter" not in entry["Parameters"]:
            continue
        mission = json.loads(entry["Parameters"])
        if mission.get("levelChapter") != 1 or entry["ID"] >= 65000:
            continue
        stages.add(mission["levelNumber"])
        for item in entry["Rewards"]:
            stash[item["Id"]] += item["Num"]
    assert stages == set(range(1, 11))
    return stash


def inspect_rules(rows, sample, goods, payroll, menus, heroes):
    assert len(heroes) >= 24 and len(rows) == len(heroes) * 100
    assert len({(r["configurationId"], r["level"]) for r in rows}) == len(rows)
    assert all(r["salary"] == 0 for r in rows if r["configurationId"] == 10001)
    assert len({r["salary"] for r in rows if r["configurationId"] == sample["heroConfigId"]}) == 100
    assert [m["from"] for m in menus] == sorted(set(m["from"] for m in menus))
    assert menus[0]["from"] == 1 and all(0 < m["fee"] and m.get("yield", 1) > 0 for m in menus)
    assert 0 < goods["starve"] < goods["weak"] < payroll["mealBelow"] < goods["energized"] <= 100
    assert len(set(sample["combatHours"])) == len(sample["combatHours"])
    assert all(0 <= hour < 24 for hour in sample["combatHours"])
    assert shortage(8, 3) == 5 and shortage(8, 3, 1, 6) == 0
    assert shortage(8, 10, 4) == 2 and shortage(8, 1, 0, 10) == 0
    caps = sorted({row["capacity"] for row in rows})
    assert len(caps) == 100
    for cap in caps:
        border = cap * 60 * payroll["mealBelow"] // 100
        assert not wants_meal(border, cap, payroll["mealBelow"])
        assert wants_meal(border - 1, cap, payroll["mealBelow"])
        assert rescale(4800, 100, cap) == 48 * cap
        result = (cap * 60, 0)
        for _ in range(61):
            result = consume(*result, 1, goods["perHour"], cap)
        assert result == consume(cap * 60, 0, 61, goods["perHour"], cap)


def report(rules):
    const, tasks = read_table("Const"), read_table("Task")
    heroes = {v["ID"]: v for v in read_table("Character").values() if v["Type"] == 1}
    goods, pay = json.loads(const["90023"]["Value"]), json.loads(tasks["65110"]["Parameters"])
    sample = rules["sample"]
    menus = [load_menu(m, goods) for m in rules["menus"]]
    rows = list(hero_rows(rules, const, tasks, heroes, pay))
    inspect_rules(rows, sample, goods, pay, menus, heroes)
    levels = {r["level"]: r for r in rows if r["configurationId"] == sample["heroConfigId"]}
    days = sample["days"]
    combat = len(sample["combatHours"])
    rate = goods["perHour"] * 24 + goods["extraCombat"] * combat
    lines = [
        "# 英雄成长试算结果", "",
        f"按当前导出表计算 {len(heroes)} 个模板 × 100 级，共 {len(rows):,} 行。以下取{levels[1]['role']}，模板 {sample['heroConfigId']}。"
        "同等级不同专精使用各自的属性行。村长的工资为 0。", "",
        f"每个等级分别跑 {days} 个完整游戏日，每日战斗 {combat} 小时，消耗上限的 {rate}%。"
        f"初始饱食 {goods['initial']}%，钱包 {pay['startingGold']} 金。每日预付一份工资，假设村长足额批准，余额可存下买装备。"
        f"脱战且饱食低于 {pay['mealBelow']}% 时立即就餐。假设旅店库存充足，无路程、等候、死亡和其他消费。", "",
        "## 用餐和战力", "",
        "用餐列均为累计次数。战力以基础属性和装备折算，未分配天赋。推荐餐随等级选取，只用于比较，不限制低级英雄的食谱。", "",
        "|等级|上限|日薪|裸身战力|装备要求|目标战力|全吃炸鱼|推荐餐|推荐餐次数|",
        "|---:|---:|---:|---:|---:|---:|---:|---|---:|"
    ]
    cash = []
    crew = []
    choices = []
    for lv, hero in levels.items():
        dish = next(m for m in reversed(menus) if lv >= m["from"])
        result = simulate(hero, dish, goods, pay, sample)
        assert result["starving"] == result["missed"] == 0, (lv, result)
        if lv not in sample["levels"]:
            continue
        fish = simulate(hero, menus[0], goods, pay, sample)
        if lv in sample["compareLevels"]:
            for option in menus:
                if option["from"] > lv:
                    continue
                x = simulate(hero, option, goods, pay, sample)
                assert not x["missed"]
                choices.append(f"|{lv}|{option['name']}|{x['meals']}|{x['expenses']}|{x['wallet']}|")
        lines.append(f"|{lv}|{hero['capacity']}|{hero['salary']}|{hero['base']}|{hero['gear']}|"
                     f"{hero['target']}|{fish['meals']}|{dish['name']} +{dish['satiety']}|{result['meals']}|")
        daily = []
        for size in sample["teams"]:
            pots = ceil_div(result["meals"] * size, dish.get("yield", 1))
            external = pots * dish["cost"]
            saved = (result["paid"] - result["receipts"]) * size
            daily.append(ceil_div(external, days))
            if lv in sample["compareLevels"]:
                crew.append(f"|{lv}|{size}|{pots}|{external}|{saved}|{daily[-1]}|{ceil_div(external + saved, days)}|")
        cash.append(f"|{lv}|{result['paid']}|{result['receipts']}|{result['wallet']}|"
                    f"{result['expenses']}|{result['treasury']}|" + "|".join(map(str, daily)) + "|")
    lines.extend(["", "## 采购与现金", "",
        f"前五个数值列均为一名雇员在 {days} 天内的总额或期末值。按商店全价外采，整锅采购，跨日留存。"
        "末列为多人同餐、共享余量时仅覆盖采购和加工的日均外部收入下限，向上取整。"
        "若还要维持镇库余额，需另补雇员净储蓄。未计村长、建筑投资、药费、装备费及现金周转金。自采可减少外购。", "",
        "|等级|批薪|回流餐费|期末钱包|外购和加工|镇库净变动|" +
        "|".join(str(size) + " 名雇员每天需外收" for size in sample["teams"]) + "|",
        "|---:|---:|---:|---:|---:|---:|" + "---:|" * len(sample["teams"]), *cash, "",
        "所有等级在此假设下都能支付推荐餐。镇库变化加钱包变化等于外购和加工支出的负值。低成本旧菜与新增多份配方按下表区分。", "",
        "|参考等级|旅店等级|餐食|一锅成本|出餐数|每份英雄餐费|", "|---:|---:|---|---:|---:|---:|"])
    for dish in menus:
        lines.append(f"|{dish['from']}|{dish['inn']}|{dish['name']}|{dish['cost']}|{dish.get('yield', 1)}|{dish['fee']}|")
    lines.extend(["", "## 多人周转金", "",
        "全镇收支平衡只需弥补外购与加工消耗。若希望镇库也持平，还需补足暂时留在英雄钱包的储蓄。"
        "英雄用积蓄购买装备会有回流，未在本表预扣。最后两列按日向上取整，不能相加。", "",
        "|等级|雇员数|整锅数|采购与加工|工资净留存|全镇日需|镇库日需|",
        "|---:|---:|---:|---:|---:|---:|---:|", *crew])
    lines.extend(["", "## 同级替代餐", "",
        "同一英雄、相同工资、仅换菜单。费用按整锅计算，期末未吃完的成品仍在旅店。", "",
        "|等级|餐食|用餐次数|外购和加工|期末钱包|", "|---:|---|---:|---:|---:|", *choices])
    hero = levels[sample["equipmentLevel"]]
    equipped = outfit_example(sample, const, heroes[hero["configurationId"]])
    before = hero["base"] + equipped
    after = before + sample["attack"]
    order = sample["order"]
    gap = shortage(order["number"], order["stock"])
    assert before < hero["target"] <= after and gap > 0
    stash = chapter(tasks)
    lines.extend(["", "## 换装验算", "",
        f"假定 {hero['level']} 级英雄穿上初始赠品中同槽取优的三件护具，合计 +{equipped}，主手无词条。"
        f"实际战力 {before}，目标 {hero['target']}，缺 {hero['target'] - before}。"
        f"给可穿主手 {sample['weapon']} 配置攻击 +{sample['attack']} 后战力 {after}，可以结单。"
        "这里只验证指定组合，不代表剧情自动把赠品分给该英雄。", "",
        f"若订单需要 {order['number']} 份材料 {order['material']}，可用 {order['stock']} 份，需要补 {gap} 份。"
        f"英雄支付 {order['fee']} 金，工坊消耗 {order['processing']} 金加工，镇库净增 {order['fee'] - order['processing']}，"
        f"全镇金币净减 {order['processing']}。材料另记。", "",
        f"第一章十次剧情远征任务共奖励金币 {stash[70001]}、交易香料 {stash[78101]}、精铁 {stash[78102]}、"
        f"霜丝 {stash[78103]}、星砂 {stash[78104]}。这些是一次性收入。未计建筑专件、关内掉落、守村和交易。", "",
        "重新生成请运行 `python tools/growth/simulate.py --write`。规则与限制见 [成长方案](../../HERO_TOWN_GROWTH.md)。", ""])
    return "\n".join(lines), rows


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--rules", type=Path, default=HERE / "rules.json")
    mode = parser.add_mutually_exclusive_group()
    mode.add_argument("--write", action="store_true", help="更新同目录 REPORT.md")
    mode.add_argument("--check", action="store_true", help="对照已保存的试算结果")
    parser.add_argument("--matrix", type=Path, help="另存全部等级的 JSON 数组")
    args = parser.parse_args()
    if not __debug__:
        parser.error("请使用正常模式运行，保留数值断言。")
    content, rows = report(json.loads(args.rules.read_text(encoding="utf-8-sig")))
    output = HERE / "REPORT.md"
    if args.matrix:
        args.matrix.write_text(json.dumps(rows, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    if args.write:
        output.write_text(content, encoding="utf-8")
    elif args.check:
        if output.read_text(encoding="utf-8") != content:
            raise SystemExit("试算结果发生变化，请核对规则和工程表。")
        print(f"通过 {len(rows)} 条逐级目标、100 档餐费与逐分钟饱食、换装、缺口及收支检查。")
    else:
        print(content)


if __name__ == "__main__":
    main()

