"""Rebuild the MW-082 read-only audit from local reference, source and exported tables."""
from collections import Counter, defaultdict
from functools import lru_cache
from pathlib import Path
import csv
import hashlib
import json
import re
import openpyxl

if not __debug__:
    raise RuntimeError("Assertions are required")
OUT = Path(__file__).resolve().parent
BASE = OUT.parents[2]
ORIGINAL = "research/code-study/managed/decompiled/HotUpdate/Zombie/"
SYSTEM = "client/Assets/Scripts/Systems/"
inputs = {}


def read(path):
    data = (BASE / path).read_bytes()
    inputs[path] = hashlib.sha256(data).hexdigest()
    return data


@lru_cache(None)
def tb(name):
    return json.loads(read(f"research/config-study/tables/tb{name}.json"))


@lru_cache(None)
def cfg(name):
    rows = json.loads(read(f"client/Assets/Data/Jsons/Excels/{name}Config.bytes"))["data"]
    return {int(key): value for key, value in rows.items()}


def records(name):
    return csv.DictReader(read(f"tools/{name}.csv").decode("utf-8-sig").splitlines(True))


def emit(name, rows):
    with (OUT / (name + ".csv")).open("w", encoding="utf-8-sig", newline="") as stream:
        writer = csv.DictWriter(stream, list(rows[0]), lineterminator="\n")
        writer.writeheader()
        writer.writerows(rows)


def join(values):
    return "|".join(map(str, values))


def ranges(values):
    blocks = []
    for value in sorted(values):
        if blocks and blocks[-1][1] + 1 == value:
            blocks[-1][1] = value
        else:
            blocks.append([value, value])
    assert sum(hi - lo + 1 for lo, hi in blocks) == len(values)
    return join(str(lo) if lo == hi else f"{lo}..{hi}" for lo, hi in blocks)


def amounts(values):
    return [(v["Id"], v["Num"]) for v in values]


def excel_pairs(values):
    return ",".join("{%s,%s}" % pair for pair in values)


def excel_list(values):
    return "{" + ",".join(map(str, values)) + "}"


def index_sheet(name):
    rows = list(book[name].values)
    data = {}
    for number, values in enumerate(rows[3:], 4):
        if values[0] is not None:
            assert values[0] not in data
            data[values[0]] = dict(zip(rows[1], values), line=number)
    return data


def anchor(prefix, spec):
    filename, marker = spec.split(":", 1)
    lines = read(prefix + filename + ".cs").decode("utf-8-sig").splitlines()
    number = next((n for n, text in enumerate(lines, 1) if marker in text), None)
    assert number, spec
    return f"{filename}.cs#{number} {marker}"


routes = {}
for row in records("joint4282/matrix/routes"):
    key = row.pop("ids")
    row["original"] = anchor(ORIGINAL, row["original"])
    row["client"] = anchor(SYSTEM, row["client"])
    for path in row["proof"].split("|"):
        read("tools/" + path.split("#")[0])
    for item in map(int, key.split()):
        assert item not in routes
        routes[item] = row

original = {v["TaskID"]: v for v in tb("task")}
items = {v["Id"]: v for v in tb("item")}
bookpath = "config/propTask.xlsx"
read(bookpath)
book = openpyxl.load_workbook(BASE / bookpath, read_only=True, data_only=True)
sheet = index_sheet("Task")
chapter_sheet = index_sheet("TaskChapter")
display_sheet = index_sheet("TaskRewardDisplay")
auto = cfg("TaskSetting")[1]["AutoUseItemIDs"]
assert index_sheet("TaskSetting")[1]["AutoUseItemIDs"] == excel_list(auto)
book.close()
evidence = {}
for r in records("continuous-01-14/results/delivery-96"):
    evidence[int(r["任务"])] = "自然段：" + join([r["自然状态"],r["自然奖励回执"],r["自然依据"]])\
        + ("；辅助段：" + join([r["辅助首见"],r["辅助奖励实差"]]) if r["辅助首见"] else "")
for r in records("mainline-chapters-15-26/matrix/MW055-summary10"):
    evidence[int(r["任务"])] = join(list(r.values())[3:])
for r in records("mainline-chapters-27-40/evidence/delivery"):
    evidence[int(r["task"])] = join(r[f] for f in ("receiptStatus","case","run","pending","claimed","reward"))
for r in records("mainline-chapters-41-113/tasks-418"):
    evidence[int(r["task_id"])] = "机制证据，非逐项实领|" + r["evidence"]
