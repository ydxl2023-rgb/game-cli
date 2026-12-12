"""Read original fixed/random settlement and statistic dependencies with the established FGUI decoder."""
from pathlib import Path
import hashlib
import json

HERE = Path(__file__).resolve().parent
SOURCE = Path("D:/sv_client/game-cli/GameCLI/examples/unitys/miniwow")
decoder = SOURCE / "tools/first-battle/fidelity/exact/decode_ui.py"
environment = {"__file__": str(decoder)}
code = decoder.read_text(encoding="utf-8")
exec(code[:code.index("\ndef main():")], environment)
for package in ("common", "commonicon", "groupbattle", "dungeon", "charactericon", "functionicon"):
    environment["ROOT"] = HERE / "recovery" if package == "dungeon" else SOURCE
    environment["load_package"](package)
environment["ROOT"] = SOURCE
items = environment["ITEMS"]
decode = environment["component"]
Reader = environment["Reader"]
targets = {"GroupBattleOverviewPage", "RandomGroupBattleOverviewPage", "BattleDataStatisticPage"}
visited = set()
components = []


def add(row):
    key = row["package"], row["id"]
    if key in visited:
        return
    visited.add(key)
    value = decode(row)
    value["rawSha256"] = hashlib.sha256(row["raw"]).hexdigest()
    # Decode GearXY for final/defeat layouts through the same block format as the existing HUD study.
    reader = Reader(row["raw"])
    reader.strings = row["strings"]
    if reader.seek(0, 2):
        assert reader.read("h") == len(value["children"])
        for child in value["children"]:
            size = reader.read("H")
            start = reader.pos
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
                    reader.pos = end
            reader.pos = start + size
    components.append(value)
    for child in value["children"]:
        package = child.get("package")
        source = child.get("source")
        if package in items and source in items[package] and items[package][source]["kind"] == 3:
            add(items[package][source])
        for url in [child.get("template")] + [item.get("url") for item in child.get("listItems", [])]:
            if not url or not url.startswith("ui://"):
                continue
            package = url[5:13]
            source = url[13:]
            if package in items and source in items[package] and items[package][source]["kind"] == 3:
                add(items[package][source])


for package in items.values():
    for row in package.values():
        if row["kind"] == 3 and row["name"] in targets:
            add(row)
result = {"scope": "Original exact settlement/children/controls/transitions; no Unity writes",
          "packages": environment["PACKAGES"], "components": components,
          "decoderSha256": hashlib.sha256(decoder.read_bytes()).hexdigest(),
          "imageItems": [{key: value for key, value in row.items() if key not in ("raw", "strings")}
                         for package in items.values() for row in package.values() if row["kind"] == 0]}
(HERE / "settlement-ui-source.json").write_text(json.dumps(result, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
print(json.dumps({"components": [{"name": row["name"], "size": [row["width"], row["height"]],
                               "children": len(row["children"])} for row in components]}, ensure_ascii=False))
