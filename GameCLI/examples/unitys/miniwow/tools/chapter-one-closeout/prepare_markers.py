"""Prepare source-backed world-marker assets and the product localization source row."""
import hashlib
import json
from pathlib import Path
import shutil
from openpyxl import load_workbook

ROOT = Path(__file__).resolve().parents[2]
# Validate the exact recovered collider before the installer changes any Unity asset.
collider = ROOT / ("extracted-resources/_unmapped/"
                   "assets_data_scenes_building_sdc_6c9ebbdb5a4bd3e3c8f4d0cec71c420f/BoxCollider/2180__d3122182dd0c.json")
assert hashlib.sha256(collider.read_bytes()).hexdigest() == \
    "cd0f22f34bec304883760f8eb170a77d34192c044c1f3d303f820050f7598188"
sheet_path = ROOT / "config/propCommonText.xlsx"
book = load_workbook(sheet_path)
sheet = book["CommonText"]
rows = list(sheet.values)[3:]
alias = "TEXT_HOME_PATIENT_COUNT"
matched = [row for row in rows if row[0] == alias]
if not matched:
    assert not any(row[1] == 319206 for row in rows)
    sheet.append([alias, 319206, "人数: {0}"])
    book.save(sheet_path)
else:
    assert matched == [(alias, 319206, "人数: {0}")]

assets = []
for name in ("hub_bg_4", "hub_bg_26", "hub_icon_14"):
    source = ROOT / f"extracted-resources/fairygui/Building/images/{name}.png"
    destination = ROOT / f"client/Assets/Data/Widgets/Hospital/Resources/{name}.png"
    if destination.exists():
        assert source.read_bytes() == destination.read_bytes()
    else:
        shutil.copyfile(source, destination)
    assets.append({"source": str(source.relative_to(ROOT)), "asset": str(destination.relative_to(ROOT / 'client')),
                   "sha256": hashlib.sha256(source.read_bytes()).hexdigest()})
(Path(__file__).parent / "marker-resources.json").write_text(json.dumps(assets, indent=2) + "\n", encoding="utf-8")
print("Prepared original marker resources and localization source.")
