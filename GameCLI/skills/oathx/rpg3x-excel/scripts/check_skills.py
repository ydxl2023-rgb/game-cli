"""Read-only comparison of RPG3X skill source, export and deployed settings."""
import json
import re
import sys
import xml.etree.ElementTree as ET
from pathlib import Path
from zipfile import ZipFile


def check(root):
    with ZipFile(root / "config/propSkill.xlsx") as book:
        strings = []
        if "xl/sharedStrings.xml" in book.namelist():
            strings = ["".join(x.itertext()) for x in ET.fromstring(book.read("xl/sharedStrings.xml"))]
        rows = {}
        for row in ET.fromstring(book.read("xl/worksheets/sheet1.xml")).findall(".//{*}row"):
            cells = {}
            for cell in row.findall("{*}c"):
                value = "".join(cell.itertext())
                cells[re.sub(r"[0-9]", "", cell.get("r"))] = strings[int(value)] if cell.get("t") == "s" else value
            rows[int(row.get("r"))] = cells
    columns = {v:k for k,v in rows[2].items()}
    if rows[3][columns["AutoCast"]] != "int":
        raise ValueError("AutoCast must use int in the current exporter")
    expected = {}
    for number, row in rows.items():
        key = row.get(columns["ID"])
        if number < 4 or not key:
            continue
        flag = row.get(columns["AutoCast"])
        if key in expected or flag not in ("0", "1"):
            raise ValueError(f"Invalid AutoCast or duplicate ID at row {number}: {key}")
        expected[key] = int(flag)
    if expected.get("16001") != 0 or not any(expected.values()):
        raise ValueError("Check manual hailstorm and automatic combat skills")
    for folder in ("config/data/json", "client/Assets/Data/Jsons/Excels"):
        path = root / folder / "SkillConfig.bytes"
        data = json.loads(path.read_text(encoding="utf-8-sig"))["data"]
        if data.keys() != expected.keys():
            raise ValueError(f"{path}: ID mismatch {data.keys() ^ expected.keys()}")
        for key, flag in expected.items():
            actual = data[key].get("AutoCast")
            if type(actual) is not int or actual != flag:
                raise ValueError(f"{path}: {key} AutoCast expected {flag}, got {actual!r}")
    print(f"PASS {len(expected)} skills, {sum(expected.values())} automatic, hailstorm manual")


if __name__ == "__main__":
    check(Path(sys.argv[1]))
