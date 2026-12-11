"""Import exact source fragment icons and bind the additional result projection through native tools."""
import hashlib
import json
from pathlib import Path
import time
from configure import ROOT, OUT, cli

request_folder = ROOT / "tools/multi-party-battle"
maps = []
sprites = []
for suffix in ("27", "39", "43"):
    name = "icon_samll_item_31200" + suffix
    source = ROOT / "extracted-resources/fairygui/CommonIcon" / (name + ".png")
    metadata = json.loads(source.with_suffix(".json").read_text())
    target = "Assets/Data/Widgets/Common/Icons/" + source.name
    if not (ROOT / "client" / target).exists():
        cli("asset", "import", "--src", str(source), "--dst", target)
    assert hashlib.sha256(source.read_bytes()).hexdigest() == hashlib.sha256(
        (ROOT / "client" / target).read_bytes()).hexdigest()
    sprites.append(target)
    maps.append({"source": source.relative_to(ROOT).as_posix(), "destination": target,
                 "sourceAssetId": metadata["id"], "sourceId": metadata["source_id"],
                 "parentAssetId": metadata["parent_asset_id"], "packageId": metadata["package_id"],
                 "itemId": metadata["metadata"]["id"], "sprite": metadata["sprite"],
                 "sha256": hashlib.sha256(source.read_bytes()).hexdigest(),
                 "use": "UIRecruitCall/ResultVisible/ResultPieceIcon",
                 "conversion": "reuse existing packed crop convention; no generated replacement art"})
for name in ("zhiye_01", "zhiye_04", "zhiye_05"):
    sprites.append("Assets/Data/Widgets/Common/Icons/" + name + ".png")
cli("compile", "--wait")
errors = cli("console", "--type", "error", "--count", "20")
assert errors["totalCount"] == 0, errors
result = request_folder / "setup-result.json"
if result.exists():
    result.unlink()
temporary = request_folder / "setup.request.tmp"
temporary.write_text(json.dumps({"operation": "recruit", "sprites": sprites}), encoding="utf8")
temporary.replace(request_folder / "setup.request")
deadline = time.monotonic() + 45
while not result.exists():
    assert time.monotonic() < deadline, "Native result binding timed out"
    time.sleep(.2)
assert json.loads(result.read_text())["ok"], result.read_text()
prefab = "Assets/Data/Widgets/Recruit/UIRecruitCall.prefab"
arguments = ["widget-metadata", "UIRecruitCall", "--vm", "VMRecruitCall", "--prefab", prefab]
preview = cli(*arguments, "--dry-run")
assert not preview.get("issues"), preview
cli(*arguments)
cli("save")
assert cli("console", "--type", "error", "--count", "20")["totalCount"] == 0
for row in maps:
    meta = (ROOT / "client" / (row["destination"] + ".meta")).read_text()
    row["unityGuid"] = next(line.split(":", 1)[1].strip() for line in meta.splitlines() if line.startswith("guid:"))
(request_folder / "RESOURCE-MAP-recruit.json").write_text(json.dumps(maps, ensure_ascii=False, indent=2) + "\n")
(OUT / "recruit-metadata-preview.json").write_text(json.dumps(preview, indent=2))
print(json.dumps({"installed": True, "assets": len(maps), "metadata": preview}))
