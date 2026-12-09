"""Reuse the existing FairyGUI reader to inspect only original member-HUD dependencies."""
from pathlib import Path
import hashlib
import json

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[3]
decoder = ROOT / "tools/first-battle/fidelity/exact/decode_ui.py"
environment = {"__file__": str(decoder)}
code = decoder.read_text(encoding="utf-8")
exec(code[:code.index("\ndef main():")], environment)
for package in ["common", "commonbattle", "groupbattle"]:
    environment["load_package"](package)
items = environment["ITEMS"]
decode = environment["component"]
Reader = environment["Reader"]
wanted = [row for rows in items.values() for row in rows.values()
          if row["kind"] == 3 and row["name"] in ["heroInfoCom", "GroupBattleCom"]]
visited = set()
components = []


def add(row):
    key = row["package"], row["id"]
    if key in visited:
        return
    visited.add(key)
    component = decode(row)
    reader = Reader(row["raw"])
    reader.strings = row["strings"]
    if row["name"].startswith("FightProgressBar") and reader.seek(0, 6):
        component["progressExtension"] = {"titleType": reader.read("B"), "reverse": bool(reader.read("B"))}
    if reader.seek(0, 2):
        assert reader.read("h") == len(component["children"])
        for child in component["children"]:
            size = reader.read("H")
            start = reader.pos
            if child["kind"] == 3 and reader.seek(start, 5):
                graph_type = reader.read("B")
                graph = {"type": graph_type}
                if graph_type:
                    graph.update(lineSize=reader.read("i"), lineColor=[reader.read("B") for _ in range(4)],
                                 fillColor=[reader.read("B") for _ in range(4)], rounded=bool(reader.read("B")))
                    if graph["rounded"]:
                        graph["corners"] = [reader.read("f") for _ in range(4)]
                child["graph"] = graph
            if child["kind"] == 10 and reader.seek(start, 5):
                reader.pos += 16
                if reader.read("B"):
                    reader.pos += 16
                child["listOverflow"] = reader.read("B")
            if reader.seek(start, 2):
                for _ in range(reader.read("h")):
                    length = reader.read("H")
                    end = reader.pos + length
                    kind = reader.read("B")
                    controller = reader.read("h")
                    if kind == 1:
                        values = {}
                        for _ in range(reader.read("h")):
                            page = reader.s()
                            if page is not None:
                                values[page] = [reader.read("i"), reader.read("i")]
                        default = [reader.read("i"), reader.read("i")] if reader.read("B") else None
                        child["positionGear"] = {"controller": controller, "values": values, "default": default}
                    if kind == 3:
                        values = {}
                        for _ in range(reader.read("h")):
                            page = reader.s()
                            if page is not None:
                                values[page] = [reader.read("f"), reader.read("f"), bool(reader.read("B")), bool(reader.read("B"))]
                        default = [reader.read("f"), reader.read("f"), bool(reader.read("B")), bool(reader.read("B"))] if reader.read("B") else None
                        child["lookGear"] = {"controller": controller, "values": values, "default": default}
                    reader.pos = end
            reader.pos = start + size
    components.append(component)
    if row["name"] == "GroupBattleCom":
        return
    for child in component["children"]:
        package = child.get("package")
        source = child.get("source")
        if package in items and source in items[package] and items[package][source]["kind"] == 3:
            add(items[package][source])


for row in wanted:
    add(row)
output = {"scope": "Original FGUI member HUD geometry, dependencies, source tracks; no Unity writes",
          "packages": environment["PACKAGES"], "components": components}
(HERE / "original-member-hud.json").write_text(json.dumps(output, ensure_ascii=False, indent=2), encoding="utf-8")
for row in components:
    print(json.dumps({"name": row["name"], "id": row["id"], "size": [row["width"], row["height"]],
                      "children": [{key: child[key] for key in ["name", "sourceName", "source", "package", "x", "y", "size", "sourceSize", "textFormat", "loader", "listLayout", "gears"] if key in child}
                                   for child in row["children"] if row["name"] != "GroupBattleCom" or child["name"] == "heroList"]}, ensure_ascii=True))
