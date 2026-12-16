"""Project the original statue sources and check the official e2cs output."""
import argparse
import json
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
sys.path.insert(0, str(ROOT / "tools/tower-system/config"))
from tower import source, require, keyed, icon, attributes, rewards

SYSTEM = dict(ID=10021, NumID=10021, ClassType="StatueSystem", InstallOnStartup=0, Active=1)
CHAPTER = [61501, 61502, 61506, 61507, 61505]
LABELS = {
    "LEVEL": "{0}级", "TIER": "{0}阶", "FULL": "已满级", "LACK": "材料不足",
    "EMPTY": "暂无可强化部位", "SELECT": "请先选择圣印", "FAILED": "操作未完成",
    "PLUS": "+{0}", "PROGRESS": "{0}/{1}", "GAIN": "{0} +{1}", "LEVEL_UP": "Lv.{0} → Lv.{1}",
    "UPPER": "已达最高品质",
    "CURRENT": "当前: {0}级", "NEXT": "下一级: {0}级", "CHOSEN": "已选择：{0}/100",
    "STAT": "[强化]{0}", "LIMIT": "选择的圣印数量达到最大", "BLANK": "暂无圣印",
}


def shared():
    features = []
    texts = [dict(ID="TEXT_STATUE_" + key, NumID=18512000 + pos, Context=value)
             for pos, (key, value) in enumerate(LABELS.items(), 1)]
    for feature in source("featureunlock"):
        key = feature["ID"]["value"]
        if key not in (1020, 1021):
            continue
        gate, = feature["UnlockNeedCondition"]
        require(feature["ShowPopup"] and gate["Type"]["name"] == "ChapterTask" and gate["Value"] == 61507, key)
        texts.append(dict(ID="TEXT_STATUE_FEATURE_" + feature["ID"]["name"].upper(),
                          NumID=17000000 + key, Context=feature["Name"]))
        features.append(dict(ID=key, RequiredTaskID=gate["Value"], NameTextID=texts[-1]["NumID"],
                             IconPath="Assets/Data/Widgets/Home/Unlock/" + feature["Icon"].split("/")[-1] + ".png"))
    require(len(features) == 2 and keyed(source("chaptertask"))[15]["TaskId"] == CHAPTER, "feature and chapter")
    return dict(HomeFeature=features, CommonText=texts, FunctionSystem=[SYSTEM])