evidence[60974] += "；MW054/20261214-105718-late 243实领20，262实扣15"
for k in (63826,64215,64220):
    evidence[k] = "历史分段实领，人工前置范围见 mainline-chapters-41-113/DELIVERY.md#" + str(k)
assert len(evidence) == 747

tasks, grants = [], []
totals, active = Counter(), Counter()
origins = defaultdict(list)
visited = set()
assert len(tb("chaptertask")) == len(cfg("TaskChapter")) == 114
for chapter in tb("chaptertask"):
    n = chapter["ID"]
    target = cfg("TaskChapter")[n]
    assert chapter_sheet[n]["TaskIDs"] == excel_list(target["TaskIDs"])
    assert chapter["TaskId"] == target["TaskIDs"]
    assert chapter_sheet[n]["NextChapterID"] == target["NextChapterID"] == (n + 1 if n < 113 else 0)
    for pos, number in enumerate(chapter["TaskId"], 1):
        assert number not in visited
        visited.add(number)
        ref, local, xls = original[number], cfg("Task")[number], sheet[number]
        params = ref["FinishConditionValues"]
        assert ref["FinishConditionType"]["value"] == xls["SourceConditionType"] == local["SourceConditionType"]
        assert all(params.get(k, 0) == local[k] == xls[k] for k in ("Param1", "Param2", "Param3"))
        assert amounts(params.get("List", [])) == amounts(local["ConditionItems"])
        assert excel_pairs(amounts(local["ConditionItems"])) == (xls["ConditionItems"] or "")
        assert ref["FinishValue"] == local["FinishValue"] == xls["FinishValue"]
        assert ref["QuestValue"] == local["QuestValue"] == xls["QuestValue"]
        assert amounts(ref["Reward"]) == amounts(local["Rewards"])
        assert excel_pairs(amounts(ref["Reward"])) == (xls["Rewards"] or "")
        assert xls["GuideID"] == local["GuideID"]
        assert ref["JumpType"] == local["GuideID"] or (number, ref["JumpType"], local["GuideID"]) == (62202,1026001,1031001)
        common = dict(chapter=n, position=pos, task=number, xlsx=xls["line"],
                      condition=ref["FinishConditionType"]["name"], target=ref["FinishValue"],
                      args=json.dumps(params,ensure_ascii=False,separators=(",",":")),
                      receive="自动" if number in (60003,60004,60112,60113,60114,60218) else "手领",
                      history=evidence[number] if n < 114 else "配置保留，未派发")
        tasks.append(dict(**common, originalGuide=ref["JumpType"], guide=local["GuideID"],
                          reward=xls["Rewards"], questValue=ref["QuestValue"]))
        for slot, (item, qty) in enumerate(amounts(ref["Reward"]), 1):
            assert item in routes and qty > 0, (number, item)
            info = items[item]
            assert info["AutoUse"] == (item in auto)
            display = cfg("TaskRewardDisplay")[item]
            assert all(display_sheet[item][k] == v for k, v in display.items()), item
            for field in ("IconPath", "QualityFramePath"):
                read("client/" + display[field])
                read("client/" + display[field] + ".meta")
            totals[item] += qty
            if n < 114:
                active[item] += qty
            origins[item].append(f"{number}×{qty}")
            grants.append(dict(**common, slot=slot, item=item, amount=qty, autoUse=info["AutoUse"],
                               effect=info["UseEffect"]["$type"].split(".")[-1], icon=display["IconPath"],
                               storage=routes[item]["storage"], action=routes[item]["action"],
                               consumer=routes[item]["client"], proof=routes[item]["proof"]))

assert len(visited) == 754 and sum(t["chapter"] < 114 for t in tasks) == 747
assert set(totals) == set(routes) - {70005,70044,70049,70070,83035}
assert {k for k in totals if k in auto} == {30138,610102,620102,630102}
assert {k: totals[k] for k in (76024,190003,190004,30138,31127)} == {76024:24,190003:50,190004:21,30138:1,31127:20}

# Compare each source recipe, not just its appearance in a price field.
costs = defaultdict(list)
for entry in cfg("BlacksmithCost").values():
    costs[entry["RecipeID"]].append((entry["ItemID"], entry["Amount"]))
