"""Read original exploration upgrade components and pad their recovered sprites; no Unity writes."""
from pathlib import Path
import hashlib
import json
from PIL import Image

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
decoder = ROOT / "tools/first-battle/fidelity/exact/decode_ui.py"
source = decoder.read_text(encoding="utf-8").replace('        ITEMS[pid][row["id"]] = row', '''        if kind == 0:
            row["scaleOption"] = r.read("B")
            if row["scaleOption"] == 1:
                row["scale9Grid"] = [r.read("i") for _ in range(4)]
        ITEMS[pid][row["id"]] = row''')
source = source.replace('            node["gears"] = []', '''            if kind == 9 and r.seek(start, 4):
                node["pageController"] = r.read("h")
                node["instanceControllers"] = [(r.s(), r.s()) for _ in range(r.read("h"))]
                if row["version"] >= 2:
                    node["instanceProperties"] = [dict(target=r.s(), property=r.read("h"), value=r.s())
                                                  for _ in range(r.read("h"))]
            if kind == 9 and source in ITEMS.get(package, {}) and r.seek(start, 6):
                extension = r.read("B")
                if extension in (11, 12):
                    node["instanceTitle"] = r.s()
            node["gears"] = []''')
ns = {"__file__": str(decoder), "__name__": "explore_level_source"}
exec(compile(source, str(decoder), "exec"), ns)
for package in ("common", "level"):
    ns["load_package"](package)
items = ns["ITEMS"]
components = []
pending = [row for rows in items.values() for row in rows.values()
           if row["kind"] == 3 and row["name"] in ("ExploreUpgradeLevelPage", "ExploreUpgradeLevelTipsPage", "ExploreLevelButton", "BuyStrengthPage", "RewardPage")]
seen = set()
urls = set()
while pending:
    row = pending.pop(0)
    key = (row["package"], row["id"])
    if key in seen:
        continue
    seen.add(key)
    component = ns["component"](row)
    components.append(component)
    for child in component["children"]:
        candidate = items.get(child["package"], {}).get(child.get("source"))
        if candidate and candidate["kind"] == 3:
            pending.append(candidate)
        elif candidate and candidate["kind"] == 0:
            urls.add("ui://" + candidate["package"] + candidate["id"])
        url = child.get("loader", {}).get("url")
        if url and url.startswith("ui://") and url[5:13] in items:
            urls.add(url)
        template = child.get("template")
        if template and template.startswith("ui://") and template[5:13] in items:
            candidate = items[template[5:13]][template[13:]]
            if candidate["kind"] == 3:
                pending.append(candidate)
        for gear in child.get("gears", []):
            for value in list(gear.get("values", {}).values()) + [gear.get("default")]:
                if isinstance(value, str) and value.startswith("ui://") and value[5:13] in items:
                    urls.add(value)

output = HERE / "ui-assets"
output.mkdir(exist_ok=True)
assets = []
for url in sorted(urls):
    item = items[url[5:13]][url[13:]]
    if item["kind"] != 0:
        continue
    package = ns["PACKAGES"][item["package"]]["name"]
    path = ROOT / "extracted-resources/fairygui" / package / item["source"].strip("/") / (item["name"] + ".png")
    meta = json.loads(path.with_suffix(".json").read_text(encoding="utf-8"))
    sprite = meta["sprite"]
    assert meta["crop_orientation"] == "upright"
    with Image.open(path) as packed:
        image = Image.new("RGBA", tuple(sprite["original_size"]))
        image.alpha_composite(packed.convert("RGBA"), tuple(sprite["offset"]))
        image.save(output / path.name)
    asset = dict(name=item["name"], url=url, source=path.relative_to(ROOT).as_posix(),
                 sourceSha256=hashlib.sha256(path.read_bytes()).hexdigest(), output=path.name,
                 outputSha256=hashlib.sha256((output/path.name).read_bytes()).hexdigest(),
                 size=sprite["original_size"], offset=sprite["offset"], scaleOption=item.get("scaleOption", 0),
                 scale9Grid=item.get("scale9Grid"))
    asset["destination"] = ("Assets/Data/Widgets/Common/Icons/" if item["name"].startswith("common_")
                            else "Assets/Data/Widgets/Explore/Images/") + asset["output"]
    candidates = [p for p in (ROOT/"client/Assets/Data/Widgets").rglob(path.name)
                  if hashlib.sha256(p.read_bytes()).hexdigest() == asset["outputSha256"]]
    asset["reusePath"] = candidates[0].relative_to(ROOT/"client").as_posix() if candidates else None
    if not candidates and (ROOT/"client"/asset["destination"]).exists():
        asset["preservedDifferentExistingPath"] = asset["destination"]
        asset["destination"] = "Assets/Data/Widgets/Common/Icons/OriginalPadding/" + asset["output"]
    assets.append(asset)
record = dict(packages=ns["PACKAGES"], components=components, assets=assets,
              decoderSha256=hashlib.sha256(decoder.read_bytes()).hexdigest(),
              mechanism="Existing decode_ui component reader and original padded image/scale9 recovery")
(HERE/"level-ui-source.json").write_text(json.dumps(record, ensure_ascii=False, indent=2), encoding="utf-8")
print(json.dumps(dict(components=[row["name"] for row in components], assets=len(assets))))
