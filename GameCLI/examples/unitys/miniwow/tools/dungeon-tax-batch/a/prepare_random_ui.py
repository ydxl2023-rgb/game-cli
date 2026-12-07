"""Decode original selected random dungeon UI inputs; never author Unity assets."""
from pathlib import Path
import hashlib
import json
from PIL import Image

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
decoder = ROOT / "tools/first-battle/fidelity/exact/decode_ui.py"
source = decoder.read_text(encoding="utf-8")
source = source.replace('        ITEMS[pid][row["id"]] = row', '''        if kind == 0:
            row["scaleOption"] = r.read("B")
            if row["scaleOption"] == 1:
                row["scale9Grid"] = [r.read("i") for _ in range(4)]
        ITEMS[pid][row["id"]] = row''')
ns = {"__file__": str(decoder), "__name__": "random_ui_source"}
exec(compile(source, str(decoder), "exec"), ns)
for package in ("common", "level"):
    ns["load_package"](package)
items = ns["ITEMS"]
components = [ns["component"](row) for rows in items.values() for row in rows.values()
              if row["kind"] == 3 and row["name"] in ("BossEntrancePage", "MapCell", "CommonButtonBig", "btnCloseDown")]
urls = set()
for component in components:
    for child in component["children"]:
        if child.get("source") and child["kind"] == 0:
            urls.add("ui://" + child["package"] + child["source"])
        url = child.get("loader", {}).get("url")
        if url:
            urls.add(url)
# Real source event icon, not the fixed-boss icon.
icon = next(row for row in items["p760cg09"].values() if row["name"] == "expl_icon_45")
urls.add("ui://p760cg09" + icon["id"])
output = HERE / "ui-assets"
output.mkdir(exist_ok=True)
assets = []
for url in sorted(urls):
    item = items[url[5:13]][url[13:]]
    package = ns["PACKAGES"][item["package"]]["name"]
    path = ROOT / "extracted-resources/fairygui" / package / item["source"].strip("/") / (item["name"] + ".png")
    meta = json.loads(path.with_suffix(".json").read_text(encoding="utf-8"))
    assert meta["crop_orientation"] == "upright"
    sprite = meta["sprite"]
    with Image.open(path) as packed:
        image = Image.new("RGBA", tuple(sprite["original_size"]))
        image.alpha_composite(packed.convert("RGBA"), tuple(sprite["offset"]))
        image.save(output / path.name)
    assets.append({"name": item["name"], "url": url, "source": path.relative_to(ROOT).as_posix(),
                   "sourceSha256": hashlib.sha256(path.read_bytes()).hexdigest(), "output": path.name,
                   "outputSha256": hashlib.sha256((output / path.name).read_bytes()).hexdigest(),
                   "size": sprite["original_size"], "offset": sprite["offset"],
                   "scaleOption": item.get("scaleOption", 0), "scale9Grid": item.get("scale9Grid")})
for asset in assets:
    asset["destination"] = ("Assets/Data/Widgets/Common/Icons/" if asset["name"].startswith("common_")
                            else "Assets/Data/Widgets/BattleEntry/Random/") + asset["output"]
    candidates = [ROOT / "client/Assets/Data/Widgets/Common/Icons" / asset["output"],
                  ROOT / "client/Assets/Data/Widgets/BattleEntry/Images" / asset["output"]]
    existing = next((path for path in candidates if path.exists()
                     and hashlib.sha256(path.read_bytes()).hexdigest() == asset["outputSha256"]), None)
    asset["reusePath"] = existing.relative_to(ROOT / "client").as_posix() if existing else None
record = {"packages": ns["PACKAGES"], "components": components, "assets": assets,
          "mechanism": "Existing decode_ui.py component reader; existing prepare_map_items.py PNG padding and scale9 reader",
          "sourceMethods": ["UIExploreMapView.CreateRandomBossCom", "UIBossEntranceView.OnShow/InitBoss"],
          "productDifference": "No unsupported drop promises or higher-rate choices; native random-event preview and source horn cost retained"}
(HERE / "random-ui-source.json").write_text(json.dumps(record, ensure_ascii=False, indent=2), encoding="utf-8")
print(json.dumps({"assets": len(assets), "components": [row["name"] for row in components]}))