assert len(costs) == len(tb("heroequip")) == len(cfg("BlacksmithRecipe")) == 196
assert len(cfg("BlacksmithCost")) == 616
papers = []
for row in tb("heroequip"):
    k = row["ID"]
    recipe = cfg("BlacksmithRecipe")[k]
    assert amounts(row["FormulaCost"]) == costs[k], k
    assert all(item != 76024 for item, _ in costs[k])
    if k in totals:
        assert row["ShowType"]["name"] == "Paper" and recipe["PaperID"] == k
        assert recipe["PaperIconPath"] == cfg("TaskRewardDisplay")[k]["IconPath"]
        papers.append(dict(item=k, source=join(origins[k]), costs=excel_pairs(costs[k]), paper=1,
                           shop=recipe["BuildingID"], slot=recipe["Slot"], sellingPrice=recipe["Price"]))
assert {r["item"] for r in papers} == {210301,210311,210321,310411}

assert not items[76024]["ShowAble"] and not items[76024]["UseAble"]
assert amounts(items[76024]["Decompose"]) == [(70001,100)]
hits = []
for file in sorted((BASE/"research/config-study/tables").glob("tb*.json")):
    if re.search(rb"\b76024\b", file.read_bytes()):
        hits.append(file.stem)
        read(file.relative_to(BASE).as_posix())
assert hits == ["tbitem","tbmonster","tbtask"], hits
assert not any(x["Decompose"] and x["ShowAble"] for x in tb("item"))
assert read(ORIGINAL+"ItemProxy.cs").count(b"item.Num > 0 && item.Cfg.ShowAble") == 2
assert sum(v["Num"] for k,t in original.items() if k not in visited
           for v in t["Reward"] if v["Id"] == 76024) == 8
for name in ("crafting", "reliclevelup", "relicstarup", "relicmaterialconvert", "heroequip", "equipmentenhancelevel"):
    assert not re.search(r"\b76024\b", json.dumps(tb(name)))
for spec in ("UIBackPackView:obj2.operate = true","UICommonItemBubble:operate && cfg.Decompose.Count > 0",
             "UIItemDecomposeView:RequestDecomposeItem(","ItemProxy:void RequestDecomposeItem(",
             "UICommonItem:needNum, operate","UICraftItemView:operate: true","UIRelicDetailView:operate: true"):
    anchor(ORIGINAL,spec)
assert items[30138]["UseEffect"]["HeroId"] == 138 and items[31127]["UseEffect"]["HeroId"] == 127
assert cfg("RecruitResult")[138]["AutoUseItemID"] == 30138
for hero in (127,138):
    source = next(x for x in tb("hero") if x["ID"] == hero)
    for field in ("ChipID","TranslateChip","UnlockChip","InitStar","StarGroup"):
        assert source[field] == cfg("HeroGrowth")[hero][field], field
assert cfg("HeroGrowth")[127]["ChipID"] == 31127 and cfg("HeroGrowth")[127]["UnlockChip"] == 10
assert cfg("HeroStar")[2001]["CostValue"] == 15
assert (cfg("RecruitResult")[138]["ChipID"],cfg("RecruitResult")[138]["DuplicateFragments"]) == (31138,10)
assert len(tb("herolevel")) == len(cfg("HeroLevel")) == 3420
for row in tb("herolevel"):
    level = cfg("HeroLevel")[row["ID"]]
    assert row["CostID"] == level["CostID"] == 70005 and row["CostValue"] == level["CostValue"]
assert cfg("HeroLevel")[129001]["CostValue"] == 800
assert cfg("HeroGrowthSetting")[1]["ZeroMonsterExperience"] == 60

g = tb("global")[0]
assert (g["StatuePartUp"],g["TotemDecomposReward"],g["StatuePromotionUp"]) == (70043,70043,70044)
assert len(tb("totem")) == len(cfg("Totem")) == 1600
for row in tb("totem"):
    seal = cfg("Totem")[row["ID"]]
    assert amounts(row["Disassembly"]) == [(seal["DisassemblyItemID"],seal["DisassemblyAmount"])]
    assert amounts([row["PromotionCost"]]) == [(seal["PromotionItemID"],seal["PromotionAmount"])]
    assert (seal["DisassemblyItemID"],seal["PromotionItemID"]) == (70043,70044)
assert len(tb("statuepart")) == len(cfg("StatuePart")) == 2000
for row in tb("statuepart"):
    part = cfg("StatuePart")[row["ID"]]
    assert amounts(row["Cost"]) == [(part["CostItemID"],part["CostAmount"])] and part["CostItemID"] == 70043
