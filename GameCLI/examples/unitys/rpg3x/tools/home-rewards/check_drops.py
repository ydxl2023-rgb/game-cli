"""Verify all Home spawn pools, drop references and class level curves after e2cs."""
from pathlib import Path
from zipfile import ZipFile
from xml.etree import ElementTree
import json

root = Path(__file__).resolve().parents[2]


def table(name):
    filename = name + "Config.bytes"
    raw = (root / "config/data/json" / filename).read_bytes()
    assert raw == (root / "client/Assets/Data/Jsons/Excels" / filename).read_bytes(), filename
    return {int(k): v for k, v in json.loads(raw.decode("utf-8-sig"))["data"].items()}


def source_rows():
    with ZipFile(root / "config/propMonsterDrop.xlsx") as book:
        xml = ElementTree.fromstring(book.read("xl/worksheets/sheet1.xml"))
        strings = []
        if "xl/sharedStrings.xml" in book.namelist():
            strings = ["".join(v.itertext()) for v in ElementTree.fromstring(book.read("xl/sharedStrings.xml"))]
        for row in xml.find("{*}sheetData"):
            if int(row.get("r")) <= 3:
                continue
            cells = [strings[int(c.findtext("{*}v"))] if c.get("t") == "s" else "".join(c.itertext())
                     for c in row.findall("{*}c")]
            if cells:
                yield [int(v) for v in cells[:6]] + [[int(v) for v in cells[6].strip("{}").split(",")]]


drops, gear, attrs, characters = map(table, ["MonsterDrop", "Item", "Attr", "Character"])
fields = ["ID", "Gold", "Experience", "Chance", "OverflowGold", "Power", "Items"]
rows = list(source_rows())
assert len(rows) == len(drops) == len({row[0] for row in rows})
for row in rows:
    assert row == [drops[row[0]][key] for key in fields], row
spawn = {cid for wave in table("WorldSpawn").values() for cid in wave["CharacterIds"]}
assert spawn <= drops.keys(), spawn - drops.keys()
for key, rule in drops.items():
    assert key in characters and 0 <= rule["Chance"] <= 10000
    assert min(rule[k] for k in ["Gold", "Experience", "OverflowGold", "Power"]) >= 0
    assert not rule["Chance"] or rule["Items"]
    for item in rule["Items"]:
        assert 1 <= gear[item]["PartType"] <= 13 and gear[item]["Quality"] > 0, item
for cid in range(10001, 10006):
    base = characters[cid]["Attr"]
    for level in range(1, 101):
        attr = attrs[base + level]
        assert attr["Level"] == level and attr["MaxExp"] > 0, (cid, level)
print(f"PASS {len(spawn)} Home monsters, {len(drops)} loot rules, 5 x 100 levels")
