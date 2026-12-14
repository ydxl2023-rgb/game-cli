"""Build staged equipment Excel sources or check the complete e2cs export.

ForgeProxy.GetFormulas uses HomeBuildingLevel.NormalFormula at the current level.
ForgeProxy.GetOnetimePapers uses the building's separate TierFormula, then bag
quantity. Level on recipes is only the first normal unlock for legacy views.
ForgeProxy.GetAffixInfo joins pack -> attribute -> total attribute. Keep source
row keys, weights and grades. Compute disassembly from the recipe plus the
selected level's cumulative amounts, without summing previous levels.
"""
import argparse
import hashlib
import json
from pathlib import Path

import openpyxl

ROOT = Path(__file__).resolve().parents[2]
STAGE = ROOT / "client/Library/GameCLI/EquipmentSystem/working"
SOURCE = ROOT / "config"
BUYOUT = {76055, 76077, 76078, 76079}


def read(path):
    return json.loads(path.read_bytes())


def sheet(book, name, columns, rows):
    if name in book.sheetnames:
        target = book[name]
        target.delete_rows(1, target.max_row)
    else:
        target = book.create_sheet(name)
    fields = columns.split()
    target.append(fields)
    target.append(fields)
    target.append(["List<int>" if isinstance(v, list) else "string" if isinstance(v, str) else "int"
                   for v in rows[0]])
    keys = set()
    for row in rows:
        assert len(row) == len(fields) and row[0] not in keys, (name, row)
        keys.add(row[0])
        target.append(["{" + ",".join(map(str, v)) + "}" if isinstance(v, list) else v for v in row])


def pairs(values):
    return [x["Id"] for x in values], [x["Num"] for x in values]


def stats(row):
    values = {a["AttributeID"]: a["AttributeValue"] for a in row["Attribute"]}
    assert len(values) == len(row["Attribute"]) and values.keys() <= {4100, 4101, 4107}
    return [values.get(k, 0) for k in (4100, 4101, 4107)]