for item, definition in ((610102,10102),(620102,20102),(630102,30102)):
    effect = items[item]["UseEffect"]
    exported = cfg("TowerItem")[item]
    assert effect["DefId"] == exported["DefID"] == definition and cfg("Totem")[definition]["ItemID"] == item
    assert exported["AutoUse"] == effect["Num"] == exported["Amount"] == 1

tasks44 = {k:qty for k,t in original.items() for i,qty in amounts(t["Reward"]) if i == 70044}
assert tasks44 == {k:(500 if k < 90314 else 1000) for k in range(90311,90317)}
activities = {x["ID"]: {k for day in x["TaskField"].values() for k in day["List"]}
              for x in tb("taskorientedactivity")}
assert {k for k,v in activities.items() if v.intersection(tasks44)} == {20,21}
assert all(not set(r["TaskIDs"]).intersection(tasks44) for r in cfg("GrowthTrialTask").values())
boxes = {x["ID"]:qty for x in tb("turfwarpersonbox") for i,qty in amounts(x["Reward"]) if i == 70044}
assert len(boxes) == 10
assert [(x["ID"],x["Effect"]["PrivilegeCardId"],q) for x in tb("pay")
        for i,q in amounts(x["Reward"]) if i==83035] == [(3105,8,2)]
assert [(x["ID"],x["Day"],q) for x in tb("privilegecard")
        for i,q in amounts(x["DailyReward"]) if i==83035] == [(8,7,2)]
potion = tb("manorglobal")[0]["FatigueItem"]
land = cfg("ManorGlobal")[1]
assert (potion["ItemID"],potion["Cost"],potion["Add"]) == (83035,1,5)
assert (land["FatigueItemID"],land["FatigueCost"],land["FatigueAdd"]) == (83035,1,5)
assert cfg("DailySetting")[1]["OffsetHours"] == 8
market, quota = cfg("ShopSetting")[60019], g["MaterialShopFreeRefresh"]
assert (quota["ItemID"],quota["Limit"],quota["RefreshNum"],quota["RefreshTime"]) == (70049,1,1,86400)
assert (market["RefreshItemID"],market["RefreshLimit"],market["RefreshSeconds"]) == (70049,1,86400)
assert market["RefreshHours"] == [0,8,16] and not g["MaterialShopDiamondRefresh"]
realm = cfg("MysticRealmGlobal")[1]
assert realm["ApItemId"] == 70070
for k in ("InitAp","CostAp","DailyExploreLimit"):
    assert realm[k] == g["MysticRealm"+k]
assert (realm["InitAp"],realm["CostAp"],realm["DailyExploreLimit"]) == (300,3,2)
assert len(tb("reliclevelup")) == len(cfg("RelicLevel")) == 1426
for row in tb("reliclevelup"):
    level = cfg("RelicLevel")[row["ID"]]
    assert amounts(row["LevelUpConsumption"]) == list(zip(level["CostIDs"], level["CostAmounts"], strict=True))
assert all((row["TicketID"],row["Price"]) == (190004,1) for row in cfg("RelicPool").values())
assert cfg("RelicCraft")[190002]["CostIDs"] == [70001,190003]
assert cfg("RelicCraft")[190002]["CostAmounts"] == [100,5]