def tables():
    g, = source("global")
    items = keyed(source("item"), "Id")
    language = {r["ID"]: r["SimpleChinese"] for r in source("language")}
    # Reuse the complete production projection; no second catalogue.
    seals, _, materials = rewards(items, language, [], dict(KeyItemID=g["StatuePartUp"], CostItemID=g["StatuePromotionUp"],
                                                   PreviewItemIDs=[]))
    indexed = keyed(seals)
    coverage = {(r["Part"], r["Tier"], r["Quality"]): r for r in seals}
    require(coverage.keys() == {(p, t, q) for p in range(1, 6) for t in range(1, 21) for q in range(16)}, "seal keys")
    bases = {}
    for r in seals:
        require(r["MaxQuality"] == 15 and r["Slot"] == 5 and r["PromotionAmount"] > 0 and
                r["DisassemblyAmount"] > 0 and r["PromotionItemID"] == g["StatuePromotionUp"] and
                r["DisassemblyItemID"] == g["TotemDecomposReward"], "materials", r["ID"])
        if r["Quality"] < r["MaxQuality"]:
            nxt = indexed[r["NextID"]]
            require(nxt["Part"] == r["Part"] and nxt["Tier"] == r["Tier"] and
                    nxt["Quality"] == r["Quality"] + 1, "next seal", r["ID"])
        else:
            require(not r["NextID"], "quality cap", r["ID"])
        if r["Quality"] == 0:
            for key, value in zip(r["AttributeIDs"], r["AttributeValues"], strict=True):
                require((key, r["Tier"]) not in bases, "duplicate base", key)
                bases[key, r["Tier"]] = value

    types = keyed(source("attribute"))
    totals = {r["ID"]["value"]: r for r in source("totalattribute")}
    attrs = []
    for key in sorted({k for k, t in bases}):
        attr = types[key]
        total = totals[attr["AttributeType"]["value"]]
        target, = [i for i in (4100, 4101, 4107)
                   if total["ID"]["name"].endswith("_" + types[i]["AttributeType"]["name"])]
        require(total["DataType"]["name"] == "Absolute" and attr["Trade"]["value"] in range(5), "attribute", key)
        attrs.append(dict(ID=key, Trade=attr["Trade"]["value"], BaseID=target, Name=total["Name"]))
    require(len({(r["Trade"], r["BaseID"]) for r in attrs}) == len(attrs) == 15, "trade coverage")

    library = []
    percentages = {0: 10, 1: 15, 2: 20, 3: 25, 4: 30}
    for row in source("totemattributelib"):
        key, tier = row["AttributeID"], row["Tier"]
        ids = [x["Id"] for x in row["QualityParam"]]
        weights = [x["Num"] for x in row["QualityParam"]]
        require(set(ids) == percentages.keys() and len(ids) == 5 and min(weights) > 0, "quality", row["ID"])
        values = [bases[key, tier] * percentages[q] // 100 for q in ids]
        library.append(dict(ID=row["ID"], AttributeID=key, Tier=tier, QualityIDs=ids, QualityWeights=weights,
                            QualityValues=values))
    require(len(library) == len(bases) == 300 and {(r["AttributeID"], r["Tier"]) for r in library} == bases.keys(),
            "library coverage")
    for r in seals:
        require(r["AddNum"] == int(r["Quality"] in (4, 6, 8)) and
                len(r["RandomIDs"]) == len(r["RandomWeights"]) == r["AddNum"] * 15 and
                all(i > 0 for i in r["RandomWeights"]) and
                all((i, r["Tier"]) in bases for i in r["RandomIDs"] + r["AttributeIDs"]), "affixes", r["ID"])

    parts = []
    levels = keyed(source("statuepart"))
    for key, row in levels.items():
        part, level = row["Part"]["value"], row["Lv"]
        cost, = row["Cost"]
        require(cost["Id"] == g["StatuePartUp"] and cost["Num"] > 0, "part cost", key)
        nxt = levels.get(key + 1)
        require((level == 400 and nxt is None) or
                (nxt and nxt["Part"] == row["Part"] and nxt["Lv"] == level + 1), "level", key)
        data = attributes(row)
        require(len(data["AttributeIDs"]) == 3 and set(data["AttributeIDs"]) ==
                set(coverage[part, 1, 0]["AttributeIDs"]), "part attributes", key)
        parts.append(dict(ID=key, Part=part, Lv=level, Slot=row["Slot"], NextID=nxt["ID"] if nxt else 0,
                          IconPath=icon(row["Icon"]), CostItemID=cost["Id"], CostAmount=cost["Num"], **data))
    require(len({(r["Part"], r["Lv"]) for r in parts}) == len(parts) == 2000, "part coverage")
    return (dict(StatuePart=parts, StatueAttribute=attrs, StatueAttributeLib=library), seals,
            keyed(materials)[g["StatuePromotionUp"]])


def verify(output, installed):
    def read(name):
        path = output/"json"/(name + "Config.bytes")
        payload = json.loads(path.read_text(encoding="utf-8-sig"))
        field = name[0].lower() + name[1:] + "Config"
        require(payload["name"] == field, name)
        if installed:
            dest = ROOT/"client/Assets/Data/Jsons/Excels"/path.name
            require(path.read_bytes() == dest.read_bytes(), "installation", name)
        return payload["data"]

    data, seals, material = tables()
    language = read("Language")
    for name, rows in {**data, **shared(), "Totem": seals}.items():
        entries = read(name)
        if name in data or name == "Totem":
            require(set(entries) == {str(r["ID"]) for r in rows}, "keys", name)
            code = output/"csharp/client"/(name + "Config.cs")
            field = name[0].lower() + name[1:] + "Config"
            require(f"public static readonly IReadOnlyDictionary<int, {name}> {field};" in
                    code.read_text(encoding="utf-8-sig"), "schema", name)
            if installed:
                require(code.read_bytes() == (ROOT/"client/Assets/Scripts/Config/client"/code.name).read_bytes(), name)
        for row in rows:
            actual = entries[str(row.get("NumID", row["ID"]))]
            for k, expected in row.items():
                if k == "ID" and name == "CommonText":
                    continue
                v = actual[k]
                if k in ("Context", "Name"):
                    v = language.get(v, v)
                if installed and k == "IconPath":
                    require((ROOT/"client"/v).is_file(), "icon", v)
                require(v == expected, name, row["ID"], k, v, expected)

    chapter = read("TaskChapter")["15"]
    require(chapter["TaskIDs"] == CHAPTER and chapter["NextChapterID"] == 16, "chapter order")
    tasks = read("Task")
    catalogue = read("TowerItem")
    require(catalogue[str(material["ID"])]["IconPath"] == material["IconPath"], "promotion icon")
    if installed:
        require((ROOT/"client"/material["IconPath"]).is_file(), "promotion icon", material["IconPath"])
    for task, item, seal in [(61507, 610102, 10102), (62001, 620102, 20102), (62201, 630102, 30102)]:
        grant = catalogue[str(item)]
        require(dict(Id=item, Num=1) in tasks[str(task)]["Rewards"] and grant["DefID"] == seal and
                grant["AutoUse"] == grant["Amount"] == grant["Quality"] == 1, "grant", task)
    require(tasks["61505"]["Rewards"] == [dict(Id=70001, Num=10)], "reward")
    for key, target, guide in [(61505, 1, 1031001), (62002, 2, 1031001), (62202, 3, 1031001),
                               (61802, 1, 1027001), (62402, 2, 1027001)]:
        t = tasks[str(key)]
        require(t["FinishValue"] == target and t["GuideID"] == guide, key, t)
        if key in (61505, 62002, 62202):
            require(t["Param1"] == t["Param2"] == 1, key)
    guides = read("TaskGuide")
    original = keyed(source("guidetask"))
    for first in [1031001, 1027001, 1026001]:
        node = first
        while node > 0:
            row = guides[str(node)]
            ref = original[node]
            require(row["NextID"] == ref["NextID"], node)
            if ref["Action"] == "GuideFinger":
                require(row["ActionExpression"] == 'GuideFinger("' + ref["ActionParam"][0] + '")', node)
            node = row["NextID"]
    print("Verified", {k: len(v) for k, v in data.items()}, "Chapter", CHAPTER, "installed", installed)


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    mode = parser.add_mutually_exclusive_group(required=True)
    mode.add_argument("--verify", type=Path)
    mode.add_argument("--dry-run", action="store_true")
    mode.add_argument("--build", action="store_true")
    parser.add_argument("--installed", action="store_true")
    args = parser.parse_args()
    if args.verify:
        verify(args.verify, args.installed)
    else:
        from prepare import stage
        stage(*tables(), shared(), CHAPTER, args.build)