def generate():
    manifest = read(ROOT / "tools/equipment-system/resources/manifest.json")
    old = read(ROOT / "tools/blacksmith-ui/configuration-source.json")
    for source in manifest["tables"] + old["sources"]:
        assert hashlib.sha256((ROOT / source["path"]).read_bytes()).hexdigest() == source["sha256"], source["path"]
    tables = {Path(src["path"]).stem: read(ROOT / src["path"]) for src in manifest["tables"]}
    paths = {"ui://" + r["package"] + "/" + r["name"]: r["destination"] for r in manifest["images"]}
    language = {r["ID"]: r["SimpleChinese"] for r in read(ROOT / "research/config-study/tables/tblanguage.json")}
    common = openpyxl.load_workbook(SOURCE / "propCommonText.xlsx")
    text = common["CommonText"]
    existing = {key: (alias, value) for alias, key, value in list(text.values)[3:]}
    entries = {}

    def register(key, alias, value):
        value = language.get(value, value)
        assert value and key not in entries, (alias, key)
        if key in existing:
            assert existing[key] == (alias, value), (key, alias, existing[key], value)
        else:
            text.append([alias, key, value])
        entries[key] = value
        return key

    book = openpyxl.load_workbook(SOURCE / "propBlacksmith.xlsx")
    config = tables["tbglobal"][0]
    gates = {x["ID"]["name"]: x["UnlockNeedCondition"] for x in tables["tbfeatureunlock"]}

    def map_id(feature):
        condition, = gates[feature]
        assert condition["Type"]["name"] == "MapId"
        return condition["Value"]

    grades, weights = pairs(config["EquipmentAffixRandomGrade"])
    assert grades == [1, 2, 3] and weights == [500, 50, 20]
    settings = book["BlacksmithSetting"]
    settings["G4"] = 2
    recruit = openpyxl.load_workbook(SOURCE / "propRecruit.xlsx", read_only=True)
    calls = list(recruit["RecruitCallSetting"].values)
    diamond = calls[3][calls[1].index("DiamondID")]
    assert diamond == 70008
    register(4200001, "TEXT_EQUIPMENT_CAPACITY", "库存已满，请先整理装备")
    register(4200002, "TEXT_EQUIPMENT_LOCKED", "装备已锁定，请先解锁")
    register(4200003, "TEXT_EQUIPMENT_MAX_LEVEL", "已达最高强化等级")
    register(4200004, "TEXT_EQUIPMENT_BUYOUT", "是否花费{2}钻石购买{0}×{1}？")
    register(4200005, "TEXT_EQUIPMENT_RECYCLE", "Equipment_Recycle")
    register(4200006, "TEXT_EQUIPMENT_FORGE_TITLE", "Forge_Title")
    register(4200080, "TEXT_FORGE_PROGRESS", "装备打造中")
    register(4200081, "TEXT_FORGE_FINISH", "打造成功")
    register(4200082, "TEXT_FORGE_DISMISS", "点击下方空白区域关闭界面")
    register(4200007, "TEXT_EQUIPMENT_FORGE_INFO", "Forge_Info")
    for column, (name, value) in enumerate([
        ("MaximumItemCount", config["MaximumItemCount"]),
        ("EquipmentSoldInvalidTime", config["EquipmentSoldInvalidTime"]),
        ("EnhanceMapID", map_id("Enhance")), ("AuctionMapID", map_id("EquipmentAuction")),
        ("GradeWeights", "{" + ",".join(map(str, weights)) + "}"), ("DiamondID", diamond)], 12):
        for index, cell in enumerate([name, name, "List<int>" if name == "GradeWeights" else "int", value], 1):
            settings.cell(index, column, cell)
    shops = []
    papers = {}
    normal = {}
    buildings = config["EquipBuildingMap"]
    for row in tables["tbbuilding"]:
        if row["ID"] in buildings.values():
            base = row["BaseEffect"]
            assert buildings[base["EquipmentType"]["name"]] == row["ID"]
            shops.append([row["ID"], base["EquipmentType"]["value"], base["TierFormula"]])
            for key in base["TierFormula"]:
                assert key not in papers
                papers[key] = row["ID"]
    sheet(book, "BlacksmithShop", "ID Slot TierFormula", shops)
    formula = {}
    for row in sorted(tables["tbbuildinglevel"], key=lambda x: x["Level"]):
        building = row["ID"] // 1000
        if building in buildings.values():
            formula[row["ID"]] = row["Effect"]["NormalFormula"]
            for key in formula[row["ID"]]:
                normal.setdefault(key, (building, row["Level"]))
                assert normal[key][0] == building
    assert len(papers) == 70 and len(normal) == 126 and not normal.keys() & papers.keys()
    levels = []
    initial = {}
    materials = set()
    for row in tables["tbequipmentenhancelevel"]:
        assert row["ID"] == row["EquipmentId"] * 100 + row["Level"]
        if row["Level"] == 0:
            initial[row["EquipmentId"]] = stats(row)
        needs = pairs(row["UpgradeNeed"])
        materials.update(needs[0])
        levels.append([row["ID"], row["EquipmentId"], row["Level"], *stats(row),
                       *needs, *pairs(row["EquipmentDisassembly"])])
    sheet(book, "BlacksmithEnhance", "ID RecipeID Level Attack Health Armor NeedItems NeedAmounts ReturnItems ReturnAmounts", levels)
    items = {r["Id"]: r for r in tables["tbitem"]}
    recipes, costs = [], []
    for row in tables["tbheroequip"]:
        key = row["ID"]
        building = buildings[row["EquipmentType"]["name"]]
        paper = row["ShowType"]["name"] == "Paper"
        assert (papers[key] if paper else normal[key][0]) == building
        name_id = register(600000 + key, f"TEXT_FORGE_RECIPE_{key}", row["EquipmentName"])
        desc_id = register(2000000 + key, f"TEXT_FORGE_DESC_{key}", row["EquipmentDescription"])
        grade = row["Quality"]["value"]
        recipes.append([key, 0 if paper else normal[key][1], name_id, row["Trade"]["value"], row["Price"],
                        paths[row["Icon"]], row["EquipmentType"]["value"], *initial[key], grade, row["Tier"],
                        row["Star"], paths[f"ui://Common/common_bg_{21+grade}"], building, key if paper else 0,
                        row["AuctionPrice"], row["InitLib"], *pairs(row["UpgradeLib"]),
                        *pairs(row["EquipmentDisassembly"]), paths[items[key]["Icon"]], desc_id])
        for index, cost in enumerate(row["FormulaCost"], 1):
            costs.append([key * 10 + index, key, cost["Id"], cost["Num"]])
            materials.add(cost["Id"])
    assert len(recipes) == len(initial) == 196 and len(levels) == 259
    sheet(book, "BlacksmithRecipe", "ID Level NameTextID Trade Price IconPath Slot Attack Health Armor Quality Tier Stars "
          "QualityFramePath BuildingID PaperID AuctionPrice InitLib UpgradeLevels UpgradeLib ReturnItems ReturnAmounts "
          "PaperIconPath DescriptionTextID", recipes)
    sheet(book, "BlacksmithCost", "ID RecipeID ItemID Amount", costs)
    assert len(materials) == 107 and materials == set(manifest["costItemIds"])
    material_rows = []
    shared = next(s for s in old["sheets"] if s["name"] == "BlacksmithMaterial")
    shared_icons = {key: path for key, _, path in shared["rows"]}
    for key in sorted(materials):
        item = items[key]
        name_id = register(800000 + key, f"TEXT_FORGE_MATERIAL_{key}", item["Name"])
        jumps = item["Jump"]
        jump_names = [register(3000000 + key * 10 + i, f"TEXT_FORGE_JUMP_{key}_{i}", j["Desc"])
                      for i, j in enumerate(jumps)]
        full_icon = paths[item["Icon"]]
        material_rows.append([key, name_id, shared_icons.get(key, full_icon), item["BuyoutPrice"] if key in BUYOUT else 0,
                              [j["Id"] for j in jumps], jump_names, full_icon])
    assert {r[0]: r[3] for r in material_rows if r[3]} == dict.fromkeys(BUYOUT, 100)
    sheet(book, "BlacksmithMaterial", "ID NameTextID IconPath BuyoutPrice JumpIDs JumpTextIDs FullIconPath", material_rows)
    libs = tables["tbequipmentaffixlib"]
    packs = tables["tbequipmentaffixpack"]
    active_libs = {lib for recipe in tables["tbheroequip"]
                   for lib in recipe["InitLib"] + [slot["Num"] for slot in recipe["UpgradeLib"]]}
    active_rows = [r for r in libs if r["Lib"] in active_libs]
    active_packs = {r["PackId"] for r in active_rows}
    assert (len(active_libs), len(active_rows), len(active_packs)) == (21, 525, 370)
    assert active_packs == {r["Pack"] for r in packs}
    assert all(r["Weight"] > 0 for r in libs + packs)
    # Five source packs contain two equally weighted copies of each grade.
    # Preserve both IDs for rolls and verify that grade lookup is unambiguous.
    grades_by_pack = {}
    for row in packs:
        grades = grades_by_pack.setdefault(row["Pack"], {})
        value = row["AttributeId"], row["AttributeValue"], row["Weight"]
        assert grades.setdefault(row["UpgradeNeed"], value) == value
    assert all(set(grades) == set(range(8)) for grades in grades_by_pack.values())
    sheet(book, "BlacksmithAffixLib", "ID Lib PackID Weight",
          [[r["ID"], r["Lib"], r["PackId"], r["Weight"]] for r in libs])
    sheet(book, "BlacksmithAffixPack", "ID Pack AttributeID Weight UpgradeNeed AttributeValue",
          [[r["ID"], r["Pack"], r["AttributeId"], r["Weight"], r["UpgradeNeed"], r["AttributeValue"]] for r in packs])
    attr = {a["ID"]: a["AttributeType"]["value"] for a in tables["tbattribute"]}
    total = {a["ID"]["value"]: a for a in tables["tbtotalattribute"]}
    attr_rows = []
    for key in sorted({r["AttributeId"] for r in packs}):
        data = total[attr[key]]
        assert data["DataType"]["name"] in ("Percent", "Absolute")
        attr_rows.append([key, attr[key], int(data["DataType"]["name"] == "Percent"),
                          register(4000000 + key, f"TEXT_FORGE_ATTR_{key}", data["Name"]),
                          register(4100000 + key, f"TEXT_FORGE_ATTR_DESC_{key}", data["Desc"]),
                          data["Addition"]["value"]])
    assert (len(libs), len(packs), len(attr_rows)) == (1125, 3000, 42)
    sheet(book, "BlacksmithAttribute", "ID TypeID Percent NameTextID DescriptionTextID AdditionTypeID", attr_rows)
    for key, name, content in [
        (4200010, "ENHANCE", "强化"),
        (4200011, "UNLOCK_LEVEL", "强化等级{0}解锁"),
        (4200012, "MAX", "满级"),
        (4200013, "MAX_DESC", "装备已满级"),
        (4200014, "NO_TARGET", "无装备可强化"),
        (4200015, "LOCKED_AREA", "强化功能未解锁"),
        (4200016, "SHORT", "{0}不足！"),
        (4200017, "ATTRIBUTES", "装备属性"),
        (4200018, "EMPTY", "无装备"),
        (4200019, "REQUIREMENT", "橙色装备60级解锁强化"),
        (4200020, "MATERIALS", "强化材料"),
        (4200021, "TITLE", "装备强化"),
        (4200022, "LEVEL", "强化等级"),
        (4200023, "MAX_BUTTON", "已满级"),
    ]:
        register(key, "TEXT_FORGE_" + name, content)
    for i, (name, content) in enumerate([
        ("TITLE", "待售装备"), ("EMPTY", "暂无装备拍卖"), ("TIME", "剩余时间：{0}"),
        ("EXPIRED", "已过期"), ("LOCKED", "解锁地区{0}后开放"), ("NO_AFFIX", "无特殊词条"),
        ("HOURS", "{0}小时"), ("MINUTES", "{0}分钟"), ("SECONDS", "{0}秒"),
        ("TOO_LATE", "已过装备购买时效，无法购买"),
    ]):
        register(4200030 + i, "TEXT_AUCTION_" + name, content)
    for i, (name, content) in enumerate([
        ("LOCK", "锁定"), ("UNLOCK", "解锁"), ("DISASSEMBLE", "分解"), ("BATCH", "批量分解"),
        ("STORAGE", "库存：{0}/{1}"), ("SIMPLE", "简略"), ("DETAIL", "详细"), ("RECOMMEND", "推荐"),
        ("PAPER", "图纸"), ("ALL", "全部"), ("SHORTAGE", "购买缺少的材料"), ("PRICE", "合计：{0}钻石"),
        ("ARMOR", "Armor"), ("WEAPON", "Weapon"), ("RING", "Ring"),
        ("QUALITY1", "Quality1"), ("QUALITY2", "Quality2"), ("QUALITY3", "Quality3"),
        ("QUALITY4", "Quality4"), ("QUALITY5", "Quality5"),
    ]):
        register(4200040 + i, "TEXT_GEAR_" + name, content)
    for i, (name, content) in enumerate([
        ("TITLE", "装备交易"), ("EMPTY", "没有可供更换的装备"), ("GO", "前往打造"),
        ("NONE", "无装备"), ("SELECT", "未选择"), ("AFFIX", "词条详情"), ("PICKUP", "正在取货"),
        ("JOB", "英雄职业"), ("JOB1", "盾战: 使用大剑作为武器"), ("JOB2", "盗贼: 使用匕首作为武器"),
        ("JOB3", "猎人: 使用弓箭作为武器"), ("JOB4", "法师: 使用法杖作为武器"), ("JOB5", "牧师: 使用魔导书作为武器"),
        ("TRADE", "交易"), ("WRONG", "职业不符"),
        ("RESTOCK", "需要补货"), ("GATHER", "英雄正在集结，无法交易"),
        ("POWER", "战力:{0}"), ("GOLD", "财产:{0}"), ("RANDOM", "随机词条"),
    ]):
        register(4200100 + i, "TEXT_FORGE_DEAL_" + name, content)
    heroes = book["BlacksmithHero"]
    frame = list(heroes.values)[1].index("HeadFramePath")
    for row in list(heroes.rows)[3:]:
        if Path(row[frame].value).stem == "common_bg_4_2":
            row[frame].value = paths["ui://Common/common_bg_4_2"]
    return book, common, entries, formula, old