# Direction is deliberately explicit. Numeric matches outside these fields are not receipts.
fields = {
    "ArenaSetting": ("VictoryItemIDs DefeatItemIDs", "TicketItemID RefreshItemID CostItemID"),
    "ArenaHistoryReward": ("ItemIDs",""), "ArenaRankReward": ("ItemIDs",""),
    "ArenaShop": ("ItemID","PriceItemID"), "BlacksmithCost": ("","ItemID"),
    "BlacksmithEnhance": ("ReturnItems","NeedItems"), "BlacksmithRecipe": ("ReturnItems","PaperID"),
    "DailyStage": ("","ItemID"), "ExploreArea": ("RewardItemIDs",""),
    "ExploreDispatchEvent": ("RewardItemID",""), "ExploreHornSetting": ("ItemID","CostItemID"),
    "ExploreLevel": ("RewardItemIDs","CostItemID"),
    "ExploreRandomEvent": ("RewardItemIDs MaterialItemIDs","CostItemID"), "ExploreSearch": ("","TicketID"),
    "FightRule": ("RewardItemID ExtraRewardItemID RewardItemIDs",""), "HeroLevel": ("","CostID"),
    "HomeBuildingCost": ("","ItemID"), "HomeBuildingGoods": ("ProductID","MaterialID"),
    "HomeSettlement": ("","CostItemID"), "IdleProduction": ("ItemID",""),
    "ManorAura": ("","NeedItemIDs"), "ManorCampaign": ("RewardItemIDs",""),
    "ManorGlobal": ("","RefreshItem WokerExpItem BuyItemIDs FatigueItemID"),
    "ManorLevel": ("","NeedItemIDs NeedItem2ID"), "ManorResource": ("DropItemIDs",""),
    "ManorWorker": ("RewardItemID",""), "MysticRealmGlobal": ("","ApItemId TicketId"),
    "MysticRealmResource": ("ItemIds EmptyItemId",""), "RecruitCallSetting": ("","CostItemID DiamondID"),
    "RecruitStep": ("","CostItemID"), "ShopGoods": ("ItemID","CurrencyID CurrencyIDs"),
    "ShopSetting": ("","RefreshItemID"), "StatuePart": ("","CostItemID"),
    "Totem": ("DisassemblyItemID","PromotionItemID"), "TowerFloor": ("FirstItemIDs DropItemIDs",""),
    "TowerSetting": ("","KeyItemID CostItemID"), "RelicPool": ("MaterialIDs","TicketID"),
    "RelicCraft": ("ID","CostIDs"), "RelicLevel": ("RefundIDs","CostIDs"), "RelicSetting": ("","ResetItem"),
    "RecruitResult": ("ChipID","AutoUseItemID"), "HeroGrowth": ("","ChipID"), "TowerItem": ("","ID")
}
links = defaultdict(list)
for table, groups in fields.items():
    for key, row in cfg(table).items():
        for direction, group in zip(("output","input"),groups):
            for field in group.split():
                val = row[field]
                for i in set(val if isinstance(val,list) else [val]):
                    if i in routes and (table != "TowerItem" or row["DefID"] > 0):
                        links[(i,direction,table+"."+field)].append(key)
assert not any(k[0] == 76024 for k in links)
assert all(any(k[:2] == (i,"input") for k in links) for i in routes if i != 76024)
catalog = []
for i, route in sorted(routes.items()):
    obj = items[i]
    catalog.append(dict(item=i, name=obj["Name"], qty113=active[i], qty114=totals[i]-active[i], total=totals[i],
                        grantCount=len(origins[i]), autoUse=obj["AutoUse"], showAble=obj["ShowAble"],
                        effect=obj["UseEffect"]["$type"].split(".")[-1], **route,
                        sources=join(sorted(k[2] for k in links if k[:2]==(i,"output"))),
                        costs=join(sorted(k[2] for k in links if k[:2]==(i,"input"))),
                        desc=obj["Desc"], grants=join(origins[i])))
activations = [r["AutoUseItemID"] for r in cfg("RecruitResult").values() if r["AutoUseItemID"] > 0]
assert len(set(activations)) == len(activations) and set(totals).intersection(activations) == {30138}
for spec in ("Home/HomeVillageEntity:RecruitEntity.TryGetActivation(reward.Id",
             "Home/Scene/HomeRewardView:RecruitEntity.TryGetActivation(reward.Id",
             "Home/HomeVillageEntity:next.GiveTotems(seal","Task/TaskEntity:receiver.Grant(configuration)",
             "Task/TaskCollectionEntity:village.HasTaskReceipt","Hero/HeroProgress:GrantExperience(",
             "Home/HomeVillageEntity.MysticRealm:ap = global.InitAp","Home/HomeVillageEntity.MysticBattle:run.ap -= cost",
             "Home/HomeVillageEntity.Manor:land.fatigue = 0","Shop/ShopEntity:settings.RefreshItemID"):
    anchor(SYSTEM,spec)
assert all(t["questValue"] == 0 for t in tasks)
emit("tasks",tasks)
emit("grants",grants)
emit("consumers",catalog)
emit("papers",papers)
emit("links",[dict(item=i,direction=d,field=f,count=len(keys),ids=ranges(keys))
              for (i,d,f), keys in sorted(links.items())])
emit("inputs",[dict(path=path,sha256=h) for path,h in sorted(inputs.items())])
print("tasks",len(tasks),"empty",sum(not t["reward"] for t in tasks),"entries",len(grants),
      "types",len(totals),"auto",sum(t["autoUse"] for t in grants),"links",len(links),"sources",len(inputs))
print("unreleased",totals-active,"boxes",boxes)

