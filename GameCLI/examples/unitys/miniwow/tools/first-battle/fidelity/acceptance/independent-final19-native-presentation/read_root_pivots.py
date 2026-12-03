"""Decode component block0 geometry using the inspected pinned GComponent construction order."""
from pathlib import Path
import hashlib
import json

HERE = Path(__file__).resolve().parent
decoder = HERE.parent.parent / "battle-text-source/decode.py"
scope = {"__file__": str(decoder)}
code = decoder.read_text(encoding="utf8")
exec(code[:code.index("components = [")], scope)
Reader = scope["Reader"]
names = {"BattleCharacterAttr", "HpBar", "ShieldBar", "MoraleBar", "BossHpBar", "BossHpCom"}
rows = []
for package in scope["items"].values():
    for item in package.values():
        if item["kind"] != 3 or item["name"] not in names:
            continue
        reader = Reader(item["raw"])
        reader.strings = item["strings"]
        assert reader.seek(0, 0)
        start = reader.pos
        width = reader.read("i")
        height = reader.read("i")
        limits = [reader.read("i") for _ in range(4)] if reader.read("B") else None
        has_pivot = bool(reader.read("B"))
        pivot = [reader.read("f"), reader.read("f")] if has_pivot else [0.0, 0.0]
        as_anchor = bool(reader.read("B")) if has_pivot else False
        margin = [reader.read("i") for _ in range(4)] if reader.read("B") else None
        overflow = reader.read("B")
        clip = [reader.read("i") for _ in range(2)] if reader.read("B") else None
        rows.append({"package": item["package"], "name": item["name"], "size": [width, height],
                     "limits": limits, "serializedPivot": has_pivot, "pivot": pivot,
                     "pivotAsAnchor": as_anchor, "margin": margin, "overflow": overflow,
                     "clipSoftness": clip, "parsedBlock0Hex": item["raw"][start:reader.pos].hex(),
                     "componentRawSha256": hashlib.sha256(item["raw"]).hexdigest()})
assert len(rows) == len(names)
result = {"scope": "Original component block0; default pivot applies only when serialized flag is absent. Actual pinned GComponent ConstructFromResource and GObject defaults inspected separately, not recovered original game DLL.",
          "packages": scope["package_records"], "components": rows,
          "readerHashes": {name: hashlib.sha256((HERE / name).read_bytes()).hexdigest()
                           for name in ("GComponent.798fc47e.cs.txt", "GObject.798fc47e.cs.txt")}}
(HERE / "native-root-pivots.json").write_text(json.dumps(result, indent=2), encoding="utf8")
print(json.dumps(rows))
