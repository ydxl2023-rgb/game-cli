"""Preserve raw original Boss component geometry, text and transition inputs."""
from pathlib import Path
import hashlib
import json

HERE = Path(__file__).resolve().parent
decoder = HERE.parent.parent / "battle-text-source/decode.py"
scope = {"__file__": str(decoder)}
code = decoder.read_text(encoding="utf8")
exec(code[:code.index("components = [")], scope)
items = scope["items"]
rows = []
for package in items.values():
    for item in package.values():
        if item["kind"] != 3 or item["name"] not in ("BossHpBar", "BossHpCom", "GroupBattleCom"):
            continue
        decoded = scope["scope"]["component"](item)
        decoded["componentRawSha256"] = hashlib.sha256(item["raw"]).hexdigest()
        if item["name"] == "GroupBattleCom":
            decoded["children"] = [child for child in decoded["children"]
                                   if "boss" in child["name"].lower() or "hp" in child["name"].lower()]
        rows.append(decoded)
result = {"scope": "Original package component geometry and transitions; public reader boundary retained.",
          "packages": scope["package_records"], "components": rows,
          "readerHashes": {str(path): hashlib.sha256(path.read_bytes()).hexdigest() for path in (
              decoder, decoder.parent.parent / "exact/decode_ui.py", HERE / "GImage.798fc47e.cs.txt",
              HERE / "GProgressBar.798fc47e.cs.txt")}}
output = HERE / "native-boss-geometry.json"
output.write_text(json.dumps(result, indent=2, ensure_ascii=False) + "\n", encoding="utf8")
print(json.dumps(rows, ensure_ascii=False))
