"""Read original image fill flags and progress defaults using the inspected pinned reader field order."""
from pathlib import Path
import hashlib
import json

HERE = Path(__file__).resolve().parent
decoder = HERE.parent.parent / "battle-text-source/decode.py"
scope = {"__file__": str(decoder)}
code = decoder.read_text(encoding="utf8")
exec(code[:code.index("components = [")], scope)
Reader = scope["Reader"]
items = scope["items"]
rows = []
for package in items.values():
    for item in package.values():
        if item["kind"] != 3 or item["name"] not in ("HpBar", "ShieldBar", "MoraleBar", "BossHpBar"):
            continue
        reader = Reader(item["raw"])
        reader.strings = item["strings"]
        children = []
        if reader.seek(0, 2):
            for _ in range(reader.read("h")):
                length = reader.read("H")
                start = reader.pos
                reader.seek(start, 0)
                kind = reader.read("B")
                source = reader.s()
                owner = reader.s() or item["package"]
                identity = reader.s()
                name = reader.s()
                if kind == 0 and reader.seek(start, 5):
                    fields_start = reader.pos
                    color = [reader.read("B") for _ in range(4)] if reader.read("B") else None
                    flip = reader.read("B")
                    fill = reader.read("B")
                    fill_data = None
                    if fill:
                        fill_data = {"origin": reader.read("B"), "clockwise": bool(reader.read("B")),
                                     "amount": reader.read("f")}
                    source_item = items[owner][source]
                    children.append({"id": identity, "name": name, "sourceName": source_item["name"],
                                     "nativeSize": [source_item["width"], source_item["height"]],
                                     "color": color, "flip": flip, "fillMethod": fill,
                                     "fillData": fill_data,
                                     "rawFieldsHex": item["raw"][fields_start:reader.pos].hex()})
                reader.pos = start + length
        extension = None
        if reader.seek(0, 6):
            extension = {"titleType": reader.read("B"), "reverse": bool(reader.read("B"))}
        rows.append({"package": item["package"], "name": item["name"],
                     "width": item["width"], "height": item["height"],
                     "componentRawSha256": hashlib.sha256(item["raw"]).hexdigest(),
                     "progressExtension": extension, "images": children})
result = {"scope": "Original package image fill flags decoded with independently read public GImage field order; public reader is not a recovered original game DLL",
          "packages": scope["package_records"], "components": rows,
          "readerHashes": {name: hashlib.sha256((HERE / name).read_bytes()).hexdigest()
                           for name in ("GImage.798fc47e.cs.txt", "GProgressBar.798fc47e.cs.txt")}}
(HERE / "native-progress-fill-flags.json").write_text(json.dumps(result, indent=2), encoding="utf8")
print(json.dumps(rows))