def verify(output, book, entries, formula, old):
    def exported(name):
        return read(output / "json" / f"{name}Config.bytes")["data"]

    counts = {}
    for source in book:
        data = exported(source.title)
        counts[source.title] = len(data)
        rows = list(source.values)
        assert len(data) == len(rows) - 3, source.title
        for row in rows[3:]:
            for field, kind, value in zip(rows[1], rows[2], row):
                actual = data[str(row[0])][field]
                if kind == "List<int>":
                    value = json.loads("[" + value[1:-1] + "]")
                elif kind == "string" and value is None:
                    value = ""
                assert actual == value, (source.title, row[0], field, value, actual)
    levels = exported("HomeBuildingLevel")
    for key, values in formula.items():
        assert levels[str(key)]["NormalFormula"] == values, key
    for prior in old["sheets"]:
        rows = exported(prior["name"])
        for row in prior["rows"]:
            for column, value in zip(prior["columns"], row):
                # The full asset manifest restores the uncropped icon canvas.
                actual = rows[str(row[0])][column[0]]
                if (prior["name"], column[0]) == ("BlacksmithHero", "HeadFramePath"):
                    assert Path(value).name == Path(actual).name and (ROOT / "client" / actual).is_file()
                elif (prior["name"], column[0]) == ("BlacksmithRecipe", "IconPath"):
                    assert Path(actual).stem.split("_")[:2] == Path(value).stem.split("_")
                else:
                    assert actual == value, (prior["name"], row[0], column)
    localized = exported("CommonText")
    language = exported("Language")
    for key, alias, value in old["languages"]:
        assert entries.setdefault(key, value) == value, alias
    for key, value in entries.items():
        context = localized[str(key)]["Context"]
        assert (language[context] if context.isdecimal() else context) == value, (key, value, context)
    print(json.dumps({"equipmentRows": counts, "localized": len(entries), "buildingLevels": len(formula)}))


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("--verify", type=Path, help="Check the e2cs output directory without writing workbooks.")
    args = parser.parse_args()
    workbook, common_text, languages, formulas, legacy = generate()
    if args.verify:
        verify(args.verify, workbook, languages, formulas, legacy)
    else:
        STAGE.mkdir(parents=True, exist_ok=True)
        workbook.save(STAGE / "propBlacksmith.xlsx")
        common_text.save(STAGE / "propCommonText.xlsx")
        print(STAGE, {s.title: s.max_row - 3 for s in workbook}, len(languages))
