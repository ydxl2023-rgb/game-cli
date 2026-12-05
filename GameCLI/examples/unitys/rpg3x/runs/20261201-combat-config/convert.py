"""Build the role/combat workbooks and check e2cs output against v0 client values."""
import json
import re
import sys
from collections import defaultdict
from pathlib import Path

from openpyxl import Workbook
from openpyxl.utils import get_column_letter

mode, dump, snapshot, directory = sys.argv[1:]
dest = Path(directory)
source = json.loads(Path(dump).read_text("utf8"))
tables = defaultdict(dict)
fields = {}
for line in Path(snapshot).read_text("utf8").splitlines():
    name, key, *values = json.loads(line)
    if name == "Text":
        name = "LegacyLanguage"
        tables[name].setdefault(key, {"ID": key})[values[0].upper()] = values[1]
    elif key == "fields":
        fields[name] = sorted(values[0], key=values[0].get)
    else:
        assert key not in tables[name]
        tables[name][key] = values[0]
fields["LegacyLanguage"] = ["ID", "EN", "CN", "KR", "CNTC"]

def number(v):
    return type(v) in (int, float)

def infer(values):
    if values and all(number(v) for v in values):
        return "int" if all(int(v) == v and abs(v) < 2**31 for v in values) else "double"
    if values and all(isinstance(v, list) and v and all(number(i) for i in v) for v in values):
        return "List<" + infer([i for v in values for i in v]) + ">"
    if all(isinstance(v, str) for v in values):
        return "string"
    return "json"

def encode(v, kind):
    if v is None:
        return None
    if kind == "json":
        return json.dumps(v, ensure_ascii=True, separators=(",", ":"), sort_keys=True)
    if kind.startswith("List"):
        return "{" + ",".join(map(str, v)) + "}"
    return v

def read_data(name):
    return json.loads((dest / "data/json" / (name + "Config.bytes")).read_text("utf-8-sig"))["data"]

language = read_data("Language") if mode == "verify" else {}
for name, data in tables.items():
    old_name = "Language" if name == "LegacyLanguage" else name
    rows = source["prop" + old_name]
    aliases = {}
    shared = defaultdict(list)
    source_rows = {}
    header = next(r for r in rows if r[:2] == ["ID", "NumID"])
    for row in rows[rows.index(header)+1:]:
        if row[:2] == ["ID", "NumID"]:
            header = row
            continue
        alias, num = row[:2]
        if num is None:
            num = alias
        if name == "EquipQualityRatio" and str(alias).startswith("XItemQuality."):
            num = ["None","White","Green","Blue","Purple","Orange","Red"].index(alias.split(".")[1])
        if not number(num) or int(num) not in data:
            continue
        if str(alias).startswith("//"):
            continue
        key = int(num)
        if key in aliases and aliases[key] != alias:
            shared[key].append(str(aliases[key]))
        source_rows[key] = dict(zip(header,row))
        aliases[key] = alias if re.fullmatch("[A-Z][A-Z0-9_]+", str(alias)) else None
    assert aliases.keys() == data.keys(), (name, data.keys()-aliases.keys())
    if mode == "source":
        for key, source_row in sorted(source_rows.items()):
            pairs = []
            for field in fields[name]:
                if field == "ID":
                    continue
                cell = source_row.get(field)
                if cell is not None and cell != "":
                    pairs.append("[" + json.dumps(field) + "]=" + str(cell))
            print("check(" + json.dumps(name) + "," + str(key) + ",{" + ",".join(pairs) + "})")
        continue
    if name == "Scene":
        data[1] = {"ID":1, "Path":"Assets/Scenes/Home.unity"}
        aliases[1] = "SCENE_HOME"
        aliases[10002] = "SCENE_HOME_V0"
        data[10002]["Path"] = data[1]["Path"]
    keys = fields[name][1:]
    assert fields[name][0] == "ID"
    kinds = {k:infer([r[k] for r in data.values() if k in r]) for k in keys}
    has_alias = any(aliases.values())
    optional = any(k not in row for k in keys for row in data.values())
    columns = ["ID"] + (["NumID"] if has_alias else []) + keys + (["MissingFields"] if optional else [])
    types = ["int"] * (1+int(has_alias)) + ["string" if kinds[k]=="json" else kinds[k] for k in keys] + (["string"] if optional else [])
    if shared:
        columns.append("LegacyAliases")
        types.append("string")
    book = Workbook()
    sheet = book.active
    sheet.title = name
    sheet.append([k + (" (JSON)" if kinds.get(k)=="json" else "") for k in columns])
    sheet.append(columns)
    sheet.append(types)
    result = read_data(name) if mode == "verify" else {}
    if mode == "verify":
        assert set(map(int,result)) == set(data), name
    for key, row in sorted(data.items()):
        assert row["ID"] == key
        missing = ",".join(k for k in keys if k not in row)
        alias = aliases[key]
        if has_alias and not alias:
            alias = name.upper() + "_" + str(key)
        cells = ([alias,key] if has_alias else [key]) + [encode(row.get(k), kinds[k]) for k in keys]
        sheet.append(cells + ([missing] if optional else []) + ([",".join(shared[key])] if shared else []))
        if mode == "verify":
            out = result[str(key)]
            assert out["ID"] == key and (not has_alias or out["NumID"] == key)
            assert (out.get("MissingFields") or "") == missing
            for k in keys:
                if k not in row:
                    continue
                value = out[k]
                if kinds[k]=="json":
                    value = json.loads(value)
                elif kinds[k]=="string" and value != row[k]:
                    value = language.get(value, value)
                assert value == row[k], (name,key,k,value,row[k])
    if mode == "build":
        sheet.freeze_panes = "C4" if has_alias else "B4"
        for i, col in enumerate(columns,1):
            sheet.column_dimensions[get_column_letter(i)].width = min(42,max(14,len(col)+4,32 if i==1 and has_alias else 0))
        book.save(dest / ("prop" + name + ".xlsx"))
    print(name,len(data))





