"""Resolve exact original HUD images against already installed bytes before any native import."""
from pathlib import Path
import hashlib
import json
import re
from PIL import Image

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[3]
source = json.loads((HERE / "original-member-hud.json").read_text(encoding="utf-8"))
components = {row["name"]: row for row in source["components"]}
required = {}
for name, row in components.items():
    if name == "GroupBattleCom":
        continue
    for child in row["children"]:
        if child["kind"] == 0:
            required[(child["package"], child["source"])] = child["sourceName"]
level_ids = ["ivjbbk3448", "ivjbbk3449", "ivjbbk344a", "ivjbbk344b", "ivjbbk344c", "ivjbbk3447"]
for identity in level_ids:
    required[("p5rgfp2d", identity)] = None
metadata = {}
for path in (ROOT / "extracted-resources/fairygui").rglob("*.json"):
    row = json.loads(path.read_text(encoding="utf-8-sig"))
    key = row.get("package_id"), row.get("metadata", {}).get("id")
    if key in required:
        metadata[key] = path, row
assert set(metadata) == set(required)
installed = {}
for path in (ROOT / "client/Assets/Data/Widgets").rglob("*.png"):
    digest = hashlib.sha256(path.read_bytes()).hexdigest()
    installed.setdefault(digest, []).append(path)
out = HERE / "images"
out.mkdir(exist_ok=True)
rows = []
for key, (path, meta) in metadata.items():
    png = path.with_suffix(".png")
    sprite = meta["sprite"]
    full = Image.new("RGBA", tuple(sprite["original_size"]))
    full.alpha_composite(Image.open(png).convert("RGBA"), tuple(sprite["offset"]))
    target = out / (meta["name"] + ".png")
    full.save(target)
    padded_hash = hashlib.sha256(target.read_bytes()).hexdigest()
    raw_hash = hashlib.sha256(png.read_bytes()).hexdigest()
    # PNG encoders may differ: match exact RGBA pixel canvas as well as byte hash.
    matches = installed.get(raw_hash, [])
    trimmed = bool(matches)
    if not matches:
        matches = installed.get(padded_hash, [])
    if not matches:
        for candidate in (ROOT / "client/Assets/Data/Widgets").rglob(meta["name"] + ".png"):
            current = Image.open(candidate).convert("RGBA")
            if current.size == full.size and current.tobytes() == full.tobytes():
                matches.append(candidate)
    if matches:
        chosen = sorted(matches, key=lambda current: ("Common/Icons" not in str(current).replace("\\", "/"), len(str(current))))[0]
        destination = chosen.relative_to(ROOT / "client").as_posix()
        guid = re.search(r"^guid: (.+)$", chosen.with_suffix(".png.meta").read_text(), re.M).group(1)
        action = "reuse exact existing full-canvas pixels and GUID"
        native_source = chosen.relative_to(ROOT).as_posix()
        native_hash = hashlib.sha256(chosen.read_bytes()).hexdigest()
    else:
        destination = "Assets/Data/Widgets/BattleEntry/MemberHud/" + meta["name"] + ".png"
        guid = None
        action = "native import exact deterministic original atlas crop padded to original canvas"
        native_source = target.relative_to(ROOT).as_posix()
        native_hash = padded_hash
        trimmed = False
    rows.append({"key": key[0] + "/" + key[1], "name": meta["name"], "sourceAssetID": meta["id"],
                 "sourceId": meta["source_id"], "parentAssetId": meta["parent_asset_id"],
                 "source": png.relative_to(ROOT).as_posix(), "sourceSha256": raw_hash,
                 "sprite": sprite, "nativeSource": native_source, "nativeSha256": native_hash,
                 "destination": destination, "guid": guid, "action": action,
                 "nativeContentOffset": sprite["offset"] if trimmed else [0, 0],
                 "nativeContentSize": list(Image.open(png).size) if trimmed else sprite["original_size"]})
inputs = {"source": "tools/multi-party-battle/b/member-hud-v1/original-member-hud.json",
          "sourceSha256": hashlib.sha256((HERE / "original-member-hud.json").read_bytes()).hexdigest(),
          "components": source["components"], "images": rows,
          "font": "Assets/Data/Widgets/Common/Fonts/fangzhenglanting.ttf",
          "units": 1.5, "levelStep": 5, "levelImageKeys": ["p5rgfp2d/" + identity for identity in level_ids],
          "scope": "HP, identity, captain and level only; original morale node retained but hidden because no approved authoritative morale input"}
(HERE / "inputs.json").write_text(json.dumps(inputs, ensure_ascii=False, indent=2), encoding="utf-8")
print(json.dumps({"images": len(rows), "reuse": sum(row["guid"] is not None for row in rows),
                  "newNativeImports": [row["name"] for row in rows if row["guid"] is None]}))
